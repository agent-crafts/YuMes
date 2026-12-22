'use strict';

document.querySelectorAll('[data-department-dialog]').forEach(button => {
    button.addEventListener('click', () => {
        document.getElementById(button.dataset.departmentDialog)?.showModal();
    });
});

document.querySelectorAll('[data-close-department-dialog]').forEach(button => {
    button.addEventListener('click', () => button.closest('dialog')?.close());
});

document.querySelectorAll('[data-department-reopen]').forEach(marker => {
    document.getElementById(marker.dataset.departmentReopen)?.showModal();
});
