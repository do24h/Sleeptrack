(() => {
    const status = document.getElementById('dashboard-score-status');
    if (!status || !window.signalR) return;

    const connection = new signalR.HubConnectionBuilder()
        .withUrl('/hubs/dashboard')
        .withAutomaticReconnect()
        .build();
    const regions = ['dashboard-metrics', 'dashboard-trends', 'dashboard-summary'];
    const rendered = new Map(regions.map(id => [id, document.getElementById(id).innerHTML]));
    let pending = false;
    let refreshing = false;

    async function refresh() {
        pending = true;
        if (refreshing) return;
        refreshing = true;

        try {
            while (pending) {
                pending = false;
                try {
                    const response = await fetch(window.location.href, { cache: 'no-store' });
                    if (!response.ok || response.redirected) continue;

                    const snapshot = new DOMParser().parseFromString(await response.text(), 'text/html');
                    const replacements = regions.map(id => [
                        document.getElementById(id), snapshot.getElementById(id)
                    ]);
                    if (replacements.some(([current, next]) => !current || !next)) continue;

                    let updated = false;
                    for (const [current, next] of replacements) {
                        const markup = next.innerHTML;
                        if (rendered.get(current.id) === markup) continue;

                        const active = document.activeElement;
                        const focusable = 'a[href], button, summary';
                        const focusIndex = Array.from(current.querySelectorAll(focusable)).indexOf(active);
                        if (current.id === 'dashboard-trends') {
                            const oldDetails = current.querySelector('details');
                            const newDetails = next.querySelector('details');
                            if (oldDetails && newDetails) newDetails.open = oldDetails.open;
                            window.Chart?.getChart('sleep-trends')?.destroy();
                        }

                        rendered.set(current.id, markup);
                        current.replaceWith(next);
                        if (focusIndex >= 0) {
                            next.querySelectorAll(focusable)[focusIndex]?.focus({ preventScroll: true });
                        }
                        updated = true;
                    }

                    if (updated) {
                        document.dispatchEvent(new Event('dashboard:updated'));
                        status.replaceChildren(status.dataset.updated);
                    }
                } catch (error) {
                    console.error(error);
                }
            }
        } finally {
            refreshing = false;
        }
    }

    async function start() {
        try {
            await connection.start();
            await refresh();
        } catch (error) {
            console.error(error);
            window.setTimeout(start, 5000);
        }
    }

    connection.on('ScoresUpdated', refresh);
    connection.onreconnected(refresh);
    connection.onclose(() => window.setTimeout(start, 5000));
    void start();
})();
