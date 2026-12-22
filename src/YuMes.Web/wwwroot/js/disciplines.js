'use strict';

document.querySelectorAll('[data-discipline-dialog]').forEach(button => {
    button.addEventListener('click', () => {
        document.getElementById(button.dataset.disciplineDialog)?.showModal();
    });
});

document.querySelectorAll('[data-close-discipline-dialog]').forEach(button => {
    button.addEventListener('click', () => button.closest('dialog')?.close());
});

document.querySelectorAll('[data-discipline-reopen]').forEach(marker => {
    document.getElementById(marker.dataset.disciplineReopen)?.showModal();
});
