(() => {
    'use strict';
    const busy = dialog => dialog.matches('[aria-busy="true"]') ||
        !!dialog.querySelector('[aria-busy="true"]');
    document.addEventListener('cancel', event => {
        if (event.target.matches('dialog[data-shared-modal]') && busy(event.target))
            event.preventDefault();
    }, true);
    document.addEventListener('click', event => {
        const button = event.target.closest('[data-integration-dialog-close], [data-mcp-dialog-close], [data-mcp-manage-close], [data-mcp-discovery-close], [data-close-add-tool], [data-mcp-back], [data-tool-edit-close], [data-tool-manage-close], [data-tool-permissions-close], [data-user-permissions-close], [data-close-agent-dialog], [data-agent-tool-remove-close], [data-agent-tool-assign-close], [data-close-department-dialog]');
        const dialog = button?.closest('dialog[data-shared-modal]');
        if (dialog && busy(dialog)) {
            event.preventDefault();
            event.stopImmediatePropagation();
        }
    }, true);
})();
