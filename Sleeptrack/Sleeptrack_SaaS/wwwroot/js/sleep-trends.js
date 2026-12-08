function renderSleepTrends() {
    const trendsCanvas = document.getElementById('sleep-trends');
    if (trendsCanvas && window.Chart && !window.Chart.getChart(trendsCanvas)) {
        const theme = document.body.dataset.theme;
        const darkMode = theme === 'dark'
            || (theme === 'auto' && window.matchMedia('(prefers-color-scheme: dark)').matches);
        const tickColor = darkMode ? '#c1cbc5' : '#657773';
        const gridColor = darkMode ? '#2c3933' : '#dce4e1';
        const chartData = JSON.parse(trendsCanvas.dataset.series);
        const seriesColors = ['#59d21b', '#21b6c4', '#d84c9b', '#f3a34b'];
        const chartContext = trendsCanvas.getContext('2d');
        chartData.datasets.forEach((dataset, index) => {
            const color = seriesColors[index % seriesColors.length];
            const fill = chartContext.createLinearGradient(0, 0, 0, 360);
            fill.addColorStop(0, color + (darkMode ? '3d' : '2e'));
            fill.addColorStop(1, color + '00');
            dataset.borderColor = color;
            dataset.backgroundColor = fill;
            dataset.borderWidth = 3;
            dataset.pointBackgroundColor = color;
            dataset.pointBorderColor = darkMode ? '#171f1b' : '#ffffff';
            dataset.pointBorderWidth = 2;
            dataset.pointRadius = 3;
            dataset.pointHoverRadius = 5;
            dataset.pointHitRadius = 12;
            dataset.tension = 0;
            dataset.fill = true;
        });
        const formatHours = hours => {
            const minutes = Math.round(hours * 60);
            if (minutes < 60) return minutes + ' min';
            const wholeHours = Math.floor(minutes / 60);
            const remainder = minutes % 60;
            return wholeHours + ' h' + (remainder ? ' ' + String(remainder).padStart(2, '0') : '');
        };

        const lineReveal = createLineReveal();
        const chart = new window.Chart(trendsCanvas, {
            type: 'line',
            data: chartData,
            plugins: [lineReveal.plugin],
            options: {
                responsive: true,
                maintainAspectRatio: false,
                locale: document.documentElement.lang,
                spanGaps: false,
                interaction: { mode: 'index', intersect: false },
                plugins: {
                    legend: { display: false },
                    tooltip: {
                        backgroundColor: darkMode ? '#171f1b' : '#ffffff',
                        titleColor: darkMode ? '#f5f7f5' : '#182422',
                        bodyColor: darkMode ? '#f5f7f5' : '#182422',
                        borderColor: darkMode ? '#2c3933' : '#dce4e1',
                        borderWidth: 1,
                        padding: 12,
                        usePointStyle: true,
                        callbacks: {
                            label: context => context.dataset.label + ' · ' + (context.dataset.yAxisID === 'hours'
                                ? formatHours(context.parsed.y)
                                : context.formattedValue)
                        }
                    }
                },
                scales: {
                    score: {
                        axis: 'y', position: 'left', display: 'auto', min: 0, max: 100,
                        title: { display: true, text: trendsCanvas.dataset.scoreAxis, color: tickColor },
                        ticks: { color: tickColor, maxTicksLimit: 6, padding: 8 },
                        grid: { color: gridColor, borderDash: [3, 5], drawTicks: false },
                        border: { display: false }
                    },
                    hours: {
                        axis: 'y', position: 'left', display: 'auto', beginAtZero: true,
                        title: { display: true, text: trendsCanvas.dataset.hoursAxis, color: tickColor },
                        grid: { color: gridColor, borderDash: [3, 5], drawTicks: false },
                        ticks: { color: tickColor, callback: formatHours, maxTicksLimit: 6, padding: 8 },
                        border: { display: false }
                    },
                    x: { title: { display: true, text: trendsCanvas.dataset.dateAxis, color: tickColor }, ticks: { color: tickColor, maxTicksLimit: 8, maxRotation: 0, padding: 8 }, grid: { display: false }, border: { display: false } }
                },
                animation: false
            }
        });
        lineReveal.playWhenVisible(chart);
    }
}

renderSleepTrends();
document.addEventListener('dashboard:updated', renderSleepTrends);
