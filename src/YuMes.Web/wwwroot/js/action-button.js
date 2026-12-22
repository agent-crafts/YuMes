(() => {
    'use strict';
    const states = new WeakMap();
    function start(button, loadingLabel) {
        if (!button || states.has(button)) return false;
        const label = button.querySelector('[data-mcp-button-label]');
        const icon = button.querySelector('[data-action-icon], [data-save-icon]');
        const spinner = button.querySelector('.save-spinner');
        if (!label || !spinner) return false;
        states.set(button, { label, icon, spinner, text: label.textContent, disabled: button.disabled, display: icon?.style.display });
        button.disabled = true;
        button.setAttribute('aria-busy', 'true');
        if (icon) icon.style.display = 'none';
        spinner.hidden = false;
        label.textContent = loadingLabel || button.dataset.actionLoadingLabel || 'Loading…';
        return true;
    }
    function stop(button, labelText) {
        const state = states.get(button);
        if (!state) return;
        state.label.textContent = labelText ?? state.text;
        if (state.icon) state.icon.style.display = state.display;
        state.spinner.hidden = true;
        button.disabled = state.disabled;
        button.removeAttribute('aria-busy');
        states.delete(button);
    }
    window.YuMesActionButton = { start, stop };
    document.addEventListener('submit', event => {
        const form = event.target;
        if (event.defaultPrevented || form.matches('[data-mcp-submit], [data-confirmation-save], [data-mcp-credential-form], [data-access-save], [data-agent-save], [data-tool-save]')) return;
        const button = event.submitter;
        if (button?.matches('[data-action-button]')) start(button);
    });
    window.addEventListener('pageshow', event => {
        if (event.persisted) document.querySelectorAll('[data-action-button]').forEach(button => stop(button));
    });
})();
