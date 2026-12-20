'use strict';
(() => {
    const dialog = document.getElementById('member-profile-dialog');
    if (!dialog || typeof dialog.showModal !== 'function') return;

    function openProfile() {
        dialog.showModal();
        dialog.querySelector('.input-validation-error')?.focus();
    }

    const fallback = document.querySelector('[data-member-profile-fallback]');
    if (fallback) {
        dialog.replaceChildren(...fallback.childNodes);
        fallback.remove();
        openProfile();
    }

    let request;
    document.querySelectorAll('[data-member-dialog-link]').forEach(link => {
        link.setAttribute('aria-haspopup', 'dialog');
        link.addEventListener('click', async event => {
            if (event.defaultPrevented || event.button !== 0 || event.metaKey || event.ctrlKey || event.shiftKey || event.altKey) return;
            event.preventDefault();
            request?.abort();
            const current = new AbortController();
            request = current;
            try {
                const response = await fetch(link.href, { headers: { 'X-YuMes-Member-Dialog': '1' }, signal: current.signal });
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
        const cancel = event.target.closest('[data-close-member-dialog]');
        if (!cancel) return;
        event.preventDefault();
        dialog.close();
    });
    dialog.addEventListener('close', () => dialog.replaceChildren());
    document.querySelectorAll('[data-member-delete]').forEach(button => {
        button.addEventListener('click', () => document.getElementById(button.dataset.memberDelete)?.showModal());
    });
    document.querySelectorAll('[data-close-member-dialog]').forEach(button => {
        if (button.closest('dialog') !== dialog) button.addEventListener('click', () => button.closest('dialog')?.close());
    });
})();
