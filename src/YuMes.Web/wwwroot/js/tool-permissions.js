(() => {
    const editDialog = document.getElementById('tool-edit-dialog');
    const editOpener = document.querySelector('[data-tool-edit-open]');
    if (editDialog && editOpener) {
        const form = editDialog.querySelector('form');
        editOpener.addEventListener('click', () => { form.reset(); editDialog.showModal(); });
        editDialog.querySelector('[data-tool-edit-close]').addEventListener('click', () => editDialog.close());
        editDialog.addEventListener('close', () => { form.reset(); editOpener.focus(); });
    }
    for (const prefix of ['tool', 'user']) {
        const dialog = document.getElementById(prefix + '-permissions-dialog');
        const opener = document.querySelector('[data-' + prefix + '-permissions-open]');
        if (!dialog || !opener) continue;
        const form = dialog.querySelector('form');
        const input = dialog.querySelector('[data-agent-search-input]');
        const results = dialog.querySelector('[data-member-search-results]');
        const selection = dialog.querySelector('[data-agent-selection]');
        const initial = selection ? [...selection.querySelectorAll('input')].map(x => x.value) : [];
        let selected = new Set(initial);
        let request;
        function message(text) {
            const p = document.createElement('p');
            p.className = 'tool-search-message';
            p.textContent = text;
            results.replaceChildren(p);
        }
        function sync() {
            if (!selection) return;
            selection.replaceChildren(...[...selected].map(id => {
                const field = document.createElement('input');
                field.type = 'hidden'; field.name = 'agentIds'; field.value = id;
                return field;
            }));
        }
        async function search() {
            request?.abort();
            const query = input.value.trim();
            if (!query) { message('Search by name or role to find agents.'); return; }
            const current = new AbortController();
            request = current;
            message('Searching…');
            try {
                const url = new URL(results.dataset.searchUrl, location.origin);
                url.searchParams.set('query', query);
                const response = await fetch(url, { signal: current.signal });
                if (!response.ok || response.redirected) throw new Error('Search failed');
                const html = await response.text();
                if (current.signal.aborted) return;
                results.innerHTML = html;
                for (const checkbox of results.querySelectorAll('[data-agent-id]')) {
                    checkbox.checked = selected.has(checkbox.dataset.agentId);
                    checkbox.addEventListener('change', () => {
                        if (checkbox.checked) selected.add(checkbox.dataset.agentId);
                        else selected.delete(checkbox.dataset.agentId);
                        sync();
                    });
                }
            } catch {
                if (!current.signal.aborted) message('Search failed. Please retry.');
            }
        }
        function reset() {
            form.reset();
            if (input) {
                request?.abort(); input.value = ''; selected = new Set(initial); sync();
                message('Search by name or role to find agents.');
            }
        }
        if (input) {
            input.maxLength = 100;
            dialog.querySelector('[data-agent-search-button]').addEventListener('click', search);
            input.addEventListener('keydown', event => {
                if (event.key === 'Enter') { event.preventDefault(); search(); }
            });
            input.addEventListener('input', () => { if (!input.value.trim()) search(); });
        }
        opener.addEventListener('click', () => { reset(); dialog.showModal(); });
        dialog.querySelector('[data-' + prefix + '-permissions-close]').addEventListener('click', () => dialog.close());
        dialog.addEventListener('close', () => { reset(); opener.focus(); });
    }
    for (const opener of document.querySelectorAll('[data-tool-manage-open]')) {
        const dialog = document.getElementById(opener.getAttribute('aria-controls'));
        const form = dialog.querySelector('form');
        const input = form.querySelector('[data-expected-name]');
        const reset = () => { form.reset(); input.setCustomValidity(''); };
        opener.addEventListener('click', () => { reset(); dialog.showModal(); });
        input.addEventListener('input', () => input.setCustomValidity(input.value && input.value !== input.dataset.expectedName ? 'The name must match the tool’s current name exactly.' : ''));
        dialog.querySelector('[data-tool-manage-close]').addEventListener('click', () => dialog.close());
        dialog.addEventListener('close', () => { reset(); opener.focus(); });
    }
    for (const form of document.querySelectorAll('[data-user-role-save]')) {
        form.addEventListener('submit', async event => {
            event.preventDefault();
            const button = event.submitter || form.querySelector('button[type="submit"]');
            const error = form.querySelector('[data-user-role-error]');
            if (!button || button.disabled) return;
            error.hidden = true;
            button.disabled = true;
            const label = button.querySelector('[data-mcp-button-label]');
            const original = label?.textContent;
            if (label) label.textContent = 'Saving…';
            button.setAttribute('aria-busy', 'true');
            try {
                const response = await fetch(form.action, {
                    method: 'POST',
                    body: new FormData(form),
                    credentials: 'same-origin',
                    headers: { 'X-Requested-With': 'XMLHttpRequest' }
                });
                if (!response.ok || !response.redirected || new URL(response.url).origin !== location.origin)
                    throw new Error('The permissions could not be saved. Please retry.');
                location.assign(response.url);
            } catch (exception) {
                error.textContent = exception.message || 'The permissions could not be saved. Please retry.';
                error.hidden = false;
                button.disabled = false;
                button.removeAttribute('aria-busy');
                if (label) label.textContent = original || 'Save';
            }
        });
    }
})();
