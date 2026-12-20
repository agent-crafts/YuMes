'use strict';
const menu = document.getElementById('menu');
const sidebar = document.getElementById('sidebar');
const sidebarClose = document.getElementById('sidebar-close');
const shell = document.querySelector('.shell');
const mobile = window.matchMedia('(max-width: 720px)');
function setNavigation(open) {
    document.body.classList.toggle('open', open);
    menu.setAttribute('aria-expanded', String(open));
    sidebar.inert = mobile.matches && !open;
    shell.inert = mobile.matches && open;
    if (mobile.matches && open) sidebarClose.focus();
}
menu.addEventListener('click', () => setNavigation(menu.getAttribute('aria-expanded') !== 'true'));
sidebarClose.addEventListener('click', () => { setNavigation(false); menu.focus(); });
sidebar.addEventListener('click', event => { if (event.target.closest('a')) setNavigation(false); });
document.addEventListener('keydown', event => {
    if (event.key === 'Escape' && !document.querySelector('dialog[open]') && document.body.classList.contains('open')) {
        setNavigation(false);
        menu.focus();
    }
});
mobile.addEventListener('change', () => setNavigation(false));
setNavigation(false);

const signoutDialog = document.getElementById('signout-dialog');
document.getElementById('open-signout')?.addEventListener('click', () => signoutDialog.showModal());

document.querySelectorAll('.user-avatar img').forEach(image => {
    image.addEventListener('error', () => image.remove(), { once: true });
    if (image.complete && !image.naturalWidth) image.remove();
});

const savingButtons = new WeakMap();
function setSaving(form, button, saving) {
    if (button.matches('[data-action-button]')) {
        if (saving) {
            window.YuMesActionButton.start(button);
            form.setAttribute('aria-busy', 'true');
        } else {
            window.YuMesActionButton.stop(button);
            form.removeAttribute('aria-busy');
        }
        return;
    }
    if (saving) {
        const label = form.dataset.loadingLabel || 'Saving changes';
        savingButtons.set(button, {
            nodes: [...button.childNodes],
            ariaLabel: button.getAttribute('aria-label'),
            minWidth: button.style.minWidth
        });
        button.style.minWidth = button.getBoundingClientRect().width + 'px';
        const spinner = document.createElement('span');
        spinner.className = 'save-spinner';
        spinner.setAttribute('aria-hidden', 'true');
        button.replaceChildren(spinner, document.createTextNode(' ' + label + (label.endsWith('…') ? '' : '…')));
        button.setAttribute('aria-label', label);
        button.disabled = true;
        form.setAttribute('aria-busy', 'true');
    } else {
        const previous = savingButtons.get(button);
        if (!previous) return;
        button.replaceChildren(...previous.nodes);
        button.style.minWidth = previous.minWidth;
        if (previous.ariaLabel === null) button.removeAttribute('aria-label');
        else button.setAttribute('aria-label', previous.ariaLabel);
        button.disabled = false;
        form.removeAttribute('aria-busy');
        savingButtons.delete(button);
    }
}

const saveFormSelector = '[data-access-save], [data-agent-save], [data-tool-save], [data-confirmation-save]';
document.addEventListener('submit', event => {
    const form = event.target;
    if (event.defaultPrevented || !form.matches(saveFormSelector)) return;
    const button = form.querySelector('button[type="submit"]');
    if (button.disabled) { event.preventDefault(); return; }
    setSaving(form, button, true);
});
window.addEventListener('pageshow', () => {
    document.querySelectorAll(saveFormSelector).forEach(form => {
        const button = form.querySelector('button[type="submit"]');
        if (savingButtons.has(button) || button?.matches('[data-action-button]')) setSaving(form, button, false);
    });
});

document.querySelectorAll('[data-toast], [data-access-toast], [data-agent-toast]').forEach(toast => {
    toast.querySelector('[data-dismiss-toast]').addEventListener('click', () => toast.remove());
    if (!toast.classList.contains('toast-error')) window.setTimeout(() => {
        if (!toast.contains(document.activeElement)) toast.remove();
    }, 5000);
});

const projectSelector = document.getElementById('sidebar-project');
projectSelector?.addEventListener('change', () => {
    if (projectSelector.value) projectSelector.form.requestSubmit();
});

// Keep all navigation items inset when navigation does not need scrolling.
const sidebarNavigation = sidebar.querySelector(".sidebar-navigation");
if (sidebarNavigation) {
    const syncNavigationOverflow = () => {
        sidebarNavigation.classList.toggle("has-overflow", sidebarNavigation.scrollHeight > sidebarNavigation.clientHeight);
    };
    const navigationObserver = new ResizeObserver(syncNavigationOverflow);
    navigationObserver.observe(sidebarNavigation);
    sidebarNavigation.querySelectorAll("nav").forEach(nav => navigationObserver.observe(nav));
    syncNavigationOverflow();
}

// Provide native tooltips for named icon actions, including dynamically rendered dialogs.
// Explicit titles remain authoritative; generated titles follow accessible label changes.
(() => {
    const selector = 'button, a, [role="button"]';
    const generated = new WeakMap();
    function sync(control) {
        if (!control.matches(selector)) return;
        const previous = generated.get(control);
        const title = control.getAttribute('title');
        if (title && title !== previous) {
            generated.delete(control);
            return;
        }
        const label = control.getAttribute('aria-label')?.trim();
        const icon = control.querySelector('svg, img, [data-icon]') ||
            control.matches('.studio-icon-button, .tool-discovery-copy');
        if (label && icon) {
            if (title !== label) control.setAttribute('title', label);
            generated.set(control, label);
        } else if (previous !== undefined) {
            control.removeAttribute('title');
            generated.delete(control);
        }
    }
    function scan(root) {
        if (!(root instanceof Element)) return;
        const control = root.closest(selector);
        if (control) sync(control);
        root.querySelectorAll(selector).forEach(sync);
    }
    scan(document.body);
    const observer = new MutationObserver(records => {
        for (const record of records) {
            if (record.type === 'attributes') {
                sync(record.target);
            } else {
                const control = record.target instanceof Element && record.target.closest(selector);
                if (control) sync(control);
                record.addedNodes.forEach(scan);
            }
        }
    });
    observer.observe(document.body, {
        subtree: true,
        childList: true,
        attributes: true,
        attributeFilter: ['aria-label']
    });
})();
