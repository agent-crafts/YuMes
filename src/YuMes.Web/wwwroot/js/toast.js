(() => {
    'use strict';
    const initialized = new WeakSet();
    function initialize(toast) {
        if (initialized.has(toast)) return;
        initialized.add(toast);
        toast.querySelector('[data-dismiss-toast]')?.addEventListener('click', () => toast.remove());
        if (!toast.classList.contains('toast-error')) window.setTimeout(() => {
            if (!toast.contains(document.activeElement)) toast.remove();
        }, 5000);
    }
    function show(message, isError = false) {
        if (typeof message !== 'string' || !message.trim()) return;
        document.querySelectorAll('[data-toast]').forEach(toast => toast.remove());
        const toast = document.createElement('div');
        toast.id = 'toast';
        toast.dataset.toast = '';
        toast.classList.toggle('toast-error', isError);
        toast.setAttribute('role', isError ? 'alert' : 'status');
        const text = document.createElement('span');
        text.textContent = message;
        const close = document.createElement('button');
        close.type = 'button';
        close.className = 'toast-close';
        close.setAttribute('aria-label', 'Dismiss notification');
        close.dataset.dismissToast = '';
        close.textContent = '×';
        toast.append(text, close);
        const host = [...document.querySelectorAll('dialog[open]')].at(-1) || document.body;
        host.append(toast);
        initialize(toast);
    }
    window.YuMesToast = { show, initialize };
    document.querySelectorAll('[data-toast], [data-access-toast], [data-agent-toast]').forEach(initialize);
})();
