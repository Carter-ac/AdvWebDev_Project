// Please see documentation at https://learn.microsoft.com/aspnet/core/client-side/bundling-and-minification
// for details on configuring this project to bundle and minify static web assets.

// Write your JavaScript code.

/**
 * Shows a Bootstrap confirmation dialog instead of the browser's confirm().
 * @param {string} message 
 * @param {{title?: string, okText?: string, okClass?: string}} [options] 
 * @returns {Promise<boolean>} 
 */
function confirmDialog(message, { title = 'Please confirm', okText = 'Delete', okClass = 'btn-danger' } = {}) {
    const el = document.getElementById('confirmModal');
    const modal = bootstrap.Modal.getOrCreateInstance(el);
    const ok = document.getElementById('confirmOk');

    document.getElementById('confirmTitle').textContent = title;
    document.getElementById('confirmBody').textContent = message;
    ok.textContent = okText;
    ok.className = `btn ${okClass}`;

    return new Promise(resolve => {
        let confirmed = false;
        const onOk = () => { confirmed = true; modal.hide(); };

        ok.addEventListener('click', onOk, { once: true });
        el.addEventListener('hidden.bs.modal', () => {
            ok.removeEventListener('click', onOk);
            resolve(confirmed);
        }, { once: true });

        modal.show();
    });
}

// Reads data-confirm-* attributes into confirmDialog options.
function confirmOptions(el) {
    return {
        title: el.dataset.confirmTitle ?? 'Please confirm',
        okText: el.dataset.confirmOk ?? 'Delete',
        okClass: el.dataset.confirmStyle ?? 'btn-danger'
    };
}

// Forms: ask before submitting.
document.addEventListener('submit', async (e) => {
    const form = e.target;
    if (!form.matches?.('form[data-confirm]')) return;

    e.preventDefault();
    if (await confirmDialog(form.dataset.confirm, confirmOptions(form))) {
        HTMLFormElement.prototype.submit.call(form);
    }
}, true);

// Buttons/links
document.addEventListener('click', async (e) => {
    const el = e.target.closest('[data-confirm]:not(form)');
    if (!el) return;

    if (el.dataset.confirmed) {
        delete el.dataset.confirmed;
        return;
    }

    e.preventDefault();
    e.stopImmediatePropagation();

    if (await confirmDialog(el.dataset.confirm, confirmOptions(el))) {
        el.dataset.confirmed = '1';
        el.click();               // replay the click so the original handler runs
    }
}, true);