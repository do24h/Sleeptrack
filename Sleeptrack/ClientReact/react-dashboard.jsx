(() => {
    const root = document.getElementById('react-dashboard');
    const labels = JSON.parse(root.dataset.labels);
    const label = key => labels[key];
    if (!window.React || !window.ReactDOM) {
        root.querySelector('[role="status"]').textContent = label('Dashboard.React.Failed');
        return;
    }

    const { useEffect, useState } = React;
    const locale = document.documentElement.lang;
    const dateFormat = new Intl.DateTimeFormat(locale, { dateStyle: 'medium', timeZone: 'UTC' });
    const date = value => dateFormat.format(new Date(value.slice(0, 10) + 'T00:00:00Z'));
    const number = new Intl.NumberFormat(locale, { maximumFractionDigits: 1 });
    const hours = new Intl.NumberFormat(locale, { style: 'unit', unit: 'hour', maximumFractionDigits: 2 });
    const minutes = new Intl.NumberFormat(locale, { style: 'unit', unit: 'minute', maximumFractionDigits: 0 });
    const isolate = text => document.documentElement.dir === 'rtl' ? '\u2066' + text + '\u2069' : text;
    const duration = value => value == null ? '—' : isolate(value < 60 ? minutes.format(value) : hours.format(value / 60));
    const score = value => value == null ? '—' : isolate(number.format(value) + '/100');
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
                ? '—' : isolate('± ' + minutes.format(metrics.averageRegularityMinutes)), 'purple'],
            ['Dashboard.HabitsScore', score(metrics.habitScore), 'pink']
        ];
        return (
            <div className="metrics">
                {cards.map(([key, value, color]) => (
                    <section className={'card ' + color} key={key}>
                        <h2>{label(key)}</h2>
                        <strong className="metric">{value}</strong>
                    </section>
                ))}
            </div>
        );
    }

    function Trends({ points }) {
        useEffect(() => {
            renderSleepTrends();
            const chart = window.Chart?.getChart('sleep-trends');
            return () => chart?.destroy();
        }, [points]);

        if (points.length === 0) return <p>{label('Phase4.NoScores')}</p>;
        const chart = {
            labels: points.map(point => date(point.date)),
            datasets: series.map(([key, property, yAxisID]) => ({
                label: label(key), yAxisID,
                data: points.map(point => point[property] == null ? null :
                    yAxisID === 'hours' ? point[property] / 60 : point[property])
            }))
        };
        return (
            <>
                <div className="sleep-trends-chart">
                    <canvas id="sleep-trends" role="img" aria-label={label('Dashboard.Trends')}
                        data-series={JSON.stringify(chart)} />
                </div>
                <details>
                    <summary>{label('Phase4.ShowData')}</summary>
                    <div className="table-scroll">
                        <table className="entries">
                            <thead>
                                <tr>
                                    <th scope="col">{label('Nights.Date')}</th>
                                    {series.map(([key]) => <th key={key} scope="col">{label(key)}</th>)}
                                </tr>
                            </thead>
                            <tbody>
                                {points.map(point => (
                                    <tr key={point.date}>
                                        <th scope="row">{date(point.date)}</th>
                                        {series.map(([, property, , format]) => (
                                            <td key={property}>{format(point[property])}</td>
                                        ))}
                                    </tr>
                                ))}
                            </tbody>
                        </table>
                    </div>
                </details>
            </>
        );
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

        let trendContent = <p role="status">{label('Dashboard.React.Loading')}</p>;
        if (failed) {
            trendContent = (
                <div>
                    <p role="alert">{label('Dashboard.React.Failed')}</p>
                    <button className="button" type="button" onClick={() => refresh(value => value + 1)}>
                        {label('Dashboard.React.Retry')}
                    </button>
                </div>
            );
        } else if (data?.trends.days === days) {
            trendContent = <Trends points={data.trends.points} />;
        }

        return (
            <>
                <p className="sr-only" role="status">{announcement}</p>
                <p><a className="button" href="/nuits/nouvelle/react">{label('Dashboard.LogNight')}</a></p>
                {data && <Metrics metrics={data.metrics} />}
                <div className="dashboard-bottom">
                    <section className="card" aria-labelledby="react-trends-title">
                        <div className="section-head">
                            <h2 id="react-trends-title">{label('Dashboard.Trends')}</h2>
                            <div className="periods" role="group" aria-label={label('Phase4.Period')}>
                                {[7, 30, 90].map(period => (
                                    <button key={period} type="button"
                                        className={days === period ? 'selected' : undefined}
                                        aria-pressed={days === period} onClick={() => setDays(period)}>
                                        {label('Dashboard.Period' + period)}
                                    </button>
                                ))}
                            </div>
                        </div>
                        {trendContent}
                    </section>
                    {data && (
                        <div className="stack dashboard-side">
                            <section className="card cyan">
                                <h2>{label('Dashboard.SleepInsight')}</h2>
                                <p>{data.sleepInsight}</p>
                            </section>
                            <section className="card brown">
                                <h2>{label('Dashboard.LatestNights')}</h2>
                                <ul className="recent-night-list">
                                    {data.recentNights.map(night => (
                                        <li key={night.date}>
                                            {date(night.date)}
                                            <strong>{score(night.score)}</strong>
                                        </li>
                                    ))}
                                </ul>
                            </section>
                        </div>
                    )}
                </div>
            </>
        );
    }

    ReactDOM.createRoot(root).render(<Dashboard />);
})();