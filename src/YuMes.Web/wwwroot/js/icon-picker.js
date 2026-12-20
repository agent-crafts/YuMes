'use strict';
(() => {
    const selector = '[data-icon-picker]';
    const popoverFor = picker => picker.querySelector('[data-icon-picker-popover]');
    const openPickers = () => document.querySelectorAll(selector + '[open]');

    // An element in the browser top layer is not clipped by an ancestor dialog.
    // Keep the radios inside their original form; only their rendering is elevated.
    function positionPalette(picker) {
        const popover = popoverFor(picker);
        const trigger = picker.querySelector('summary').getBoundingClientRect();
        const viewport = window.visualViewport;
        const inset = 12;
        const gap = 6;
        const left = (viewport?.offsetLeft ?? 0) + inset;
        const top = (viewport?.offsetTop ?? 0) + inset;
        const right = left + (viewport?.width ?? document.documentElement.clientWidth) - 2 * inset;
        const bottom = top + (viewport?.height ?? document.documentElement.clientHeight) - 2 * inset;

        popover.style.maxWidth = Math.max(0, right - left) + 'px';
        popover.style.maxHeight = Math.max(0, bottom - top) + 'px';
        const { width, height } = popover.getBoundingClientRect();
        const below = bottom - trigger.bottom - gap;
        const above = trigger.top - gap - top;
        const preferredTop = below >= height || below >= above
            ? trigger.bottom + gap
            : trigger.top - gap - height;

        popover.style.left = Math.max(left, Math.min(trigger.right - width, right - width)) + 'px';
        popover.style.top = Math.max(top, Math.min(preferredTop, bottom - height)) + 'px';
    }

    function setOpen(picker, open) {
        const popover = popoverFor(picker);
        if (open && picker.closest('dialog:not([open])')) open = false;
        if (open) {
            openPickers().forEach(other => { if (other !== picker) setOpen(other, false); });
            picker.open = true;
            if (typeof popover.showPopover === 'function' && !popover.matches(':popover-open')) {
                popover.showPopover();
            }
            positionPalette(picker);
        } else {
            if (typeof popover.hidePopover === 'function' && popover.matches(':popover-open')) {
                popover.hidePopover();
            }
            picker.open = false;
        }
    }

    // The native details trigger supports mouse, touch and keyboard activation.
    // Capture toggle events so dynamically loaded pickers use the same behavior.
    document.addEventListener('toggle', event => {
        const picker = event.target;
        if (picker instanceof Element && picker.matches(selector)) setOpen(picker, picker.open);
    }, true);

    document.addEventListener('change', event => {
        const input = event.target;
        if (!(input instanceof Element) || !input.matches(selector + ' input[type="radio"]')) return;
        const picker = input.closest(selector);
        const preview = picker.querySelector('[data-icon-picker-preview]');
        const tile = input.nextElementSibling;
        const trigger = picker.querySelector('summary');
        preview.replaceChildren(...Array.from(tile.children, child => child.cloneNode(true)));
        const label = trigger.dataset.iconPickerLabel + ': ' + input.getAttribute('aria-label');
        trigger.setAttribute('aria-label', label);
        trigger.title = label;
        setOpen(picker, false);
        trigger.focus();
    });

    document.addEventListener('invalid', event => {
        if (!(event.target instanceof Element)) return;
        const picker = event.target.closest(selector);
        if (picker) setOpen(picker, true);
    }, true);

    document.addEventListener('click', event => {
        openPickers().forEach(picker => {
            if (!picker.contains(event.target)) setOpen(picker, false);
        });
    });

    document.addEventListener('keydown', event => {
        if (event.key !== 'Escape') return;
        const picker = openPickers()[0];
        if (!picker) return;
        event.preventDefault();
        setOpen(picker, false);
        picker.querySelector('summary').focus();
    });

    document.addEventListener('close', event => {
        if (!(event.target instanceof Element) || !event.target.matches('dialog')) return;
        event.target.querySelectorAll(selector + '[open]').forEach(picker => setOpen(picker, false));
    }, true);

    let frame = 0;
    function schedulePosition() {
        if (frame || !openPickers().length) return;
        frame = requestAnimationFrame(() => {
            frame = 0;
            openPickers().forEach(positionPalette);
        });
    }
    document.addEventListener('scroll', schedulePosition, true);
    window.addEventListener('resize', schedulePosition);
    window.visualViewport?.addEventListener('resize', schedulePosition);
    window.visualViewport?.addEventListener('scroll', schedulePosition);
})();
