// Généré depuis ClientReact. Exécuter npm run build après une modification.
(() => {
  const root = document.getElementById("react-dashboard");
  const labels = JSON.parse(root.dataset.labels);
  const label = (key) => labels[key];
  if (!window.React || !window.ReactDOM) {
    root.querySelector('[role="status"]').textContent = label("Dashboard.React.Failed");
    return;
  }
  const { useEffect, useState } = React;
  const locale = document.documentElement.lang;
  const dateFormat = new Intl.DateTimeFormat(locale, { dateStyle: "medium", timeZone: "UTC" });
  const date = (value) => dateFormat.format(/* @__PURE__ */ new Date(value.slice(0, 10) + "T00:00:00Z"));
  const number = new Intl.NumberFormat(locale, { maximumFractionDigits: 1 });
  const wholeNumber = new Intl.NumberFormat(locale, { maximumFractionDigits: 0 });
  const twoDigits = new Intl.NumberFormat(locale, { minimumIntegerDigits: 2 });
  const isolate = (text) => document.documentElement.dir === "rtl" ? "⁦" + text + "⁩" : text;
  const score = (value) => value == null ? "—" : isolate(number.format(value) + "/100");
  function duration(value) {
    if (value == null) return "—";
    const rounded = Math.round(value);
    if (rounded < 60) return isolate(label("Nights.Minutes").replace("{0}", wholeNumber.format(rounded)));
    return isolate(label("Nights.DurationDisplay").replace("{0}", wholeNumber.format(Math.floor(rounded / 60))).replace(/\{1(?::[^}]+)?\}/, twoDigits.format(rounded % 60)));
  }
  const series = [
    ["Dashboard.SleepScore", "score", "score", score],
    ["Phase4.DurationHours", "minutesAsleep", "hours", duration],
    ["Phase4.BedDeviation", "bedtimeDeviation", "hours", duration],
    ["Phase4.WakeDeviation", "wakeDeviation", "hours", duration]
  ];
  function Metrics({ metrics, display }) {
    const { sleepScore, habitScore, minutesAsleep, targetSleepHours, averageRegularityMinutes } = metrics;
    const durationProgress = targetSleepHours > 0 ? Math.min(100, Math.round((minutesAsleep ?? 0) / (targetSleepHours * 60) * 100)) : 0;
    const regularityProgress = Math.max(0, Math.min(
      100,
      Math.round(100 - (averageRegularityMinutes ?? 0) / 90 * 100)
    ));
    return /* @__PURE__ */ React.createElement("div", { className: "metrics", "aria-label": label("Dashboard.LatestSummary") }, /* @__PURE__ */ React.createElement("section", { className: "card blue", "aria-labelledby": "sleep-score-title" }, /* @__PURE__ */ React.createElement("p", { id: "sleep-score-title" }, label("Dashboard.SleepScore")), sleepScore == null ? /* @__PURE__ */ React.createElement(React.Fragment, null, /* @__PURE__ */ React.createElement("p", null, label("Dashboard.NoScore")), /* @__PURE__ */ React.createElement("a", { href: "/nuits/nouvelle" }, label("Dashboard.LogFirstNight"))) : /* @__PURE__ */ React.createElement(React.Fragment, null, /* @__PURE__ */ React.createElement("div", { className: "dashboard-score-dial", dir: "ltr" }, /* @__PURE__ */ React.createElement("svg", { viewBox: "0 0 160 160", "aria-hidden": "true" }, /* @__PURE__ */ React.createElement("circle", { className: "dashboard-score-dial__track", cx: "80", cy: "80", r: "64" }), /* @__PURE__ */ React.createElement(
      "circle",
      {
        className: "dashboard-score-dial__fill",
        cx: "80",
        cy: "80",
        r: "64",
        pathLength: "100",
        strokeDasharray: "100",
        strokeDashoffset: 100 - sleepScore,
        transform: "rotate(-90 80 80)"
      }
    )), /* @__PURE__ */ React.createElement("div", { className: "dashboard-score-dial__value" }, /* @__PURE__ */ React.createElement("strong", null, wholeNumber.format(sleepScore)), /* @__PURE__ */ React.createElement("small", null, "/100"))), /* @__PURE__ */ React.createElement("progress", { max: "100", value: sleepScore, "aria-label": label("Dashboard.SleepScore") }), /* @__PURE__ */ React.createElement("small", null, display.scoreDate))), /* @__PURE__ */ React.createElement("section", { className: "card", "aria-labelledby": "duration-title" }, /* @__PURE__ */ React.createElement("p", { id: "duration-title" }, label("Dashboard.Duration")), /* @__PURE__ */ React.createElement("strong", { className: "metric" }, display.duration ? isolate(display.duration) : "—"), /* @__PURE__ */ React.createElement("p", { className: "muted" }, label("Dashboard.Goal"), ": ", /* @__PURE__ */ React.createElement("bdi", null, display.goal)), /* @__PURE__ */ React.createElement("progress", { max: "100", value: durationProgress, "aria-label": label("Dashboard.DurationProgress") }), /* @__PURE__ */ React.createElement("small", null, label("Dashboard.LatestNight"))), /* @__PURE__ */ React.createElement("section", { className: "card purple", "aria-labelledby": "regularity-title" }, /* @__PURE__ */ React.createElement("p", { id: "regularity-title" }, label("Dashboard.Regularity")), /* @__PURE__ */ React.createElement("strong", { className: "metric" }, display.regularity ? isolate(display.regularity) : "—"), display.regularity ? /* @__PURE__ */ React.createElement(React.Fragment, null, /* @__PURE__ */ React.createElement("p", { className: "muted" }, label("Dashboard.Last14Days")), /* @__PURE__ */ React.createElement("progress", { max: "100", value: regularityProgress, "aria-label": label("Dashboard.RegularityProgress") }), /* @__PURE__ */ React.createElement("small", null, display.regularityBreakdown)) : /* @__PURE__ */ React.createElement("p", null, label("Dashboard.NoRegularity"))), /* @__PURE__ */ React.createElement("section", { className: "card pink", "aria-labelledby": "habit-score-title" }, /* @__PURE__ */ React.createElement("p", { id: "habit-score-title" }, label("Dashboard.HabitsScore")), habitScore == null ? /* @__PURE__ */ React.createElement(React.Fragment, null, /* @__PURE__ */ React.createElement("p", null, label("Dashboard.NoHabitScore")), /* @__PURE__ */ React.createElement("a", { href: "/jours" }, label("Dashboard.LogHabits"))) : /* @__PURE__ */ React.createElement(React.Fragment, null, /* @__PURE__ */ React.createElement("strong", { className: "metric" }, /* @__PURE__ */ React.createElement("bdi", { dir: "ltr" }, wholeNumber.format(habitScore), /* @__PURE__ */ React.createElement("small", null, "/100"))), /* @__PURE__ */ React.createElement("progress", { max: "100", value: habitScore, "aria-label": label("Dashboard.HabitsScore") }), /* @__PURE__ */ React.createElement("small", null, label("Dashboard.Informative")))));
  }
  function Trends({ points, display }) {
    const [activeMetric, setActiveMetric] = useState(0);
    useEffect(() => {
      renderSleepTrends();
      const chart2 = window.Chart?.getChart("sleep-trends");
      return () => chart2?.destroy();
    }, [points, activeMetric]);
    if (points.length === 0) return /* @__PURE__ */ React.createElement("p", null, label("Phase4.NoScores"));
    const chart = {
      labels: points.map((point) => date(point.date)),
      datasets: series.map(([key, property, yAxisID], index) => ({
        label: label(key),
        yAxisID,
        hidden: index !== activeMetric,
        data: points.map((point) => point[property] == null ? null : yAxisID === "hours" ? point[property] / 60 : point[property])
      }))
    };
    return /* @__PURE__ */ React.createElement(React.Fragment, null, /* @__PURE__ */ React.createElement("div", { className: "sleep-trends-tabs", role: "group", "aria-label": label("Dashboard.Trends") }, series.map(([key], index) => /* @__PURE__ */ React.createElement(
      "button",
      {
        key,
        type: "button",
        "aria-pressed": index === activeMetric,
        "aria-controls": "sleep-trends",
        onClick: () => setActiveMetric(index)
      },
      label(key)
    ))), /* @__PURE__ */ React.createElement("div", { className: "sleep-trends-chart" }, /* @__PURE__ */ React.createElement(
      "canvas",
      {
        id: "sleep-trends",
        role: "img",
        "aria-label": label("Dashboard.Trends"),
        "aria-describedby": "sleep-trends-description",
        "data-series": JSON.stringify(chart),
        "data-score-axis": label("Phase4.ScoreAxis"),
        "data-hours-axis": label("Phase4.HoursAxis"),
        "data-date-axis": label("Nights.Date")
      }
    )), /* @__PURE__ */ React.createElement("p", { id: "sleep-trends-description" }, display.coverage, " · ", display.average), display.comparison && /* @__PURE__ */ React.createElement("p", null, display.comparison), /* @__PURE__ */ React.createElement("details", null, /* @__PURE__ */ React.createElement("summary", null, label("Phase4.ShowData")), /* @__PURE__ */ React.createElement("div", { className: "table-scroll" }, /* @__PURE__ */ React.createElement("table", { className: "entries" }, /* @__PURE__ */ React.createElement("thead", null, /* @__PURE__ */ React.createElement("tr", null, /* @__PURE__ */ React.createElement("th", { scope: "col" }, label("Nights.Date")), series.map(([key]) => /* @__PURE__ */ React.createElement("th", { key, scope: "col" }, label(key))))), /* @__PURE__ */ React.createElement("tbody", null, points.map((point) => /* @__PURE__ */ React.createElement("tr", { key: point.date }, /* @__PURE__ */ React.createElement("th", { scope: "row" }, date(point.date)), series.map(([, property, , format]) => /* @__PURE__ */ React.createElement("td", { key: property }, format(point[property]))))))))));
  }
  function Dashboard() {
    const [days, setDays] = useState(() => {
      const requested = Number(new URLSearchParams(window.location.search).get("days"));
      return [7, 30, 90].includes(requested) ? requested : 7;
    });
    const [revision, refresh] = useState(0);
    const [data, setData] = useState(null);
    const [failed, setFailed] = useState(false);
    const [announcement, setAnnouncement] = useState("");
    const liveUpdate = React.useRef(false);
    function selectPeriod(period) {
      const url = new URL(window.location.href);
      url.searchParams.set("days", period);
      window.history.replaceState(null, "", url);
      setDays(period);
    }
    useEffect(() => {
      if (!window.signalR) return;
      const connection = new signalR.HubConnectionBuilder().withUrl("/tableau-de-bord/actualisations").withAutomaticReconnect().build();
      const reload = () => refresh((value) => value + 1);
      connection.on("ScoresUpdated", () => {
        liveUpdate.current = true;
        reload();
      });
      connection.onreconnected(reload);
      connection.start().catch(console.warn);
      return () => {
        void connection.stop();
      };
    }, []);
    useEffect(() => {
      const reloadWhenVisible = () => {
        if (document.visibilityState === "visible") refresh((value) => value + 1);
      };
      const interval = window.setInterval(reloadWhenVisible, 3e4);
      document.addEventListener("visibilitychange", reloadWhenVisible);
      return () => {
        window.clearInterval(interval);
        document.removeEventListener("visibilitychange", reloadWhenVisible);
      };
    }, []);
    useEffect(() => {
      const request = new AbortController();
      let retryTimer;
      setFailed(false);
      setAnnouncement("");
      async function load(attempt = 0) {
        try {
          const response = await fetch(root.dataset.api + "?days=" + days, {
            signal: request.signal,
            headers: { Accept: "application/json" }
          });
          if (!response.ok || response.redirected) throw new Error(response.status);
          const result = await response.json();
          if (request.signal.aborted) return;
          setData(result);
          if (liveUpdate.current) {
            setAnnouncement(label("Dashboard.ScoresUpdated"));
            liveUpdate.current = false;
          }
        } catch {
          if (request.signal.aborted) return;
          if (attempt < 2) {
            retryTimer = window.setTimeout(() => void load(attempt + 1), 1e3 * (attempt + 1));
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
    let trendContent = /* @__PURE__ */ React.createElement("p", { role: "status" }, label("Dashboard.React.Loading"));
    if (failed) {
      trendContent = /* @__PURE__ */ React.createElement("div", null, /* @__PURE__ */ React.createElement("p", { role: "alert" }, label("Dashboard.React.Failed")), /* @__PURE__ */ React.createElement("button", { className: "button", type: "button", onClick: () => refresh((value) => value + 1) }, label("Dashboard.React.Retry")));
    } else if (data?.trends.days === days) {
      trendContent = /* @__PURE__ */ React.createElement(Trends, { points: data.trends.points, display: data.display });
    }
    return /* @__PURE__ */ React.createElement(React.Fragment, null, /* @__PURE__ */ React.createElement("p", { className: "sr-only", role: "status", "aria-live": "polite", "aria-atomic": "true" }, announcement), /* @__PURE__ */ React.createElement("section", { className: "welcome" }, /* @__PURE__ */ React.createElement("div", null, /* @__PURE__ */ React.createElement("h2", null, label("Dashboard.Welcome")), /* @__PURE__ */ React.createElement("p", null, label("Dashboard.WelcomeSummary"))), /* @__PURE__ */ React.createElement("a", { className: "button", href: "/nuits/nouvelle" }, "+ ", label("Dashboard.LogNight"))), data && /* @__PURE__ */ React.createElement(Metrics, { metrics: data.metrics, display: data.display }), /* @__PURE__ */ React.createElement("div", { className: "dashboard-bottom" }, /* @__PURE__ */ React.createElement("section", { className: "card", "aria-labelledby": "react-trends-title" }, /* @__PURE__ */ React.createElement("div", { className: "section-head" }, /* @__PURE__ */ React.createElement("h2", { id: "react-trends-title" }, label("Dashboard.Trends")), /* @__PURE__ */ React.createElement("div", { className: "periods", role: "group", "aria-label": label("Phase4.Period") }, [7, 30, 90].map((period) => /* @__PURE__ */ React.createElement(
      "button",
      {
        key: period,
        type: "button",
        className: days === period ? "selected" : void 0,
        "aria-pressed": days === period,
        onClick: () => selectPeriod(period)
      },
      label("Dashboard.Period" + period)
    )))), trendContent), data && /* @__PURE__ */ React.createElement("div", { className: "stack dashboard-side" }, /* @__PURE__ */ React.createElement("section", { className: "card cyan", "aria-labelledby": "sleep-insight-title" }, /* @__PURE__ */ React.createElement("h2", { id: "sleep-insight-title" }, label("Dashboard.SleepInsight")), /* @__PURE__ */ React.createElement("p", null, data.sleepInsight), /* @__PURE__ */ React.createElement("small", null, label("Dashboard.InsightSource")), /* @__PURE__ */ React.createElement("small", null, label("Common.NoMedicalAdvice"))), /* @__PURE__ */ React.createElement("section", { className: "card brown", "aria-labelledby": "recent-nights-title" }, /* @__PURE__ */ React.createElement("h2", { id: "recent-nights-title" }, label("Dashboard.LatestNights")), data.recentNights.length === 0 ? /* @__PURE__ */ React.createElement(React.Fragment, null, /* @__PURE__ */ React.createElement("p", null, label("Dashboard.InsightNoNights")), /* @__PURE__ */ React.createElement("a", { className: "button", href: "/nuits/nouvelle" }, label("Dashboard.LogFirstNight"))) : /* @__PURE__ */ React.createElement(React.Fragment, null, /* @__PURE__ */ React.createElement("ul", { className: "recent-night-list" }, data.recentNights.map((night) => /* @__PURE__ */ React.createElement("li", { key: night.date }, /* @__PURE__ */ React.createElement("time", { dateTime: night.date.slice(0, 10) }, date(night.date)), /* @__PURE__ */ React.createElement("strong", null, score(night.score))))), /* @__PURE__ */ React.createElement("a", { className: "recent-nights-link", href: "/nuits" }, label("Dashboard.AllNights")))))));
  }
  ReactDOM.createRoot(root).render(/* @__PURE__ */ React.createElement(Dashboard, null));
})();
