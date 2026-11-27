const demoTrends = document.querySelector('[data-demo-trends]');
if (demoTrends) {
    const canvas = demoTrends.querySelector('canvas');
    const buttons = [...demoTrends.querySelectorAll('[data-demo-days]')];
    const locale = document.documentElement.lang;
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
                borderColor: '#5d9833',
                pointBackgroundColor: '#5d9833',
                pointRadius: 4,
                pointHoverRadius: 6,
                borderWidth: 3,
                backgroundColor: '#5d983326',
                fill: true,
                tension: 0
            }]
        },
        options: {
            locale,
            layout: { padding: { top: 22, right: 10, bottom: 6, left: 10 } },
            interaction: { mode: 'nearest', intersect: false },
            plugins: {
                legend: { display: false },
                tooltip: {
                    backgroundColor: '#f0f1ef',
                    borderColor: '#d2d7d3',
                    borderWidth: 1,
                    bodyColor: '#182422',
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

    function selectPeriod(button) {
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
            chart.update();
        }
    }

    for (const button of buttons) button.addEventListener('click', () => selectPeriod(button));
    selectPeriod(buttons[0]);
}
