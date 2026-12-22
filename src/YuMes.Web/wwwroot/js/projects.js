'use strict';

document.querySelectorAll('[data-project-dialog]').forEach(button => {
    button.addEventListener('click', () => {
        document.getElementById(button.dataset.projectDialog)?.showModal();
    });
});

document.querySelectorAll('[data-close-project-dialog]').forEach(button => {
    button.addEventListener('click', () => button.closest('dialog')?.close());
});

document.querySelector('[data-open-on-load="true"]')?.showModal();

const assignDialog = document.getElementById('project-assign');
const searchForm = assignDialog?.querySelector('.project-member-search');
if (searchForm) {
    const button = searchForm.querySelector('[data-member-search-button]');
    const icon = button.querySelector('[data-member-search-icon]');
    const spinner = document.createElement('span');
    spinner.className = 'save-spinner';
    spinner.setAttribute('aria-hidden', 'true');
    spinner.hidden = true;
    button.append(spinner);
    const results = assignDialog.querySelector('[data-member-search-results]');
    const error = assignDialog.querySelector('[data-member-search-error]');

    const form = assignDialog.querySelector('[data-member-assign-form]');
    const selected = new Map();
    const preferences = new Map();
    const all = form.querySelector('[data-member-select-all]');
    const submit = form.querySelector('button[type="submit"]');
    const roleFor = option => option.closest('.project-member-row').querySelector('[data-member-role]');
    const choose = (id, role) => {
        if (role === 'ProjectManager') {
            for (const [other, value] of selected) {
                if (other !== id && value === 'ProjectManager') {
                    selected.set(other, 'User');
                    preferences.set(other, 'User');
                }
            }
        }
        selected.set(id, role);
        preferences.set(id, role);
    };
    const refresh = () => {
        const options = [...results.querySelectorAll('[data-member-option]')];
        options.forEach(option => {
            option.checked = selected.has(option.value);
            roleFor(option).value = selected.get(option.value) || preferences.get(option.value) || 'User';
        });
        all.disabled = !options.length;
        all.checked = options.length > 0 && options.every(option => option.checked);
        all.indeterminate = !all.checked && options.some(option => option.checked);
        const inputs = [];
        for (const [id, role] of selected) {
            for (const [name, value] of [['userIds', id], ['roles', role]]) {
                const input = document.createElement('input');
                input.type = 'hidden'; input.name = name; input.value = value;
                inputs.push(input);
            }
        }
        form.querySelector('[data-member-selected-inputs]').replaceChildren(...inputs);
        form.querySelector('[data-member-selection-count]').textContent = selected.size + ' selected';
        if (submit) submit.disabled = selected.size === 0;
    };
    results.addEventListener('change', event => {
        const row = event.target.closest('.project-member-row');
        const option = row?.querySelector('[data-member-option]');
        if (!option) return;
        const role = roleFor(option).value;
        preferences.set(option.value, role);
        if (option.checked) choose(option.value, role);
        else selected.delete(option.value);
        refresh();
    });
    all.addEventListener('change', () => {
        results.querySelectorAll('[data-member-option]').forEach(option => {
            if (all.checked) {
                if (!selected.has(option.value)) choose(option.value, roleFor(option).value);
            } else selected.delete(option.value);
        });
        refresh();
    });
    assignDialog.addEventListener('close', () => { selected.clear(); preferences.clear(); refresh(); });
    refresh();

    async function search(url) {
        if (button.disabled) return;
        button.disabled = true;
        button.setAttribute('aria-label', 'Searching');
        icon.style.display = 'none';
        spinner.hidden = false;
        results.setAttribute('aria-busy', 'true');
        error.hidden = true;
        try {
            const response = await fetch(url, { headers: { Accept: 'text/html' } });
            if (!response.ok || response.redirected) throw new Error('Search failed');
            const page = new DOMParser().parseFromString(await response.text(), 'text/html');
            const incoming = page.querySelector('[data-member-search-results]');
            if (!incoming) throw new Error('Search results unavailable');
            results.replaceChildren(...incoming.childNodes);
            refresh();
        } catch {
            error.textContent = 'Could not search accounts. Please try again.';
            error.hidden = false;
        } finally {
            button.disabled = false;
            button.setAttribute('aria-label', 'Search');
            icon.style.display = '';
            spinner.hidden = true;
            results.removeAttribute('aria-busy');
        }
    }

    searchForm.addEventListener('submit', event => {
        event.preventDefault();
        const url = new URL(searchForm.action, location.href);
        url.search = new URLSearchParams(new FormData(searchForm)).toString();
        search(url);
    });

    results.addEventListener('click', event => {
        const link = event.target.closest('.project-member-pagination a');
        if (!link || event.ctrlKey || event.metaKey || event.shiftKey || event.altKey) return;
        event.preventDefault();
        search(link.href);
    });
}

const profileTabs = [...document.querySelectorAll('[data-project-profile-tab]')];
const profilePanels = [...document.querySelectorAll('[data-project-profile-panel]')];
if (profileTabs.length && profilePanels.length) {
    const selectProfileTab = tab => {
        const selected = profileTabs.find(link => link.dataset.projectProfileTab === tab) || profileTabs[0];
        profileTabs.forEach(link => {
            if (link === selected) link.setAttribute('aria-current', 'page');
            else link.removeAttribute('aria-current');
        });
        profilePanels.forEach(panel => {
            panel.hidden = panel.dataset.projectProfilePanel !== selected.dataset.projectProfileTab;
        });
    };
    profileTabs.forEach(link => link.addEventListener('click', event => {
        if (event.defaultPrevented || event.button !== 0 || event.ctrlKey || event.metaKey || event.shiftKey || event.altKey) return;
        event.preventDefault();
        if (link.getAttribute('aria-current') === 'page') return;
        history.pushState(null, '', link.href);
        selectProfileTab(link.dataset.projectProfileTab);
    }));
    window.addEventListener('popstate', () => selectProfileTab(new URLSearchParams(location.search).get('tab')?.toLowerCase()));
}

document.querySelectorAll('[data-project-role-change]').forEach(select => {
    const dialog = document.getElementById(select.dataset.projectRoleChange);
    if (!dialog) return;
    select.addEventListener('change', () => {
        if (select.value === 'ProjectManager') dialog.showModal();
    });
    dialog.addEventListener('close', () => { select.value = 'User'; });
});
