/**
 * Live refresh for server-rendered pages.
 * Every INTERVAL_MS it re-fetches the current URL (so search/filter query
 * strings are kept) and replaces the contents of each [data-live-region]
 * with the fresh version, matched by the attribute's value.
 */
const INTERVAL_MS = 3000;

/** Strips antiforgery token inputs, which differ on every render, so they don't look like changes. */
function normalize(html) {
    return html.replace(/<input[^>]*__RequestVerificationToken[^>]*>/g, '');
}

/** Re-fetches this page and swaps in any live region whose content changed. */
async function refresh() {
    if (document.hidden) return; // don't poll in background tabs

    try {
        const response = await fetch(window.location.href, { credentials: 'same-origin' });
        if (!response.ok || response.redirected) return; // e.g. session expired

        const doc = new DOMParser().parseFromString(await response.text(), 'text/html');

        document.querySelectorAll('[data-live-region]').forEach(region => {
            const name = region.getAttribute('data-live-region');
            const fresh = doc.querySelector(`[data-live-region="${name}"]`);

            // Don't swap under someone who is using a control inside the region.
            if (!fresh || region.contains(document.activeElement)) return;

            if (normalize(fresh.innerHTML) !== normalize(region.innerHTML)) {
                region.innerHTML = fresh.innerHTML;
            }
        });
    } catch {
        // Ignore network blips; the next poll will try again.
    }
}

setInterval(refresh, INTERVAL_MS);