(() => {
'use strict';

const initializeNameConfirmation = root => root.querySelectorAll('input[data-expected-name]').forEach(input => {
    if (input.dataset.confirmationInitialized) return;
    input.dataset.confirmationInitialized = 'true';
    const form = input.form;
    const submit = form?.querySelector('button[type="submit"]');
    if (!form || !submit) return;
    const sync = () => {
        const matches = input.value === input.dataset.expectedName;
        submit.disabled = !matches;
        input.setCustomValidity(matches || !input.value ? '' : 'The name must match exactly.');
    };
    input.addEventListener('input', sync);
    input.closest('dialog')?.addEventListener('close', () => {
        input.value = '';
        sync();
    });
    sync();
});

initializeNameConfirmation(document);
document.addEventListener('mcp-tools-updated', event => initializeNameConfirmation(event.detail));

})();
