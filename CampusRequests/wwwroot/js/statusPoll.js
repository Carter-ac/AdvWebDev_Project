/**
 * Keeps request status badges current without a page reload.
 * Polls GET /api/requests/mine and updates every element marked
 * with data-request-status="<request id>".
 */
const LABELS = { Submitted: 'Submitted', InProgress: 'In Progress', Completed: 'Completed' };
const INTERVAL_MS = 3000;

/** Fetches the latest statuses and updates any badge whose status changed. */
async function refreshStatuses() {
    try {
        const response = await fetch('/api/requests/mine', { headers: { Accept: 'application/json' } });
        if (!response.ok) return;

        const items = await response.json();
        for (const item of items) {
            const badge = document.querySelector(`[data-request-status="${item.id}"]`);
            if (!badge) continue;

            const cls = `status status-${item.status.toLowerCase()}`;
            if (badge.className !== cls) {
                badge.className = cls;
                badge.textContent = LABELS[item.status] ?? item.status;
            }
        }
    } catch {
        // Ignore network blips; the next poll will try again.
    }
}

// Skip polling while the tab is hidden to save requests.
setInterval(() => { if (!document.hidden) refreshStatuses(); }, INTERVAL_MS);