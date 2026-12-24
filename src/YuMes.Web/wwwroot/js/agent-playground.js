(() => {
    const dialog = document.getElementById('agent-playground-dialog');
    if (!dialog) return;

    let opener = null;
    let current = null;
    let loading = null;

    dialog.addEventListener('close', () => {
        loading?.abort();
        current?.abort();
        dialog.classList.remove('playground-expanded');
        dialog.replaceChildren();
        opener?.focus();
    });

    document.addEventListener('click', async event => {
        const button = event.target.closest('[data-playground-url]');
        if (!button) return;
        if (dialog.open || current || loading) return;

            opener = button;
            const controller = new AbortController();
            loading = controller;
            const notice = document.createElement('div');
            notice.className = 'studio-form';
            notice.textContent = 'Loading Playground…';
            const close = document.createElement('button');
            close.type = 'button';
            close.className = 'btn';
            close.textContent = 'Close';
            close.addEventListener('click', () => dialog.close());
            notice.append(close);
            dialog.replaceChildren(notice);
            dialog.showModal();

            try {
                const response = await fetch(button.dataset.playgroundUrl, {
                    signal: controller.signal, credentials: 'same-origin'
                });
                if (!response.ok || response.redirected) throw new Error('Unable to load Playground.');
                const html = await response.text();
                if (controller.signal.aborted || !dialog.open) return;
                dialog.innerHTML = html;
                initialize();
            } catch (error) {
                if (!controller.signal.aborted) {
                    notice.firstChild.textContent = 'Unable to load Playground. Close and try again. ';
                }
            } finally {
                loading = null;
            }
    });

    function initialize() {
        dialog.querySelector('[data-playground-close]').addEventListener('click', () => dialog.close());
        const expand = dialog.querySelector('[data-playground-expand]');
        expand.addEventListener('click', () => {
            const expanded = dialog.classList.toggle('playground-expanded');
            expand.setAttribute('aria-pressed', String(expanded));
            expand.setAttribute('aria-label', expanded ? 'Collapse' : 'Expand');
            expand.title = expanded ? 'Collapse' : 'Expand';
        });
        const form = document.getElementById('playground-form');
        if (!form) return;

        const messages = document.getElementById('playground-messages');
        const status = document.getElementById('playground-status');
        const prompt = document.getElementById('playground-prompt');
        const send = form.querySelector('[type=submit]');
        const stop = form.querySelector('[data-playground-cancel]');
        const reset = dialog.querySelector('[data-playground-new]');
        const welcome = messages.firstElementChild.cloneNode(true);
        const history = [];
        let conversationVersion = null;

        // Published agents keep their conversations on the server; drafts stay temporary and client-side.
        const persistent = form.dataset.persistent === 'true';
        const conversationsUrl = form.dataset.conversationsUrl;
        const picker = document.getElementById('playground-conversation-select');
        const idleStatus = persistent ? 'Playground · Saved conversation' : 'Playground · Temporary conversation';
        let conversationId = null;
        const versionLabel = document.getElementById('playground-version');
        const defaultVersionText = versionLabel?.textContent ?? '';
        const activeVersion = Number(versionLabel?.dataset.activeVersion) || null;

        // Shows the version a saved conversation is pinned to, which may differ from the agent's active version.
        const modelLabel = document.getElementById('playground-model');
        const defaultModelText = modelLabel?.textContent ?? '';

        function showVersion(number, model) {
            if (!versionLabel || !persistent) return;
            versionLabel.textContent = !number ? defaultVersionText
                : 'v' + number + (activeVersion && number !== activeVersion
                    ? ' · pinned (active v' + activeVersion + ')' : ' · pinned');
            // The footer shows the model the selected conversation actually runs on.
            if (modelLabel) modelLabel.textContent = number && model ? model : defaultModelText;
        }

        // Conversation loading is exclusive: while it runs, sending, resetting and switching are blocked, and a
        // response that is no longer the latest selection is discarded instead of overwriting the visible chat.
        let selection = 0;
        let loadingConversation = null;

        function setLoading(controller) {
            loadingConversation = controller;
            send.disabled = reset.disabled = !!controller || !!current;
            if (picker) picker.disabled = !!controller || !!current;
        }

        const upgradeBanner = document.getElementById('playground-upgrade');
        const upgradeButton = upgradeBanner?.querySelector('[data-playground-upgrade]');

        // The server decides eligibility; the banner only reflects what the loaded conversation reports.
        function showUpgrade(newer, pinnedNumber) {
            if (!upgradeBanner) return;
            upgradeBanner.hidden = !newer;
            if (!newer) return;
            upgradeBanner.querySelector('[data-playground-upgrade-text]').textContent =
                'A newer version (v' + newer.number + ') is available. This conversation stays on v' + pinnedNumber + '.';
        }

        function beginSelection() {
            loadingConversation?.abort();
            return ++selection;
        }

        // Builds one message without placing it, so pages can be appended or prepended by the caller.
        function createBubble(role, value) {
            const bubble = document.createElement('div');
            bubble.className = 'studio-playground-message studio-playground-' + role;
            const label = document.createElement('span');
            label.className = 'playground-avatar';
            label.innerHTML = '<svg viewBox="0 0 24 24" width="18" height="18" fill="none" stroke="currentColor" stroke-width="1.6" stroke-linecap="round" stroke-linejoin="round" aria-hidden="true"><path d="M5 7h14v12H5z M12 3v4m-4 5h1m6 0h1m-7 4h6 M2 11v4m20-4v4"/></svg>';
            label.setAttribute('aria-hidden', 'true');
            const body = document.createElement('div');
            body.textContent = value;
            if (role === 'assistant') bubble.append(label);
            body.className = 'playground-message-body';
            bubble.append(body);
            return bubble;
        }

        function append(role, value) {
            messages.querySelector('.playground-welcome')?.remove();
            const bubble = createBubble(role, value);
            messages.append(bubble);
            messages.scrollTop = messages.scrollHeight;
            return bubble;
        }

        function finishAssistant(bubble, output, html) {
            bubble.classList.remove('playground-pending');
            bubble.removeAttribute('aria-busy');
            const responseBody = bubble.querySelector('.playground-message-body');
            responseBody.removeAttribute('role');
            responseBody.removeAttribute('aria-label');
            responseBody.textContent = output;
            if (typeof html === 'string') {
                const body = bubble.querySelector('.playground-message-body');
                body.classList.add('playground-markdown');
                body.innerHTML = html;
                window.YuMesRichContent?.render(body);
            }
            const copy = document.createElement('button');
            copy.type = 'button';
            copy.className = 'btn';
            copy.className = 'playground-copy';
            const copyIcon = '<svg xmlns="http://www.w3.org/2000/svg" viewBox="0 0 24 24" width="18" height="18" fill="none" stroke="currentColor" stroke-width="1.8" stroke-linecap="round" stroke-linejoin="round" aria-hidden="true"><rect x="8" y="8" width="12" height="12" rx="2"/><path d="M16 8V6a2 2 0 0 0-2-2H6a2 2 0 0 0-2 2v8a2 2 0 0 0 2 2h2"/></svg>';
            copy.innerHTML = copyIcon;
            copy.title = 'Copy response';
            copy.setAttribute('aria-label', 'Copy response');
            copy.addEventListener('click', async () => {
                try {
                    await navigator.clipboard.writeText(output);
                    copy.innerHTML = '<svg xmlns="http://www.w3.org/2000/svg" viewBox="0 0 24 24" width="18" height="18" fill="none" stroke="currentColor" stroke-width="1.8" stroke-linecap="round" stroke-linejoin="round" aria-hidden="true"><path d="m5 12 4 4L19 6"/></svg>';
                    copy.title = 'Copied';
                    copy.setAttribute('aria-label', 'Copied');
                    setTimeout(() => {
                        copy.innerHTML = copyIcon;
                        copy.title = 'Copy response';
                        copy.setAttribute('aria-label', 'Copy response');
                    }, 1500);
                }
                catch { status.textContent = 'Unable to copy response.'; }
            });
            bubble.append(copy);
            messages.scrollTop = messages.scrollHeight;
        }

        reset.addEventListener('click', () => {
            if (current || loadingConversation) return;
            beginSelection();
            history.length = 0;
            conversationVersion = null;
            conversationId = null;
            oldestSequence = null;
            showVersion(null);
            showUpgrade(null);
            if (picker) picker.value = '';
            messages.replaceChildren(welcome.cloneNode(true));
            prompt.value = '';
            resizePrompt();
            status.textContent = 'New chat';
            prompt.focus();
        });
        function resizePrompt() {
            prompt.style.height = 'auto';
            prompt.style.height = prompt.scrollHeight + 'px';
        }

        prompt.addEventListener('input', resizePrompt);
        const resizeObserver = new ResizeObserver(() => {
            if (!dialog.open || !prompt.isConnected) {
                resizeObserver.disconnect();
                return;
            }

            if (prompt.clientWidth !== previousWidth) {
                previousWidth = prompt.clientWidth;
                resizePrompt();
            }
        });
        let previousWidth = prompt.clientWidth;
        resizeObserver.observe(prompt);
        dialog.addEventListener('close', () => resizeObserver.disconnect(), { once: true });
        resizePrompt();
        async function createConversation(signal) {
            const response = await fetch(conversationsUrl, {
                method: 'POST', body: new FormData(form), signal,
                headers: { Accept: 'application/json' }, credentials: 'same-origin'
            });
            const result = await response.json().catch(() => ({}));
            if (!response.ok || !result.conversationId)
                throw new Error(result.error || 'Unable to start the conversation.');
            return result.conversationId;
        }

        let listRequest = 0;

        async function refreshConversations(selectedId) {
            if (!persistent || !picker) return;
            const mine = ++listRequest;
            try {
                const response = await fetch(conversationsUrl, {
                    credentials: 'same-origin', headers: { Accept: 'application/json' }
                });
                if (!response.ok) return;
                const items = await response.json();
                if (mine !== listRequest || !picker.isConnected) return;
                picker.replaceChildren(new Option('New conversation', ''));
                items.forEach(item => {
                    const turns = Math.floor(item.messageCount / 2);
                    const when = new Date(item.createdAtUtc).toLocaleString() + ' · ' + turns + (turns === 1 ? ' turn' : ' turns');
                    // The preview is plain text (Option text is never parsed as HTML). The server cuts it to 80
                    // characters, so a full-length preview is marked with an ellipsis.
                    const preview = item.firstMessagePreview;
                    const title = preview
                        ? (preview.length >= 80 ? preview + '…' : preview)
                        : 'New conversation';
                    picker.append(new Option(title + ' — ' + when, item.id));
                });
                picker.value = selectedId && items.some(item => item.id === selectedId) ? selectedId : '';
                picker.disabled = !!current || !!loadingConversation;
                const selected = items.find(item => item.id === picker.value);
                if (selected) showVersion(selected.versionNumber, selected.model);
                return items;
            } catch { /* The list is a convenience; sending still works without it. */ }
        }

        // Returns false when a newer selection superseded this load; nothing is rendered in that case.
        async function openConversation(id) {
            const mine = beginSelection();
            const controller = new AbortController();
            setLoading(controller);
            status.textContent = 'Loading conversation…';

            try {
                const response = await fetch(conversationsUrl + '/' + id, {
                    credentials: 'same-origin', headers: { Accept: 'application/json' }, signal: controller.signal
                });
                const detail = await response.json().catch(() => ({}));
                if (mine !== selection || controller.signal.aborted || !messages.isConnected) return false;
                if (!response.ok || !Array.isArray(detail.messages)) throw new Error('Unable to open the conversation.');
                render(detail);
                return true;
            } finally {
                if (mine === selection) setLoading(null);
            }
        }

        // Lowest sequence on screen; older pages are requested before it. Null when nothing older exists.
        let oldestSequence = null;

        function renderOlderControl(hasOlder) {
            messages.querySelector('.playground-load-older')?.remove();
            if (!hasOlder) return;
            const button = document.createElement('button');
            button.type = 'button';
            button.className = 'playground-load-older';
            button.textContent = 'Load older messages';
            button.addEventListener('click', () => loadOlderMessages(button));
            messages.prepend(button);
        }

        function render(detail) {
            messages.replaceChildren();
            detail.messages.forEach(message => {
                const bubble = append(message.role, message.content);
                if (message.role === 'assistant') finishAssistant(bubble, message.content, message.html);
            });
            if (!detail.messages.length) messages.replaceChildren(welcome.cloneNode(true));
            oldestSequence = detail.messages[0]?.sequence ?? null;
            renderOlderControl(!!detail.hasOlderMessages);
            messages.scrollTop = messages.scrollHeight;
            conversationId = detail.id;
            showVersion(detail.versionNumber, detail.model);
            showUpgrade(detail.newerVersion, detail.versionNumber);
        }

        // Fetches the page before the oldest message on screen and prepends it. The scroll offset is measured against
        // the content height before and after, so the message the reader was looking at stays in place.
        async function loadOlderMessages(button) {
            if (current || loadingConversation || oldestSequence === null || !conversationId) return;
            const mine = selection;
            const source = conversationId;
            const controller = new AbortController();
            setLoading(controller);
            button.disabled = true;
            status.textContent = 'Loading older messages…';

            try {
                const url = conversationsUrl + '/' + source + '?before=' + oldestSequence;
                const response = await fetch(url, {
                    credentials: 'same-origin', headers: { Accept: 'application/json' }, signal: controller.signal
                });
                const page = await response.json().catch(() => ({}));
                if (mine !== selection || controller.signal.aborted || source !== conversationId || !messages.isConnected) return;
                if (!response.ok || !Array.isArray(page.messages)) throw new Error('Unable to load older messages.');

                const previousTop = messages.scrollTop;
                const previousHeight = messages.scrollHeight;
                const fragment = document.createDocumentFragment();
                page.messages.forEach(message => {
                    const bubble = createBubble(message.role, message.content);
                    if (message.role === 'assistant') finishAssistant(bubble, message.content, message.html);
                    fragment.append(bubble);
                });

                button.remove();
                messages.prepend(fragment);
                if (page.messages.length) oldestSequence = page.messages[0].sequence;
                renderOlderControl(!!page.hasOlderMessages);
                messages.scrollTop = previousTop + (messages.scrollHeight - previousHeight);
                status.textContent = idleStatus;
            } catch (error) {
                if (!controller.signal.aborted) status.textContent = error.message || 'Unable to load older messages.';
                button.disabled = false;
            } finally {
                if (mine === selection) setLoading(null);
            }
        }

        if (persistent && picker) {
            picker.addEventListener('change', async () => {
                if (current || loadingConversation) {
                    picker.value = conversationId || '';
                    return;
                }
                const id = picker.value;
                if (!id) {
                    reset.click();
                    return;
                }
                try {
                    if (await openConversation(id)) status.textContent = idleStatus;
                } catch (error) {
                    if (error.name === 'AbortError') return;
                    status.textContent = error.message;
                    picker.value = conversationId || '';
                }
            });
            // Reopening the modal resumes the most recent conversation; with none, a fresh chat starts lazily.
            // Sending, resetting and switching stay locked until the initial load has settled.
            const initial = new AbortController();
            setLoading(initial);
            (async () => {
                try {
                    const items = await refreshConversations(null);
                    if (initial.signal.aborted || !items?.length) return;
                    setLoading(null);
                    if (await openConversation(items[0].id)) picker.value = items[0].id;
                    status.textContent = idleStatus;
                } catch {
                    if (!initial.signal.aborted) status.textContent = 'Unable to open the latest conversation.';
                } finally {
                    if (loadingConversation === initial) setLoading(null);
                }
            })();
        }

        upgradeButton?.addEventListener('click', async () => {
            if (current || loadingConversation || !conversationId) return;
            const source = conversationId;
            const mine = beginSelection();
            const controller = new AbortController();
            setLoading(controller);
            status.textContent = 'Starting a new conversation…';

            try {
                const response = await fetch(conversationsUrl + '/' + source + '/upgrade', {
                    method: 'POST', body: new FormData(form), signal: controller.signal,
                    headers: { Accept: 'application/json' }, credentials: 'same-origin'
                });
                const result = await response.json().catch(() => ({}));
                if (mine !== selection || controller.signal.aborted || !messages.isConnected) return;
                if (!response.ok || !result.conversationId) throw new Error(result.error || 'Unable to upgrade.');

                // The original conversation stays in the list, unchanged; nothing is copied to the new one.
                history.length = 0;
                conversationId = result.conversationId;
                messages.replaceChildren(welcome.cloneNode(true));
                prompt.value = '';
                resizePrompt();
                showVersion(result.versionNumber, result.model);
                showUpgrade(null);
                status.textContent = idleStatus;
                await refreshConversations(conversationId);
            } catch (error) {
                if (error.name !== 'AbortError') status.textContent = error.message;
            } finally {
                if (mine === selection) setLoading(null);
            }
        });

        stop.addEventListener('click', () => current?.abort());
        prompt.addEventListener('keydown', event => {
            if (event.key === 'Enter' && !event.shiftKey && !event.isComposing) {
                event.preventDefault();
                if (!current && !loadingConversation) form.requestSubmit();
            }
        });

        form.addEventListener('submit', async event => {
            event.preventDefault();
            if (current || loadingConversation || !prompt.value.trim()) return;
            if (!persistent && history.length >= 20) {
                status.textContent = 'Conversation limit reached. Start a new chat.';
                return;
            }

            const input = prompt.value.trim();
            const data = new FormData(form);
            data.set('prompt', input);

            // Persistent conversations send only the prompt: the server supplies the stored history.
            if (!persistent) {
                if (conversationVersion) data.set('conversationVersion', conversationVersion);
                history.forEach((turn, i) => {
                    data.set('history[' + i + '].User', turn.user);
                    data.set('history[' + i + '].Assistant', turn.assistant);
                });
            }

            const controller = new AbortController();
            current = controller;
            send.disabled = reset.disabled = true;
            if (picker) picker.disabled = true;
            stop.disabled = false;
            stop.hidden = false;
            send.hidden = true;
            prompt.value = '';
            resizePrompt();
            append('user', input);
            const pending = append('assistant', '');
            pending.classList.add('playground-pending');
            pending.setAttribute('aria-busy', 'true');
            const pendingBody = pending.querySelector('.playground-message-body');
            pendingBody.setAttribute('role', 'status');
            pendingBody.setAttribute('aria-label', 'Generating response');

            for (let i = 0; i < 3; i++) {
                const dot = document.createElement('span');
                dot.className = 'playground-typing-dot';
                dot.setAttribute('aria-hidden', 'true');
                pendingBody.append(dot);
            }

            try {
                let url = form.action;

                if (persistent) {
                    if (!conversationId) conversationId = await createConversation(controller.signal);
                    url = conversationsUrl + '/' + conversationId + '/turns';
                }

                const response = await fetch(url, {
                    method: 'POST', body: data, signal: controller.signal,
                    headers: { Accept: 'application/json' }, credentials: 'same-origin'
                });
                const result = await response.json().catch(() => ({}));
                if (!response.ok || typeof result.output !== 'string' || !result.activeVersionId)
                    throw new Error(result.error || 'Execution failed. Reload or sign in again if needed.');

                if (!persistent) {
                    history.push({ user: input, assistant: result.output });
                    conversationVersion = result.activeVersionId;
                }

                finishAssistant(pending, result.output, result.html);
                messages.scrollTop = messages.scrollHeight;
                status.textContent = idleStatus;
                if (persistent) refreshConversations(conversationId);
            } catch (error) {
                pending.classList.remove('playground-pending');
                pending.removeAttribute('aria-busy');

                const stopped = controller.signal.aborted;
                pending.classList.add(stopped ? 'playground-response-warning' : 'playground-response-error');
                const body = pending.querySelector('.playground-message-body');
                body.removeAttribute('aria-label');
                body.setAttribute('role', stopped ? 'status' : 'alert');
                body.textContent = stopped ? 'Response stopped.' : (error.message || 'Unable to complete the response.');

                if (!prompt.value) prompt.value = input;
                resizePrompt();
                status.textContent = idleStatus;
                if (persistent && conversationId) refreshConversations(conversationId);
            } finally {
                current = null;
                send.disabled = reset.disabled = !!loadingConversation;
                if (picker) picker.disabled = !!loadingConversation;
                stop.disabled = true;
                stop.hidden = true;
                send.hidden = false;
                if (dialog.open) prompt.focus();
            }
        });

    }
})();
