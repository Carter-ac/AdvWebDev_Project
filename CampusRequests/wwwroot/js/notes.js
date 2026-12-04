/**
 * notes.js - sends note forms to the REST API with fetch instead of a page post.
 *
 * Forms opt in with data-note-api = create | edit | delete | resolve:
 *   create  -> POST   /api/notes                 (needs data-request-id)
 *   edit    -> PUT    /api/notes/{data-note-id}
 *   delete  -> DELETE /api/notes/{data-note-id}  (optional data-note-confirm text)
 *   resolve -> PUT    /api/requests/{data-request-id}/resolve (staff, with note)
 * The textarea must be named "text". On success the page reloads so the
 * server-rendered list stays the single source of truth.
 */
(function () {
    'use strict';

    /** Pull a readable message out of an ASP.NET error response. */
    async function errorMessage(res) {
        try {
            const raw = await res.text();
            try {
                const data = JSON.parse(raw);
                if (typeof data === 'string') return data;
                if (data.errors) return Object.values(data.errors).flat()[0];
                if (data.title) return data.title;
            } catch { /* not JSON */ }
            if (raw) return raw;
        } catch { /* ignore */ }
        if (res.status === 403) return 'You are not allowed to do that.';
        if (res.status === 401) return 'Please log in again.';
        return 'Something went wrong. Please try again.';
    }

    /** Show an error inside the form (creates the alert line if missing). */
    function showError(form, message) {
        let box = form.querySelector('[data-note-error]');
        if (!box) {
            box = document.createElement('div');
            box.className = 'text-danger small mt-2';
            box.setAttribute('role', 'alert');
            box.setAttribute('data-note-error', '');
            form.appendChild(box);
        }
        box.textContent = message;
    }

    /** @param {SubmitEvent} e */
    document.addEventListener('submit', async (e) => {
        const form = e.target.closest?.('form[data-note-api]');
        if (!form) return;
        e.preventDefault();

        const kind = form.dataset.noteApi;
        const noteId = form.dataset.noteId;
        const requestId = form.dataset.requestId;
        const text = form.querySelector('[name="text"]')?.value ?? '';

        if (kind === 'delete') {
            const ok = await confirmDialog(
                form.dataset.noteConfirm || 'Delete this note?',
                { title: 'Delete note', okText: 'Delete', okClass: 'btn-danger' });
            if (!ok) return;
        }

        let url, method, body;
        switch (kind) {
            case 'create':
                url = '/api/notes'; method = 'POST';
                body = { requestId: Number(requestId), text };
                break;
            case 'edit':
                url = `/api/notes/${noteId}`; method = 'PUT';
                body = { text };
                break;
            case 'delete':
                url = `/api/notes/${noteId}`; method = 'DELETE';
                break;
            case 'resolve':
                url = `/api/requests/${requestId}/resolve`; method = 'PUT';
                body = text; // endpoint takes a bare JSON string
                break;
            default:
                return;
        }

        const buttons = form.querySelectorAll('button');
        buttons.forEach(b => b.disabled = true);
        try {
            const res = await fetch(url, {
                method,
                credentials: 'same-origin',
                headers: body !== undefined ? { 'Content-Type': 'application/json' } : {},
                body: body !== undefined ? JSON.stringify(body) : undefined
            });
            if (!res.ok) {
                showError(form, await errorMessage(res));
                buttons.forEach(b => b.disabled = false);
                return;
            }
            location.reload();
        } catch {
            showError(form, 'Network error. Please try again.');
            buttons.forEach(b => b.disabled = false);
        }
    });
    
    /**
     * Live character counter for any textarea[maxlength] inside a note form.
     * Adds a small "123 / 1500" line under the box.
     */
    document.querySelectorAll('form[data-note-api] textarea[maxlength]').forEach(area => {
        const max = Number(area.getAttribute('maxlength'));
        const counter = document.createElement('div');
        counter.className = 'form-text text-end';
        counter.setAttribute('aria-live', 'polite');
        area.insertAdjacentElement('afterend', counter);

        const update = () => {
            const left = max - area.value.length;
            counter.textContent = `${area.value.length} / ${max}` +
                (left === 0 ? ' - limit reached' : '');
        };
        area.addEventListener('input', update);
        update();
    });
})();