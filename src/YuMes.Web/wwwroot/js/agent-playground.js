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

        function append(role, value) {
            const bubble = document.createElement('div');
            bubble.className = 'studio-playground-message studio-playground-' + role;
            messages.querySelector('.playground-welcome')?.remove();
            const label = document.createElement('span');
            label.className = 'playground-avatar';
            label.innerHTML = '<svg viewBox="0 0 24 24" width="18" height="18" fill="none" stroke="currentColor" stroke-width="1.6" stroke-linecap="round" stroke-linejoin="round" aria-hidden="true"><path d="M5 7h14v12H5z M12 3v4m-4 5h1m6 0h1m-7 4h6 M2 11v4m20-4v4"/></svg>';
            label.setAttribute('aria-hidden', 'true');
            const body = document.createElement('div');
            body.textContent = value;
            if (role === 'assistant') bubble.append(label);
            body.className = 'playground-message-body';
            bubble.append(body);
            messages.append(bubble);
            messages.scrollTop = messages.scrollHeight;
            return bubble;
        }

        reset.addEventListener('click', () => {
            if (current) return;
            history.length = 0;
            conversationVersion = null;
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
        stop.addEventListener('click', () => current?.abort());
        prompt.addEventListener('keydown', event => {
            if (event.key === 'Enter' && !event.shiftKey && !event.isComposing) {
                event.preventDefault();
                if (!current) form.requestSubmit();
            }
        });

        form.addEventListener('submit', async event => {
            event.preventDefault();
            if (current || !prompt.value.trim()) return;
            if (history.length >= 20) {
                status.textContent = 'Conversation limit reached. Start a new chat.';
                return;
            }

            const input = prompt.value.trim();
            const data = new FormData(form);
            data.set('prompt', input);
            if (conversationVersion) data.set('conversationVersion', conversationVersion);
            history.forEach((turn, i) => {
                data.set('history[' + i + '].User', turn.user);
                data.set('history[' + i + '].Assistant', turn.assistant);
            });

            const controller = new AbortController();
            current = controller;
            send.disabled = reset.disabled = true;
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
                const response = await fetch(form.action, {
                    method: 'POST', body: data, signal: controller.signal,
                    headers: { Accept: 'application/json' }, credentials: 'same-origin'
                });
                const result = await response.json().catch(() => ({}));
                if (!response.ok || typeof result.output !== 'string' || !result.activeVersionId)
                    throw new Error(result.error || 'Execution failed. Reload or sign in again if needed.');

                history.push({ user: input, assistant: result.output });
                conversationVersion = result.activeVersionId;
                const bubble = pending;
                bubble.classList.remove('playground-pending');
                bubble.removeAttribute('aria-busy');
                const responseBody = bubble.querySelector('.playground-message-body');
                responseBody.removeAttribute('role');
                responseBody.removeAttribute('aria-label');
                responseBody.textContent = result.output;
                if (typeof result.html === 'string') {
                    const body = bubble.querySelector('.playground-message-body');
                    body.classList.add('playground-markdown');
                    body.innerHTML = result.html;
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
                        await navigator.clipboard.writeText(result.output);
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
                status.textContent = 'Playground · Temporary conversation';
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
                status.textContent = 'Playground · Temporary conversation';
            } finally {
                current = null;
                send.disabled = reset.disabled = false;
                stop.disabled = true;
                stop.hidden = true;
                send.hidden = false;
                if (dialog.open) prompt.focus();
            }
        });

    }
})();
