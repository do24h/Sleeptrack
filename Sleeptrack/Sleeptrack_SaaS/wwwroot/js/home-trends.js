const demoTrends = document.querySelector('[data-demo-trends]');
if (demoTrends) {
    const canvas = demoTrends.querySelector('canvas');
    const buttons = [...demoTrends.querySelectorAll('[data-demo-days]')];
    const lineReveal = createLineReveal();
    const locale = document.documentElement.lang;
    const darkMode = document.body.dataset.theme === 'dark'
        || (document.body.dataset.theme === 'auto' && window.matchMedia('(prefers-color-scheme: dark)').matches);
    const lineColor = darkMode ? '#59d21b' : '#5d9833';
    const dateFormat = new Intl.DateTimeFormat(locale, { day: 'numeric', month: 'short' });
    const today = new Date();
    const series = Array.from({ length: 90 }, (_, index) => {
        const date = new Date(today);
        date.setDate(date.getDate() + index - 89);
        return {
            label: dateFormat.format(date),
            score: Math.round(62 + index / 4 + 6 * Math.sin(index / 3) + 3 * Math.cos(index))
        };
    });
    const chart = window.Chart ? new window.Chart(canvas, {
        type: 'line',
        data: {
            labels: [],
            datasets: [{
                data: [],
                label: canvas.dataset.demoScoreLabel,
                borderColor: lineColor,
                pointBackgroundColor: lineColor,
                pointRadius: 4,
                pointHoverRadius: 6,
                borderWidth: 3,
                backgroundColor: darkMode ? '#59d21b26' : '#5d983326',
                fill: true,
                tension: 0
            }]
        },
        plugins: [lineReveal.plugin],
        options: {
            locale,
            animation: false,
            layout: { padding: { top: 22, right: 10, bottom: 6, left: 10 } },
            interaction: { mode: 'nearest', intersect: false },
            plugins: {
                legend: { display: false },
                tooltip: {
                    backgroundColor: darkMode ? '#17201b' : '#f0f1ef',
                    borderColor: darkMode ? '#2c3933' : '#d2d7d3',
                    borderWidth: 1,
                    bodyColor: darkMode ? '#f5f7f5' : '#182422',
                    displayColors: false,
                    padding: 10,
                    callbacks: {
                        title: () => '',
                        label: context => context.label + ' · ' + context.formattedValue
                    }
                }
            },
            scales: {
                y: { display: false, suggestedMin: 55, suggestedMax: 95 },
                x: { display: false }
            }
        }
    }) : null;

    function selectPeriod(button, animate = true) {
        const days = Number(button.dataset.demoDays);
        for (const choice of buttons) {
            const selected = choice === button;
            choice.classList.toggle('selected', selected);
            choice.setAttribute('aria-pressed', String(selected));
        }
        if (chart) {
            const points = series.slice(-days);
            chart.data.labels = points.map(point => point.label);
            chart.data.datasets[0].data = points.map(point => point.score);
            chart.update('none');
            if (animate) lineReveal.play(chart);
        }
    }

    for (const button of buttons) button.addEventListener('click', () => selectPeriod(button));
    selectPeriod(buttons[0], false);
    if (chart) lineReveal.playWhenVisible(chart);
}
