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
    const wholeNumber = new Intl.NumberFormat(locale, { maximumFractionDigits: 0 });
    const twoDigits = new Intl.NumberFormat(locale, { minimumIntegerDigits: 2 });
    const isolate = text => document.documentElement.dir === 'rtl' ? '\u2066' + text + '\u2069' : text;
    const score = value => value == null ? '—' : isolate(number.format(value) + '/100');
    function duration(value) {
        if (value == null) return '—';
        const rounded = Math.round(value);
        if (rounded < 60) return isolate(label('Nights.Minutes').replace('{0}', wholeNumber.format(rounded)));
        return isolate(label('Nights.DurationDisplay')
            .replace('{0}', wholeNumber.format(Math.floor(rounded / 60)))
            .replace(/\{1(?::[^}]+)?\}/, twoDigits.format(rounded % 60)));
    }

    const series = [
        ['Dashboard.SleepScore', 'score', 'score', score],
        ['Phase4.DurationHours', 'minutesAsleep', 'hours', duration],
        ['Phase4.BedDeviation', 'bedtimeDeviation', 'hours', duration],
        ['Phase4.WakeDeviation', 'wakeDeviation', 'hours', duration]
    ];

    function Metrics({ metrics, display }) {
        const { sleepScore, habitScore, minutesAsleep, targetSleepHours, averageRegularityMinutes } = metrics;
        const durationProgress = targetSleepHours > 0
            ? Math.min(100, Math.round((minutesAsleep ?? 0) / (targetSleepHours * 60) * 100)) : 0;
        const regularityProgress = Math.max(0, Math.min(100,
            Math.round(100 - (averageRegularityMinutes ?? 0) / 90 * 100)));

        return (
            <div className="metrics" aria-label={label('Dashboard.LatestSummary')}>
                <section className="card blue" aria-labelledby="sleep-score-title">
                    <p id="sleep-score-title">{label('Dashboard.SleepScore')}</p>
                    {sleepScore == null ? (
                        <>
                            <p>{label('Dashboard.NoScore')}</p>
                            <a href="/nuits/nouvelle">{label('Dashboard.LogFirstNight')}</a>
                        </>
                    ) : (
                        <>
                            <div className="dashboard-score-dial" dir="ltr">
                                <svg viewBox="0 0 160 160" aria-hidden="true">
                                    <circle className="dashboard-score-dial__track" cx="80" cy="80" r="64" />
                                    <circle className="dashboard-score-dial__fill" cx="80" cy="80" r="64"
                                        pathLength="100" strokeDasharray="100" strokeDashoffset={100 - sleepScore}
                                        transform="rotate(-90 80 80)" />
                                </svg>
                                <div className="dashboard-score-dial__value">
                                    <strong>{wholeNumber.format(sleepScore)}</strong><small>/100</small>
                                </div>
                            </div>
                            <progress max="100" value={sleepScore} aria-label={label('Dashboard.SleepScore')} />
                            <small>{display.scoreDate}</small>
                        </>
                    )}
                </section>
                <section className="card" aria-labelledby="duration-title">
                    <p id="duration-title">{label('Dashboard.Duration')}</p>
                    <strong className="metric">{display.duration ? isolate(display.duration) : '—'}</strong>
                    <p className="muted">{label('Dashboard.Goal')}: <bdi>{display.goal}</bdi></p>
                    <progress max="100" value={durationProgress} aria-label={label('Dashboard.DurationProgress')} />
                    <small>{label('Dashboard.LatestNight')}</small>
                </section>
                <section className="card purple" aria-labelledby="regularity-title">
                    <p id="regularity-title">{label('Dashboard.Regularity')}</p>
                    <strong className="metric">{display.regularity ? isolate(display.regularity) : '—'}</strong>
                    {display.regularity ? (
                        <>
                            <p className="muted">{label('Dashboard.Last14Days')}</p>
                            <progress max="100" value={regularityProgress} aria-label={label('Dashboard.RegularityProgress')} />
                            <small>{display.regularityBreakdown}</small>
                        </>
                    ) : <p>{label('Dashboard.NoRegularity')}</p>}
                </section>
                <section className="card pink" aria-labelledby="habit-score-title">
                    <p id="habit-score-title">{label('Dashboard.HabitsScore')}</p>
                    {habitScore == null ? (
                        <>
                            <p>{label('Dashboard.NoHabitScore')}</p>
                            <a href="/jours">{label('Dashboard.LogHabits')}</a>
                        </>
                    ) : (
                        <>
                            <strong className="metric"><bdi dir="ltr">{wholeNumber.format(habitScore)}<small>/100</small></bdi></strong>
                            <progress max="100" value={habitScore} aria-label={label('Dashboard.HabitsScore')} />
                            <small>{label('Dashboard.Informative')}</small>
                        </>
                    )}
                </section>
            </div>
        );
    }

    function Trends({ points, display }) {
        const [activeMetric, setActiveMetric] = useState(0);
        useEffect(() => {
            renderSleepTrends();
            const chart = window.Chart?.getChart('sleep-trends');
            return () => chart?.destroy();
        }, [points, activeMetric]);

        if (points.length === 0) return <p>{label('Phase4.NoScores')}</p>;
        const chart = {
            labels: points.map(point => date(point.date)),
            datasets: series.map(([key, property, yAxisID], index) => ({
                label: label(key), yAxisID, hidden: index !== activeMetric,
                data: points.map(point => point[property] == null ? null :
                    yAxisID === 'hours' ? point[property] / 60 : point[property])
            }))
        };
        return (
            <>
                <div className="sleep-trends-tabs" role="group" aria-label={label('Dashboard.Trends')}>
                    {series.map(([key], index) => (
                        <button key={key} type="button" aria-pressed={index === activeMetric}
                            aria-controls="sleep-trends" onClick={() => setActiveMetric(index)}>
                            {label(key)}
                        </button>
                    ))}
                </div>
                <div className="sleep-trends-chart">
                    <canvas id="sleep-trends" role="img" aria-label={label('Dashboard.Trends')}
                        aria-describedby="sleep-trends-description" data-series={JSON.stringify(chart)}
                        data-score-axis={label('Phase4.ScoreAxis')} data-hours-axis={label('Phase4.HoursAxis')}
                        data-date-axis={label('Nights.Date')} />
                </div>
                <p id="sleep-trends-description">{display.coverage} · {display.average}</p>
                {display.comparison && <p>{display.comparison}</p>}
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
        const [days, setDays] = useState(() => {
            const requested = Number(new URLSearchParams(window.location.search).get('days'));
            return [7, 30, 90].includes(requested) ? requested : 7;
        });
        const [revision, refresh] = useState(0);
        const [data, setData] = useState(null);
        const [failed, setFailed] = useState(false);
        const [announcement, setAnnouncement] = useState('');
        const liveUpdate = React.useRef(false);

        function selectPeriod(period) {
            const url = new URL(window.location.href);
            url.searchParams.set('days', period);
            window.history.replaceState(null, '', url);
            setDays(period);
        }

        useEffect(() => {
            if (!window.signalR) return;
            const connection = new signalR.HubConnectionBuilder().withUrl('/tableau-de-bord/actualisations')
                .withAutomaticReconnect().build();
            const reload = () => refresh(value => value + 1);
            connection.on('ScoresUpdated', () => {
                liveUpdate.current = true;
                reload();
            });
            connection.onreconnected(reload);
            connection.start().catch(console.warn);
            return () => { void connection.stop(); };
        }, []);

        useEffect(() => {
            const reloadWhenVisible = () => {
                if (document.visibilityState === 'visible') refresh(value => value + 1);
            };
            const interval = window.setInterval(reloadWhenVisible, 30000);
            document.addEventListener('visibilitychange', reloadWhenVisible);
            return () => {
                window.clearInterval(interval);
                document.removeEventListener('visibilitychange', reloadWhenVisible);
            };
        }, []);

        useEffect(() => {
            const request = new AbortController();
            let retryTimer;
            setFailed(false);
            setAnnouncement('');
            async function load(attempt = 0) {
                try {
                    const response = await fetch(root.dataset.api + '?days=' + days, {
                        signal: request.signal, headers: { Accept: 'application/json' }
                    });
                    if (!response.ok || response.redirected) throw new Error(response.status);
                    const result = await response.json();
                    if (request.signal.aborted) return;
                    setData(result);
                    if (liveUpdate.current) {
                        setAnnouncement(label('Dashboard.ScoresUpdated'));
                        liveUpdate.current = false;
                    }
                } catch {
                    if (request.signal.aborted) return;
                    if (attempt < 2) {
                        retryTimer = window.setTimeout(() => void load(attempt + 1), 1000 * (attempt + 1));
                    } else {
                        setFailed(true);
                    }
                }
            }
            void load();
            return () => {
                window.clearTimeout(retryTimer);
                request.abort();
            };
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
            trendContent = <Trends points={data.trends.points} display={data.display} />;
        }

        return (
            <>
                <p className="sr-only" role="status" aria-live="polite" aria-atomic="true">{announcement}</p>
                <section className="welcome">
                    <div>
                        <h2>{label('Dashboard.Welcome')}</h2>
                        <p>{label('Dashboard.WelcomeSummary')}</p>
                    </div>
                    <a className="button" href="/nuits/nouvelle">+ {label('Dashboard.LogNight')}</a>
                </section>
                {data && <Metrics metrics={data.metrics} display={data.display} />}
                <div className="dashboard-bottom">
                    <section className="card" aria-labelledby="react-trends-title">
                        <div className="section-head">
                            <h2 id="react-trends-title">{label('Dashboard.Trends')}</h2>
                            <div className="periods" role="group" aria-label={label('Phase4.Period')}>
                                {[7, 30, 90].map(period => (
                                    <button key={period} type="button"
                                        className={days === period ? 'selected' : undefined}
                                        aria-pressed={days === period} onClick={() => selectPeriod(period)}>
                                        {label('Dashboard.Period' + period)}
                                    </button>
                                ))}
                            </div>
                        </div>
                        {trendContent}
                    </section>
                    {data && (
                        <div className="stack dashboard-side">
                            <section className="card cyan" aria-labelledby="sleep-insight-title">
                                <h2 id="sleep-insight-title">{label('Dashboard.SleepInsight')}</h2>
                                <p>{data.sleepInsight}</p>
                                <small>{label('Dashboard.InsightSource')}</small>
                                <small>{label('Common.NoMedicalAdvice')}</small>
                            </section>
                            <section className="card brown" aria-labelledby="recent-nights-title">
                                <h2 id="recent-nights-title">{label('Dashboard.LatestNights')}</h2>
                                {data.recentNights.length === 0 ? (
                                    <>
                                        <p>{label('Dashboard.InsightNoNights')}</p>
                                        <a className="button" href="/nuits/nouvelle">{label('Dashboard.LogFirstNight')}</a>
                                    </>
                                ) : (
                                    <>
                                        <ul className="recent-night-list">
                                            {data.recentNights.map(night => (
                                                <li key={night.date}>
                                                    <time dateTime={night.date.slice(0, 10)}>{date(night.date)}</time>
                                                    <strong>{score(night.score)}</strong>
                                                </li>
                                            ))}
                                        </ul>
                                        <a className="recent-nights-link" href="/nuits">{label('Dashboard.AllNights')}</a>
                                    </>
                                )}
                            </section>

                        </div>
                    )}
                </div>
            </>
        );
    }

    ReactDOM.createRoot(root).render(<Dashboard />);
})();
