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

    const instructionSections = [
        { key: 'identity', title: 'Identity' },
        { key: 'objectives', title: 'Objectives' },
        { key: 'responsibilities', title: 'Responsibilities' },
        { key: 'default-behavior', title: 'Default behavior' },
        { key: 'operating-guidelines', title: 'Operating guidelines' },
        { key: 'communication', title: 'Communication' },
        { key: 'output-guidelines', title: 'Output guidelines' },
        { key: 'boundaries', title: 'Boundaries' }
    ];

    function readInstructionParts(source) {
        const parts = Object.fromEntries(instructionSections.map(section => [section.key, []]));
        const titleToKey = new Map(instructionSections.map(section => [section.title.toLowerCase(), section.key]));
        let current = 'identity';
        for (const line of source.split(/\r?\n/)) {
            const heading = line.match(/^##\s+(.+?)\s*$/);
            const key = heading && titleToKey.get(heading[1].toLowerCase());
            if (key) {
                current = key;
                continue;
            }
            parts[current].push(line);
        }
        return Object.fromEntries(Object.entries(parts).map(([key, lines]) => [key, lines.join('\n').trim()]));
    }

    function writeInstructionParts(group) {
        const source = group.querySelector('[data-instruction-source]');
        const parts = instructionSections.map(section => ({
            ...section,
            value: group.querySelector('[data-instruction-part="' + section.key + '"]')?.value.trim() ?? ''
        }));
        source.value = parts.filter(section => section.value)
            .map(section => '## ' + section.title + '\n' + section.value)
            .join('\n\n');
        for (const section of parts) {
            const status = group.querySelector('[data-instruction-status="' + section.key + '"]');
            if (status) status.textContent = section.value ? 'Configured' : section.key === 'identity' ? 'Required' : 'Optional';
        }
        return source.value;
    }

    function updateInstructionPreview(group) {
        const preview = group.querySelector('[data-instruction-preview]');
        if (!preview) return;
        const compiled = writeInstructionParts(group);
        preview.textContent = compiled || 'Add instruction details in Editor to see a preview.';
    }

    function initializeInstructionEditor(group) {
        if (group.dataset.instructionInitialized) return;
        const source = group.querySelector('[data-instruction-source]');
        if (!source) return;
        source.disabled = false;
        const parts = readInstructionParts(source.value || '');
        for (const section of instructionSections) {
            const field = group.querySelector('[data-instruction-part="' + section.key + '"]');
            if (field) field.value = parts[section.key] || '';
        }
        group.dataset.instructionInitialized = 'true';
        writeInstructionParts(group);
    }

    function selectInstructionTab(tab) {
        const group = tab.closest('[data-instruction-tabs]');
        if (!group) return;
        const tabs = [...group.querySelectorAll('[data-instruction-tab]')];
        for (const item of tabs) {
            const selected = item === tab;
            item.setAttribute('aria-selected', selected ? 'true' : 'false');
            item.tabIndex = selected ? 0 : -1;
            const panel = document.getElementById(item.getAttribute('aria-controls'));
            if (panel) panel.hidden = !selected;
        }
        if (tab.dataset.instructionTab === 'preview') updateInstructionPreview(group);
    }

    function openProfile() {
        dialog.querySelectorAll('[data-instruction-tabs]').forEach(initializeInstructionEditor);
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
    document.addEventListener('click', async event => {
        const link = event.target.closest('[data-agent-dialog-link]');
        if (!link) return;
        link.setAttribute('aria-haspopup', 'dialog');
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

    dialog.addEventListener('click', event => {
        const tab = event.target.closest('[data-instruction-tab]');
        if (tab) {
            selectInstructionTab(tab);
            return;
        }
        const cancel = event.target.closest('[data-close-agent-dialog]');
        if (!cancel || fallback) return;
        event.preventDefault();
        dialog.close();
    });
    dialog.addEventListener('keydown', event => {
        const current = event.target.closest?.('[data-instruction-tab]');
        if (!current) return;
        const group = current.closest('[data-instruction-tabs]');
        const tabs = [...group.querySelectorAll('[data-instruction-tab]')];
        const index = tabs.indexOf(current);
        const nextIndex = event.key === 'ArrowRight' ? (index + 1) % tabs.length
            : event.key === 'ArrowLeft' ? (index - 1 + tabs.length) % tabs.length
            : event.key === 'Home' ? 0
            : event.key === 'End' ? tabs.length - 1 : -1;
        if (nextIndex < 0) return;
        event.preventDefault();
        tabs[nextIndex].focus();
        selectInstructionTab(tabs[nextIndex]);
    });
    dialog.addEventListener('input', event => {
        const input = event.target;
        if (input.matches('[data-instruction-part]')) {
            const group = input.closest('[data-instruction-tabs]');
            if (group) {
                writeInstructionParts(group);
                const previewTab = group.querySelector('[data-instruction-tab="preview"]');
                if (previewTab?.getAttribute('aria-selected') === 'true') updateInstructionPreview(group);
                group.querySelector('[data-instruction-error]').hidden = true;
            }
        }
        if (!input.matches('[data-expected-name]')) return;
        input.setCustomValidity(input.value && input.value !== input.dataset.expectedName
            ? 'The name must match the agent’s current name exactly.' : '');
    });
    dialog.addEventListener('submit', event => {
        const group = event.target.querySelector('[data-instruction-tabs]');
        if (!group) return;
        const compiled = writeInstructionParts(group);
        const source = group.querySelector('[data-instruction-source]');
        const identity = group.querySelector('[data-instruction-part="identity"]');
        const error = group.querySelector('[data-instruction-error]');
        let message = '';
        if (!identity?.value.trim()) message = 'Add an identity for this agent before saving the draft.';
        else if (compiled.length > Number(source.dataset.instructionLimit)) message = 'Instructions must be ' + source.dataset.instructionLimit + ' characters or fewer.';
        if (!message) return;
        event.preventDefault();
        error.textContent = message;
        error.hidden = false;
        const editorTab = group.querySelector('[data-instruction-tab="editor"]');
        selectInstructionTab(editorTab);
        if (!identity.value.trim()) {
            identity.closest('details').open = true;
            identity.focus();
        } else {
            const fields = [...group.querySelectorAll('[data-instruction-part]')];
            fields.find(field => field.value.trim())?.focus();
        }
    });
    dialog.addEventListener('close', () => dialog.replaceChildren());
})();