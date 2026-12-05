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
  const hours = new Intl.NumberFormat(locale, { style: "unit", unit: "hour", maximumFractionDigits: 2 });
  const minutes = new Intl.NumberFormat(locale, { style: "unit", unit: "minute", maximumFractionDigits: 0 });
  const isolate = (text) => document.documentElement.dir === "rtl" ? "⁦" + text + "⁩" : text;
  const duration = (value) => value == null ? "—" : isolate(value < 60 ? minutes.format(value) : hours.format(value / 60));
  const score = (value) => value == null ? "—" : isolate(number.format(value) + "/100");
  const series = [
    ["Dashboard.SleepScore", "score", "score", score],
    ["Phase4.DurationHours", "minutesAsleep", "hours", duration],
    ["Phase4.BedDeviation", "bedtimeDeviation", "hours", duration],
    ["Phase4.WakeDeviation", "wakeDeviation", "hours", duration]
  ];
  function Metrics({ metrics }) {
    const cards = [
      ["Dashboard.SleepScore", score(metrics.sleepScore), "blue"],
      ["Dashboard.Duration", duration(metrics.minutesAsleep), ""],
      ["Dashboard.Regularity", metrics.averageRegularityMinutes == null ? "—" : isolate("± " + minutes.format(metrics.averageRegularityMinutes)), "purple"],
      ["Dashboard.HabitsScore", score(metrics.habitScore), "pink"]
    ];
    return /* @__PURE__ */ React.createElement("div", { className: "metrics" }, cards.map(([key, value, color]) => /* @__PURE__ */ React.createElement("section", { className: "card " + color, key }, /* @__PURE__ */ React.createElement("h2", null, label(key)), /* @__PURE__ */ React.createElement("strong", { className: "metric" }, value))));
  }
  function Trends({ points }) {
    useEffect(() => {
      renderSleepTrends();
      const chart2 = window.Chart?.getChart("sleep-trends");
      return () => chart2?.destroy();
    }, [points]);
    if (points.length === 0) return /* @__PURE__ */ React.createElement("p", null, label("Phase4.NoScores"));
    const chart = {
      labels: points.map((point) => date(point.date)),
      datasets: series.map(([key, property, yAxisID]) => ({
        label: label(key),
        yAxisID,
        data: points.map((point) => point[property] == null ? null : yAxisID === "hours" ? point[property] / 60 : point[property])
      }))
    };
    return /* @__PURE__ */ React.createElement(React.Fragment, null, /* @__PURE__ */ React.createElement("div", { className: "sleep-trends-chart" }, /* @__PURE__ */ React.createElement(
      "canvas",
      {
        id: "sleep-trends",
        role: "img",
        "aria-label": label("Dashboard.Trends"),
        "data-series": JSON.stringify(chart)
      }
    )), /* @__PURE__ */ React.createElement("details", null, /* @__PURE__ */ React.createElement("summary", null, label("Phase4.ShowData")), /* @__PURE__ */ React.createElement("div", { className: "table-scroll" }, /* @__PURE__ */ React.createElement("table", { className: "entries" }, /* @__PURE__ */ React.createElement("thead", null, /* @__PURE__ */ React.createElement("tr", null, /* @__PURE__ */ React.createElement("th", { scope: "col" }, label("Nights.Date")), series.map(([key]) => /* @__PURE__ */ React.createElement("th", { key, scope: "col" }, label(key))))), /* @__PURE__ */ React.createElement("tbody", null, points.map((point) => /* @__PURE__ */ React.createElement("tr", { key: point.date }, /* @__PURE__ */ React.createElement("th", { scope: "row" }, date(point.date)), series.map(([, property, , format]) => /* @__PURE__ */ React.createElement("td", { key: property }, format(point[property]))))))))));
  }
  function Dashboard() {
    const [days, setDays] = useState(7);
    const [revision, refresh] = useState(0);
    const [data, setData] = useState(null);
    const [failed, setFailed] = useState(false);
    const [announcement, setAnnouncement] = useState("");
    useEffect(() => {
      if (!window.signalR) return;
      const connection = new signalR.HubConnectionBuilder().withUrl("/hubs/dashboard").withAutomaticReconnect().build();
      const reload = () => refresh((value) => value + 1);
      connection.on("ScoresUpdated", reload);
      connection.onreconnected(reload);
      connection.start().catch(console.warn);
      return () => {
        void connection.stop();
      };
    }, []);
    useEffect(() => {
      const request = new AbortController();
      setFailed(false);
      setAnnouncement("");
      async function load() {
        try {
          const response = await fetch(root.dataset.api + "?days=" + days, {
            signal: request.signal,
            headers: { Accept: "application/json" }
          });
          if (!response.ok || response.redirected) throw new Error(response.status);
          const result = await response.json();
          if (request.signal.aborted) return;
          setData(result);
          setAnnouncement(label("Dashboard.ScoresUpdated"));
        } catch {
          if (!request.signal.aborted) setFailed(true);
        }
      }
      void load();
      return () => request.abort();
    }, [days, revision]);
    let trendContent = /* @__PURE__ */ React.createElement("p", { role: "status" }, label("Dashboard.React.Loading"));
    if (failed) {
      trendContent = /* @__PURE__ */ React.createElement("div", null, /* @__PURE__ */ React.createElement("p", { role: "alert" }, label("Dashboard.React.Failed")), /* @__PURE__ */ React.createElement("button", { className: "button", type: "button", onClick: () => refresh((value) => value + 1) }, label("Dashboard.React.Retry")));
    } else if (data?.trends.days === days) {
      trendContent = /* @__PURE__ */ React.createElement(Trends, { points: data.trends.points });
    }
    return /* @__PURE__ */ React.createElement(React.Fragment, null, /* @__PURE__ */ React.createElement("p", { className: "sr-only", role: "status" }, announcement), /* @__PURE__ */ React.createElement("p", null, /* @__PURE__ */ React.createElement("a", { className: "button", href: "/nuits/nouvelle/react" }, label("Dashboard.LogNight"))), data && /* @__PURE__ */ React.createElement(Metrics, { metrics: data.metrics }), /* @__PURE__ */ React.createElement("div", { className: "dashboard-bottom" }, /* @__PURE__ */ React.createElement("section", { className: "card", "aria-labelledby": "react-trends-title" }, /* @__PURE__ */ React.createElement("div", { className: "section-head" }, /* @__PURE__ */ React.createElement("h2", { id: "react-trends-title" }, label("Dashboard.Trends")), /* @__PURE__ */ React.createElement("div", { className: "periods", role: "group", "aria-label": label("Phase4.Period") }, [7, 30, 90].map((period) => /* @__PURE__ */ React.createElement(
      "button",
      {
        key: period,
        type: "button",
        className: days === period ? "selected" : void 0,
        "aria-pressed": days === period,
        onClick: () => setDays(period)
      },
      label("Dashboard.Period" + period)
    )))), trendContent), data && /* @__PURE__ */ React.createElement("div", { className: "stack dashboard-side" }, /* @__PURE__ */ React.createElement("section", { className: "card cyan" }, /* @__PURE__ */ React.createElement("h2", null, label("Dashboard.SleepInsight")), /* @__PURE__ */ React.createElement("p", null, data.sleepInsight)), /* @__PURE__ */ React.createElement("section", { className: "card brown" }, /* @__PURE__ */ React.createElement("h2", null, label("Dashboard.LatestNights")), /* @__PURE__ */ React.createElement("ul", { className: "recent-night-list" }, data.recentNights.map((night) => /* @__PURE__ */ React.createElement("li", { key: night.date }, date(night.date), /* @__PURE__ */ React.createElement("strong", null, score(night.score)))))))));
  }
  ReactDOM.createRoot(root).render(/* @__PURE__ */ React.createElement(Dashboard, null));
})();
