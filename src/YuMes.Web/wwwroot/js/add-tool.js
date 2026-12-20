(() => {
    const dialog = document.querySelector('#add-tool-dialog');
    const triggers = [...document.querySelectorAll('[data-add-tool]')];
    if (!dialog || !triggers.length) return;
    let trigger = triggers[0];
    let connectionValues = null;
    const error = dialog.querySelector('[data-add-tool-error]');
    let busy = false;
    const fallback = dialog.querySelector('[data-add-tool-fallback]');
    const mcp = dialog.querySelector('[data-add-tool-panel="Mcp"]');
    const native = dialog.querySelector('[data-add-tool-panel="Native"]');
    const panel = mcp ?? native;
    if (!panel) return;
    const connection = mcp?.innerHTML;
    const syncAuthentication = () => {
        const type = mcp?.querySelector('[data-mcp-auth-type]');
        if (!type) return;
        mcp.querySelectorAll('[data-mcp-auth-fields]').forEach(fields => {
            const active = fields.dataset.mcpAuthFields === type.value ||
                (fields.dataset.mcpAuthFields === 'Authenticated' && type.value !== 'None');
            fields.hidden = !active;
            fields.style.display = active ? '' : 'none';
            fields.querySelectorAll('input').forEach(input => {
                input.disabled = !active;
                if (!active) input.value = '';
            });
        });
    };
    const syncFooter = () => {
        syncAuthentication();
        fallback.hidden = !!panel.querySelector('.studio-footer');
        fallback.style.display = fallback.hidden ? 'none' : '';
    };
    const loadPanel = async () => {
        syncFooter();
        error.hidden = true;
        if (!native) return;
        panel.textContent = 'Loading native tools…';
        syncFooter();
        busy = true;
        try {
            const response = await fetch(panel.dataset.nativeUrl, { credentials: 'same-origin', cache: 'no-store' });
            if (!response.ok || response.redirected) throw new Error('Request failed');
            panel.innerHTML = await response.text();
        } catch {
            const message = document.createElement('p');
            message.className = 'studio-error-message';
            message.setAttribute('role', 'alert');
            message.textContent = 'Could not load native tools. Close the dialog and try again.';
            panel.replaceChildren(message);
        } finally {
            busy = false;
            syncFooter();
        }
    };
    triggers.forEach(item => item.addEventListener('click', () => { trigger = item; dialog.showModal(); void loadPanel(); }));
    dialog.addEventListener('change', event => {
        const input = event.target;
        if (input.matches('[data-mcp-auth-type]')) { syncAuthentication(); return; }
        if (!input.matches('input[data-discovery-all], input[name="selected"]')) return;
        const form = input.closest('form');
        const all = form?.querySelector('[data-discovery-all]');
        if (!all) return;
        const choices = [...form.querySelectorAll('input[name="selected"]')];
        if (input === all) choices.forEach(choice => { choice.checked = all.checked; });
        const count = choices.filter(choice => choice.checked).length;
        all.checked = count === choices.length && count > 0;
        all.indeterminate = count > 0 && count < choices.length;
        const status = form.querySelector('[data-selection-count]');
        if (status) status.textContent = `${count} of ${choices.length} tools selected`;
    });
    dialog.addEventListener('click', event => {
        if (event.target.closest('[data-close-add-tool]') && !busy) dialog.close();
        if (mcp && event.target.closest('[data-mcp-back]') && !busy) {
            mcp.innerHTML = connection;
            if (connectionValues) {
                mcp.querySelector('[name="name"]').value = connectionValues.name;
                mcp.querySelector('[name="endpoint"]').value = connectionValues.endpoint;
            }
            error.hidden = true;
            syncFooter();
            mcp.querySelector('[name="endpoint"]').focus();
        }
    });
    dialog.addEventListener('cancel', event => { if (busy) event.preventDefault(); });
    dialog.addEventListener('close', () => { mcp?.querySelectorAll('input[type="password"]').forEach(input => { input.value = ''; }); trigger.focus(); });
    dialog.addEventListener('submit', async event => {
        const form = event.target;
        if (!form.matches('[data-add-tool-submit]')) return;
        event.preventDefault();
        if (busy) return;
        const data = new FormData(form);
        if (dialog.dataset.fromServers === 'true') data.set('fromServers', 'true');
        if (form.closest('[data-add-tool-panel="Mcp"]') && !form.querySelector('[name="selected"]'))
            connectionValues = { name: data.get('name'), endpoint: data.get('endpoint') };
        if (data.has('selected') || form.querySelector('[name="selected"]')) {
            const count = data.getAll('selected').length;
            if (!count || count > 100) { error.textContent = 'Select between 1 and 100 tools.'; error.hidden = false; return; }
        }
        busy = true;
        error.hidden = true;
        const button = form.querySelector('button[type="submit"]');
        const sharedButton = button.matches('[data-action-button]');
        if (sharedButton) window.YuMesActionButton.start(button);
        button.disabled = true;
        const icon = button.querySelector('[data-save-icon]');
        const spinner = button.querySelector('.save-spinner');
        if (icon) icon.style.display = 'none';
        if (spinner) spinner.hidden = false;
        form.setAttribute('aria-busy', 'true');
        try {
            const response = await fetch(form.action, { method: 'POST', body: data, credentials: 'same-origin' });
            if (!response.ok || response.redirected) throw new Error('Request failed');
            if (response.headers.get('content-type')?.includes('application/json')) {
                const result = await response.json();
                window.location.assign(result.redirect);
                return;
            }
            const updatedPanel = form.closest('[data-add-tool-panel]');
            updatedPanel.innerHTML = await response.text();
            const serverError = updatedPanel.querySelector('.studio-error-message[role="alert"]');
            if (serverError && serverError.textContent.trim()) window.YuMesToast.show(serverError.textContent, true);
        } catch {
            error.textContent = 'Request failed. Check your settings and try again.';
            error.hidden = false;
            window.YuMesToast.show(error.textContent, true);
        } finally {
            busy = false;
            if (sharedButton) window.YuMesActionButton.stop(button);
            button.disabled = false;
            if (icon) icon.style.display = '';
            if (spinner) spinner.hidden = true;
            form.removeAttribute('aria-busy');
            syncFooter();
        }
    });
})();
