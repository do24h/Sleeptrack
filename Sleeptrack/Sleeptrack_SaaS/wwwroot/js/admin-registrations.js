const registrations = document.getElementById('admin-registrations');
const registrationReveal = createLineReveal();
let registrationsChart;
if (registrations && window.Chart) {
    registrationsChart = new window.Chart(registrations, {
        type: 'line',
        data: {
            labels: JSON.parse(registrations.dataset.labels),
            datasets: [{
                data: JSON.parse(registrations.dataset.counts),
                borderColor: '#429c25', backgroundColor: '#429c2526', fill: true
            }]
        },
        plugins: [registrationReveal.plugin],
        options: {
            maintainAspectRatio: false,
            animation: false,
            locale: document.documentElement.lang,
            plugins: { legend: { display: false } },
            scales: {
                x: { ticks: { maxTicksLimit: 7 } },
                y: { beginAtZero: true, ticks: { precision: 0 } }
            }
        }
    });
    function animateRegistrationsOnArrival() {
        requestAnimationFrame(async () => {
            await (document.activeViewTransition ?? window.sleeptrackPageTransition)?.finished;
            registrationReveal.playWhenVisible(registrationsChart);
        });
    }

    let registrationAnimationQueued = document.readyState === 'complete';
    if (registrationAnimationQueued) animateRegistrationsOnArrival();
    window.addEventListener('pageshow', event => {
        if (event.persisted || !registrationAnimationQueued) {
            registrationAnimationQueued = true;
            animateRegistrationsOnArrival();
        }
    });
}

const adminPeriod = document.querySelector('[data-admin-period]');
if (adminPeriod && registrations) {
    const summarySelector = '[data-admin-period-summary]';
    const summaries = document.querySelector(summarySelector);
    const panels = [...document.querySelectorAll('[data-admin-period-panel]')];
    let pendingRequest;

    async function changePeriod(url, remember) {
        pendingRequest?.abort();
        const request = new AbortController();
        pendingRequest = request;

        try {
            const response = await fetch(url, { signal: request.signal });
            if (!response.ok || response.redirected) throw new Error('Dashboard unavailable');

            const html = new DOMParser().parseFromString(await response.text(), 'text/html');
            const chartData = html.getElementById('admin-registrations');
            const newSummary = html.querySelector(summarySelector);
            const newPanels = panels.map(panel =>
                html.querySelector(`[data-admin-period-panel="${panel.dataset.adminPeriodPanel}"]`));
            const selected = html.querySelector('[data-admin-period] [aria-pressed="true"]');
            if (!chartData || !newSummary || !selected || newPanels.some(panel => !panel)) {
                throw new Error('Dashboard data missing');
            }
            if (request.signal.aborted) return;

            registrations.dataset.labels = chartData.dataset.labels;
            registrations.dataset.counts = chartData.dataset.counts;
            if (registrationsChart) {
                registrationsChart.data.labels = JSON.parse(chartData.dataset.labels);
                registrationsChart.data.datasets[0].data = JSON.parse(chartData.dataset.counts);
                registrationsChart.update('none');
                registrationReveal.play(registrationsChart);
            }
            summaries.textContent = newSummary.textContent;
            panels.forEach((panel, index) => panel.replaceChildren(...newPanels[index].childNodes));
            adminPeriod.querySelectorAll('button[name="days"]').forEach(button => {
                const active = button.value === selected.value;
                button.classList.toggle('selected', active);
                button.setAttribute('aria-pressed', String(active));
            });
            if (remember && url.href !== window.location.href) history.pushState(null, '', url);
        } catch {
            if (!request.signal.aborted) window.location.assign(url);
        }
    }

    adminPeriod.addEventListener('submit', event => {
        if (!event.submitter) return;
        event.preventDefault();
        const url = new URL(adminPeriod.action, window.location.href);
        url.searchParams.set('days', event.submitter.value);
        changePeriod(url, true);
    });

    window.addEventListener('popstate', () => changePeriod(new URL(window.location.href), false));
}
