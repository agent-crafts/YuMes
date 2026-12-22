'use strict';

(() => {
    const disciplineFilter = document.querySelector('[data-agent-discipline-filter]');
    if (disciplineFilter) {
        const cards = document.querySelectorAll('#studio-card-grid [data-agent-discipline]');
        const rosterCount = document.querySelector('[data-agent-roster-count]');
        const filterCards = () => {
            let active = 0;
            let disabled = 0;
            for (const card of cards) {
                card.hidden = disciplineFilter.value !== '' && card.dataset.agentDiscipline !== disciplineFilter.value;
                if (!card.hidden) {
                    if (card.dataset.agentStatus === 'Active') active++;
                    else disabled++;
                }
            }
            rosterCount.textContent = `${active} enabled · ${disabled} disabled`;
        };
        disciplineFilter.addEventListener('change', filterCards);
        filterCards();
        disciplineFilter.hidden = false;
    }

    document.querySelectorAll('[data-agent-tool-remove-open]').forEach(button => {
        button.addEventListener('click', () => {
            const modal = document.getElementById(button.getAttribute('aria-controls'));
            modal?.querySelector('form')?.reset();
            modal?.showModal();
        });
    });
    document.querySelectorAll('[data-agent-tool-remove-close]').forEach(button => {
        button.addEventListener('click', () => button.closest('dialog')?.close());
    });

    const assignModal = document.getElementById('agent-assign-tools');
    if (assignModal) {
        const form = assignModal.querySelector('form');
        const type = form.querySelector('[data-assign-type]');
        const integration = form.querySelector('[data-assign-integration]');
        const integrationField = form.querySelector('[data-assign-integration-field]');
        const search = form.querySelector('[data-assign-search]');
        const all = form.querySelector('[data-assign-all]');
        const rows = [...form.querySelectorAll('[data-assign-option]')];
        const submit = form.querySelector('[data-action-button]');
        const selectable = () => rows.filter(row => !row.hidden).map(row => row.querySelector('input')).filter(input => !input.disabled);
        const refresh = () => {
            integrationField.hidden = type.value !== 'Mcp';
            const term = search.value.trim().toLowerCase();
            for (const row of rows) {
                row.hidden = row.dataset.type !== type.value ||
                    (type.value === 'Mcp' && row.dataset.integration !== integration.value) ||
                    !row.textContent.toLowerCase().includes(term);
            }
            const visible = rows.filter(row => !row.hidden).length;
            const choices = selectable();
            const count = rows.map(row => row.querySelector('input')).filter(input => !input.disabled && input.checked).length;
            all.disabled = choices.length === 0;
            all.checked = choices.length > 0 && choices.every(input => input.checked);
            all.indeterminate = choices.some(input => input.checked) && !all.checked;
            form.querySelector('[data-assign-visible-count]').textContent = visible;
            form.querySelector('[data-assign-empty]').hidden = visible !== 0;
            form.querySelector('[data-assign-count]').textContent = count + ' selected';
            submit.disabled = count === 0;
            submit.querySelector('[data-mcp-button-label]').textContent = count ? 'Assign (' + count + ')' : 'Assign';
        };
        all.addEventListener('change', () => { selectable().forEach(input => input.checked = all.checked); refresh(); });
        form.addEventListener('change', refresh);
        search.addEventListener('input', refresh);
        document.querySelector('[data-agent-tool-assign-open]')?.addEventListener('click', () => {
            form.reset();
            refresh();
            assignModal.showModal();
        });
        form.querySelector('[data-agent-tool-assign-close]').addEventListener('click', () => assignModal.close());
        refresh();
    }

    const dialog = document.getElementById('agent-profile-dialog');
    if (!dialog || typeof dialog.showModal !== 'function') return;

    function openProfile() {
        dialog.showModal();
        dialog.querySelector('.input-validation-error')?.focus();
    }

    const fallback = document.querySelector('[data-agent-profile-fallback]');
    if (fallback) {
        dialog.replaceChildren(...fallback.childNodes);
        fallback.remove();
        openProfile();
    }

    let request;
    document.querySelectorAll('[data-agent-dialog-link]').forEach(link => {
        link.setAttribute('aria-haspopup', 'dialog');
        link.addEventListener('click', async event => {
            if (event.defaultPrevented || event.button !== 0 || event.metaKey || event.ctrlKey || event.shiftKey || event.altKey) return;
            event.preventDefault();
            request?.abort();
            const current = new AbortController();
            request = current;
            try {
                const response = await fetch(link.href, { headers: { 'X-YuMes-Agent-Dialog': '1' }, signal: current.signal });
                if (!response.ok || response.redirected) throw new Error('Profile form unavailable');
                const html = await response.text();
                if (current.signal.aborted) return;
                dialog.innerHTML = html;
                openProfile();
            } catch {
                if (!current.signal.aborted) location.assign(link.href);
            }
        });
    });

    dialog.addEventListener('click', event => {
        const cancel = event.target.closest('[data-close-agent-dialog]');
        if (!cancel || fallback) return;
        event.preventDefault();
        dialog.close();
    });
    dialog.addEventListener('input', event => {
        const input = event.target;
        if (!input.matches('[data-expected-name]')) return;
        input.setCustomValidity(input.value && input.value !== input.dataset.expectedName
            ? 'The name must match the agent’s current name exactly.' : '');
    });
    dialog.addEventListener('close', () => dialog.replaceChildren());
})();