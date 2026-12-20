(() => {
    const credentialForm = document.querySelector('[data-mcp-credential-form]');
    const credentialSummary = document.querySelector('[data-mcp-credential-summary]');
    const updateCredential = document.querySelector('[data-mcp-credential-update]');
    const cancelCredential = document.querySelector('[data-mcp-credential-cancel]');
    if (credentialForm && credentialSummary && updateCredential && cancelCredential) {
        updateCredential.addEventListener('click', () => {
            credentialSummary.hidden = true;
            credentialForm.hidden = false;
            credentialForm.querySelector('input:not([type="hidden"])')?.focus();
        });
        cancelCredential.addEventListener('click', () => {
            credentialForm.reset();
            credentialForm.hidden = true;
            credentialSummary.hidden = false;
            updateCredential.focus();
        });
    }
    const saveCredentialDialog = document.getElementById('project-save-credential-dialog');
    const confirmCredential = saveCredentialDialog?.querySelector('[data-mcp-credential-confirm]');
    if (credentialForm && saveCredentialDialog && confirmCredential) {
        let confirmed = false;
        let saving = false;
        const cancel = saveCredentialDialog.querySelector('[data-integration-dialog-close]');
        const spinner = confirmCredential.querySelector('.save-spinner');
        const icon = confirmCredential.querySelector('[data-save-icon]');
        const labelNodes = [...confirmCredential.childNodes].filter(node => node.nodeType === Node.TEXT_NODE && node.textContent.trim());
        const originalLabels = labelNodes.map(node => node.textContent);
        credentialForm.addEventListener('submit', event => {
            if (saving) {
                event.preventDefault();
                return;
            }
            if (confirmed && !event.defaultPrevented) {
                saving = true;
                window.YuMesActionButton.start(confirmCredential);
                confirmCredential.disabled = true;
                if (cancel) cancel.disabled = true;
                saveCredentialDialog.setAttribute('aria-busy', 'true');
                if (icon) icon.style.display = 'none';
                if (spinner) spinner.hidden = false;
                labelNodes.forEach(node => { node.textContent = ' Saving…'; });
                return;
            }
            event.preventDefault();
            if (credentialForm.reportValidity() && !saveCredentialDialog.open) saveCredentialDialog.showModal();
        });
        confirmCredential.addEventListener('click', () => {
            if (saving) return;
            confirmed = true;
            credentialForm.requestSubmit();
            confirmed = false;
            if (!saving) saveCredentialDialog.close();
        });
        saveCredentialDialog.addEventListener('cancel', event => {
            if (saving) event.preventDefault();
        });
        window.addEventListener('pageshow', event => {
            if (!event.persisted || !saving) return;
            saving = false;
            confirmed = false;
            labelNodes.forEach((node, index) => { node.textContent = originalLabels[index]; });
            if (icon) icon.style.removeProperty('display');
            if (spinner) spinner.hidden = true;
            window.YuMesActionButton.stop(confirmCredential);
            confirmCredential.disabled = false;
            if (cancel) cancel.disabled = false;
            saveCredentialDialog.removeAttribute('aria-busy');
            saveCredentialDialog.close();
        });
    }
    document.querySelectorAll('[data-integration-dialog]').forEach(button => {
        button.addEventListener('click', () => document.getElementById(button.dataset.integrationDialog)?.showModal());
    });
    document.querySelectorAll('[data-integration-dialog-close]').forEach(button => {
        button.addEventListener('click', () => button.closest('dialog')?.close());
    });
    const profileTabs = [...document.querySelectorAll('[data-mcp-profile-tab]')];
    const profilePanels = [...document.querySelectorAll('[data-mcp-profile-panel]')];
    if (profileTabs.length && profilePanels.length) {
        const selectTab = tab => {
            const selected = profileTabs.find(link => link.dataset.mcpProfileTab === tab) || profileTabs[0];
            profileTabs.forEach(link => {
                if (link === selected) link.setAttribute('aria-current', 'page');
                else link.removeAttribute('aria-current');
            });
            profilePanels.forEach(panel => {
                panel.hidden = panel.dataset.mcpProfilePanel !== selected.dataset.mcpProfileTab;
            });
        };
        profileTabs.forEach(link => link.addEventListener('click', event => {
            if (event.defaultPrevented || event.button !== 0 || event.ctrlKey || event.metaKey || event.shiftKey || event.altKey) return;
            event.preventDefault();
            if (link.getAttribute('aria-current') === 'page') return;
            history.pushState(null, '', link.href);
            selectTab(link.dataset.mcpProfileTab);
        }));
        window.addEventListener('popstate', () => selectTab(new URLSearchParams(location.search).get('tab')?.toLowerCase()));
    }

    const initializeDiscovery = () => {
    const discoveryDialog = document.querySelector('[data-mcp-discovery-dialog]');
    if (discoveryDialog) {
        const selection = discoveryDialog.querySelector('[data-mcp-discovery-selection]');
        const boxes = [...selection.querySelectorAll('input[name="selected"]:not(:disabled)')];
        const submit = selection.querySelector('button[type="submit"]');
        const all = selection.querySelector('[data-discovery-all]');
        const counter = selection.querySelector('[data-selection-count]');
        const update = () => {
            const count = boxes.filter(box => box.checked).length;
            submit.disabled = count === 0 || count > 100;
            all.disabled = boxes.length === 0;
            all.checked = boxes.length > 0 && count === boxes.length;
            all.indeterminate = count > 0 && count < boxes.length;
            counter.textContent = count + ' of ' + boxes.length + ' available tools selected';
        };
        all.addEventListener('change', () => {
            boxes.forEach(box => { box.checked = all.checked; });
            update();
        });
        boxes.forEach(box => box.addEventListener('change', update));
        update();
        const close = () => {
            if (selection.getAttribute('aria-busy') === 'true') return;
            discoveryDialog.close();
            discoveryDialog.remove();
            document.querySelector('[data-mcp-discover-trigger] button[type="submit"]')?.focus();
        };
        discoveryDialog.querySelector('[data-mcp-discovery-close]').addEventListener('click', close);
        discoveryDialog.addEventListener('cancel', event => {
            event.preventDefault();
            close();
        });
        discoveryDialog.showModal();
    }
    };
    const initializeDialogs = root => root.querySelectorAll('[data-mcp-dialog-open]').forEach(button => {
        const dialog = document.getElementById(button.getAttribute('aria-controls'));
        button.addEventListener('click', () => dialog?.showModal());
        dialog?.querySelector('[data-mcp-dialog-close]')?.addEventListener('click', () => dialog.close());
    });
    initializeDialogs(document);
    initializeDiscovery();
    const editDialog = document.querySelector('#mcp-edit-dialog[data-mcp-edit-error="true"]');
    editDialog?.showModal();
    const credentialDialog = document.querySelector('#mcp-save-credential-dialog');
    credentialDialog?.addEventListener('close', () => credentialDialog.querySelector('form')?.reset());
    const manageDialog = document.querySelector('#mcp-manage-dialog');
    document.querySelector('[data-mcp-manage-open]')?.addEventListener('click', () => manageDialog?.showModal());
    manageDialog?.querySelector('[data-mcp-manage-close]')?.addEventListener('click', () => {
        if (!manageDialog.querySelector('form[aria-busy="true"]')) manageDialog.close();
    });
    manageDialog?.addEventListener('cancel', event => {
        if (manageDialog.querySelector('form[aria-busy="true"]')) event.preventDefault();
    });
    const filter = document.querySelector('[data-mcp-filter-form]');
    filter?.querySelector('[data-mcp-status-filter]')?.addEventListener('change', () => filter.requestSubmit());
    const form = document.querySelector('[data-mcp-import]');
    if (form) {
        const boxes = [...form.querySelectorAll('input[name="selected"]')];
        const all = form.querySelector('[data-mcp-all]');
        const count = form.querySelector('[data-mcp-count]');
        const button = form.querySelector('[data-mcp-import-button]');
        const update = () => {
            const selected = boxes.filter(box => box.checked).length;
            count.textContent = selected + ' selected';
            all.checked = selected === boxes.length;
            all.indeterminate = selected > 0 && selected < boxes.length;
            button.disabled = selected === 0 || selected > 100;
        };
        all.addEventListener('change', () => { boxes.forEach(box => { box.checked = all.checked; }); update(); });
        boxes.forEach(box => box.addEventListener('change', update));
        update();
    }
    const initializeForms = root => root.querySelectorAll('[data-mcp-submit]').forEach(form => {
        const button = form.querySelector('button[type="submit"]');
        let loadingLabel = form.dataset.mcpButtonLoading;
        const label = button.querySelector('[data-mcp-button-label]');
        const spinner = button.querySelector('.save-spinner');
        const saveIcon = button.querySelector('[data-save-icon]');
        let originalLabel = label?.textContent;
        const confirmation = form.querySelector('input[data-expected-name]');
        const cancel = form.querySelector('[data-mcp-manage-close], [data-mcp-discovery-close], [data-mcp-dialog-close]');

        form.addEventListener('submit', async event => {
            if (event.defaultPrevented) return;
            if (form.getAttribute('aria-busy') === 'true') {
                event.preventDefault();
                return;
            }

            const inline = form.dataset.mcpInline;
            if (inline) event.preventDefault();
            const sharedButton = button.matches('[data-action-button]');
            if (sharedButton) window.YuMesActionButton.start(button);
            button.disabled = true;
            form.setAttribute('aria-busy', 'true');
            if (!sharedButton && (!loadingLabel || !label || !spinner)) {
                button.textContent = 'Working…';
                return;
            }

            if (!sharedButton) {
                label.textContent = loadingLabel;
                if (saveIcon) saveIcon.style.display = 'none';
                spinner.hidden = false;
            }
            if (confirmation) confirmation.readOnly = true;
            if (cancel) cancel.disabled = true;
            if (!inline) return;

            const output = form.dataset.mcpTestTarget
                ? document.getElementById(form.dataset.mcpTestTarget)
                : document.querySelector('[data-mcp-test-output]');
            const error = form.querySelector('[data-mcp-status-error]') || form.closest('[data-mcp-tools-panel]')?.querySelector('[data-mcp-tools-error]');
            if (error) error.hidden = true;
            const showTest = (success, message) => {
                const result = document.createElement('div');
                result.className = 'mcp-test-result ' + (success ? 'mcp-test-success' : 'mcp-test-failure');
                result.setAttribute('role', success ? 'status' : 'alert');
                const body = document.createElement('div');
                const heading = document.createElement('strong');
                heading.textContent = success ? 'Connection succeeded' : 'Connection failed';
                const detail = document.createElement('p');
                detail.textContent = message;
                body.append(heading, detail);
                const close = document.createElement('button');
                close.type = 'button';
                close.className = 'btn';
                close.setAttribute('aria-label', 'Dismiss connection status');
                close.style.marginInlineStart = 'auto';
                close.textContent = '×';
                close.addEventListener('click', () => {
                    result.remove();
                    button.focus();
                });
                result.append(body, close);
                output.replaceChildren(result);
            };
            let closeDialog = false;
            try {
                const response = await fetch(form.action, {
                    method: 'POST',
                    body: new FormData(form),
                    headers: { 'X-Requested-With': 'XMLHttpRequest', 'Accept': ['discover', 'import'].includes(inline) ? 'text/html' : 'application/json' },
                    credentials: 'same-origin',
                    redirect: 'error'
                });
                if (!response.ok) throw new Error('Request failed');
                if (inline === 'discover' || inline === 'import') {
                    const parsed = new DOMParser().parseFromString(await response.text(), 'text/html');
                    const panel = parsed.querySelector('[data-mcp-tools-panel]');
                    if (!panel) throw new Error('Invalid tools response');
                    const oldPanel = form.closest('[data-mcp-tools-panel]');
                    oldPanel.querySelector('dialog[open]')?.close();
                    oldPanel.replaceWith(panel);
                    initializeDialogs(panel);
                    initializeForms(panel);
                    document.dispatchEvent(new CustomEvent('mcp-tools-updated', { detail: panel }));
                    initializeDiscovery();
                    const notice = panel.querySelector('[data-mcp-import-notice]');
                    const discoveryError = panel.querySelector('[data-mcp-discovery-error]');
                    if (notice) { window.YuMesToast.show(notice.textContent); notice.remove(); }
                    if (discoveryError) window.YuMesToast.show(discoveryError.textContent, true);
                    if (!panel.querySelector('dialog[open]')) panel.querySelector('[data-mcp-discover-trigger] button').focus();
                    return;
                }
                const result = await response.json();
                if (inline === 'test') {
                    if (typeof result.success !== 'boolean' || typeof result.message !== 'string') throw new Error('Invalid response');
                    showTest(result.success, result.message);
                } else {
                    if (typeof result.enabled !== 'boolean') throw new Error('Invalid response');
                    const enabled = result.enabled;
                    const action = enabled ? 'Disable' : 'Enable';
                    const pill = document.querySelector('[data-mcp-status-pill]');
                    pill.dataset.status = enabled ? 'Active' : 'Disabled';
                    pill.textContent = enabled ? 'Enabled' : 'Disabled';
                    document.querySelector('[data-mcp-manage-open]').textContent = action + ' for workspace';
                    form.querySelector('input[name="enabled"]').value = String(!enabled);
                    document.getElementById('mcp-manage-title').textContent = action + ' ' + confirmation.dataset.expectedName + '?';
                    form.querySelector('[data-mcp-confirmation-message]').className = enabled ? 'studio-delete-message' : 'studio-enable-message';
                    form.querySelector('[data-mcp-confirmation-description]').textContent = enabled
                        ? "This integration's tools will no longer be available to agents. Assignments and permissions are retained."
                        : 'Existing assignments and permissions will apply again to enabled tools.';
                    button.classList.toggle('studio-danger', enabled);
                    button.classList.toggle('primary', !enabled);
                    originalLabel = 'Confirm ' + action.toLowerCase();
                    loadingLabel = enabled ? 'Disabling…' : 'Enabling…';
                    form.dataset.mcpButtonLoading = loadingLabel;
                    closeDialog = true;
                }
            } catch {
                const message = 'Unable to confirm the result. Check your connection and try again.';
                if (inline === 'test') showTest(false, message);
                else { if (error) { error.textContent = message; error.hidden = false; } window.YuMesToast.show(message, true); }
            } finally {
                form.removeAttribute('aria-busy');
                window.YuMesActionButton.stop(button, originalLabel);
                label.textContent = originalLabel;
                if (saveIcon) saveIcon.style.removeProperty('display');
                spinner.hidden = true;
                button.disabled = inline === 'import' && !form.querySelector('input[name="selected"]:checked:not(:disabled)');
                if (confirmation) {
                    confirmation.readOnly = false;
                    confirmation.dispatchEvent(new Event('input', { bubbles: true }));
                }
                if (cancel) cancel.disabled = false;
                if (closeDialog) {
                    manageDialog.close();
                    document.querySelector('[data-mcp-manage-open]').focus();
                }
            }
        });

        // Back/forward cache may restore the submitting document instead of reloading it.
        if (loadingLabel && label && spinner) {
            window.addEventListener('pageshow', event => {
                if (!event.persisted || form.getAttribute('aria-busy') !== 'true') return;
                form.removeAttribute('aria-busy');
                window.YuMesActionButton.stop(button, originalLabel);
                label.textContent = originalLabel;
                if (saveIcon) saveIcon.style.removeProperty('display');
                spinner.hidden = true;
                button.disabled = false;
                if (confirmation) {
                    confirmation.readOnly = false;
                    confirmation.dispatchEvent(new Event('input', { bubbles: true }));
                }
                if (cancel) cancel.disabled = false;
            });
        }
    });
    initializeForms(document);
})();
