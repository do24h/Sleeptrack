(() => {
    const root = document.getElementById('react-dashboard');
    const labels = JSON.parse(root.dataset.labels);
    const label = key => labels[key];
    if (!window.React || !window.ReactDOM) {
        root.querySelector('[role="status"]').textContent = label('Dashboard.React.Failed');
        return;
    }

    const { createElement: h, useEffect, useState } = React;
    const locale = document.documentElement.lang;
    const dateFormat = new Intl.DateTimeFormat(locale, { dateStyle: 'medium', timeZone: 'UTC' });
    const date = value => dateFormat.format(new Date(value.slice(0, 10) + 'T00:00:00Z'));
    const number = new Intl.NumberFormat(locale, { maximumFractionDigits: 1 });
    const hours = new Intl.NumberFormat(locale, { style: 'unit', unit: 'hour', maximumFractionDigits: 2 });
    const minutes = new Intl.NumberFormat(locale, { style: 'unit', unit: 'minute', maximumFractionDigits: 0 });
    const duration = value => value == null ? '—' : value < 60 ? minutes.format(value) : hours.format(value / 60);
    const score = value => value == null ? '—' : number.format(value) + '/100';
    const series = [
        ['Dashboard.SleepScore', 'score', 'score', score],
        ['Phase4.DurationHours', 'minutesAsleep', 'hours', duration],
        ['Phase4.BedDeviation', 'bedtimeDeviation', 'hours', duration],
        ['Phase4.WakeDeviation', 'wakeDeviation', 'hours', duration]
    ];

    function Metrics({ metrics }) {
        const cards = [
            ['Dashboard.SleepScore', score(metrics.sleepScore), 'blue'],
            ['Dashboard.Duration', duration(metrics.minutesAsleep), ''],
            ['Dashboard.Regularity', metrics.averageRegularityMinutes == null
                ? '—' : '± ' + minutes.format(metrics.averageRegularityMinutes), 'purple'],
            ['Dashboard.HabitsScore', score(metrics.habitScore), 'pink']
        ];
        return h('div', { className: 'metrics' }, cards.map(([key, value, color]) =>
            h('section', { className: 'card ' + color, key },
                h('h2', null, label(key)), h('strong', { className: 'metric' }, value))));
    }

    function Trends({ points }) {
        useEffect(() => {
            renderSleepTrends();
            const chart = window.Chart?.getChart('sleep-trends');
            return () => chart?.destroy();
        }, [points]);

        if (points.length === 0) return h('p', null, label('Phase4.NoScores'));
        const chart = {
            labels: points.map(point => date(point.date)),
            datasets: series.map(([key, property, yAxisID]) => ({
                label: label(key), yAxisID,
                data: points.map(point => point[property] == null ? null :
                    yAxisID === 'hours' ? point[property] / 60 : point[property])
            }))
        };
        return h(React.Fragment, null,
            h('div', { className: 'sleep-trends-chart' },
                h('canvas', { id: 'sleep-trends', role: 'img', 'aria-label': label('Dashboard.Trends'),
                    'data-series': JSON.stringify(chart) })),
            h('details', null,
                h('summary', null, label('Phase4.ShowData')),
                h('div', { className: 'table-scroll' }, h('table', { className: 'entries' },
                    h('thead', null, h('tr', null, ['Nights.Date', ...series.map(column => column[0])]
                        .map(key => h('th', { key, scope: 'col' }, label(key))))),
                    h('tbody', null, points.map(point => h('tr', { key: point.date },
                        h('th', { scope: 'row' }, date(point.date)),
                        series.map(([, property, , format]) => h('td', { key: property }, format(point[property]))))))))));
    }

    function Dashboard() {
        const [days, setDays] = useState(7);
        const [revision, refresh] = useState(0);
        const [data, setData] = useState(null);
        const [failed, setFailed] = useState(false);
        const [announcement, setAnnouncement] = useState('');

        useEffect(() => {
            if (!window.signalR) return;
            const connection = new signalR.HubConnectionBuilder().withUrl('/hubs/dashboard')
                .withAutomaticReconnect().build();
            const reload = () => refresh(value => value + 1);
            connection.on('ScoresUpdated', reload);
            connection.onreconnected(reload);
            connection.start().catch(console.warn);
            return () => { void connection.stop(); };
        }, []);

        useEffect(() => {
            const request = new AbortController();
            setFailed(false);
            setAnnouncement('');
            async function load() {
                try {
                    const response = await fetch(root.dataset.api + '?days=' + days, {
                        signal: request.signal, headers: { Accept: 'application/json' }
                    });
                    if (!response.ok || response.redirected) throw new Error(response.status);
                    const result = await response.json();
                    if (request.signal.aborted) return;
                    setData(result);
                    setAnnouncement(label('Dashboard.ScoresUpdated'));
                } catch {
                    if (!request.signal.aborted) setFailed(true);
                }
            }
            void load();
            return () => request.abort();
        }, [days, revision]);

        return h(React.Fragment, null,
            h('p', { className: 'sr-only', role: 'status' }, announcement),
            h('p', null, h('a', { className: 'button', href: '/nuits/nouvelle/react' }, label('Dashboard.LogNight'))),
            data && h(Metrics, { metrics: data.metrics }),
            h('div', { className: 'dashboard-bottom' },
                h('section', { className: 'card', 'aria-labelledby': 'react-trends-title' },
                    h('div', { className: 'section-head' },
                        h('h2', { id: 'react-trends-title' }, label('Dashboard.Trends')),
                        h('div', { className: 'periods', role: 'group', 'aria-label': label('Phase4.Period') },
                            [7, 30, 90].map(period => h('button', { key: period, type: 'button',
                                className: days === period ? 'selected' : null, 'aria-pressed': days === period,
                                onClick: () => setDays(period) }, label('Dashboard.Period' + period))))),
                    failed ? h('div', null, h('p', { role: 'alert' }, label('Dashboard.React.Failed')),
                        h('button', { className: 'button', type: 'button', onClick: () => refresh(value => value + 1) },
                            label('Dashboard.React.Retry'))) :
                        data?.trends.days === days ? h(Trends, { points: data.trends.points }) :
                            h('p', { role: 'status' }, label('Dashboard.React.Loading'))),
                data && h('div', { className: 'stack dashboard-side' },
                    h('section', { className: 'card cyan' },
                        h('h2', null, label('Dashboard.SleepInsight')), h('p', null, data.sleepInsight)),
                    h('section', { className: 'card brown' },
                        h('h2', null, label('Dashboard.LatestNights')),
                        h('ul', { className: 'recent-night-list' }, data.recentNights.map(night =>
                            h('li', { key: night.date }, date(night.date), h('strong', null, score(night.score)))))))));
    }

    ReactDOM.createRoot(root).render(h(Dashboard));
})();