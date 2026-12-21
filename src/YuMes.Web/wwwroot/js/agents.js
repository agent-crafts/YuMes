'use strict';

(() => {
    const roleFilter = document.querySelector('[data-agent-role-filter]');
    if (roleFilter) {
        const cards = document.querySelectorAll('#studio-card-grid [data-agent-role]');
        const rosterCount = document.querySelector('[data-agent-roster-count]');
        const filterCards = () => {
            let active = 0;
            let disabled = 0;
            for (const card of cards) {
                card.hidden = roleFilter.value !== '' && card.dataset.agentRole !== roleFilter.value;
                if (!card.hidden) {
                    if (card.dataset.agentStatus === 'Active') active++;
                    else disabled++;
                }
            }
            rosterCount.textContent = `${active} enabled · ${disabled} disabled`;
        };
        roleFilter.addEventListener('change', filterCards);
        filterCards();
        roleFilter.hidden = false;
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