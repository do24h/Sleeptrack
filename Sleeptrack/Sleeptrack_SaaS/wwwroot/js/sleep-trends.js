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
        const scoreFill = chartContext.createLinearGradient(0, 0, 0, 360);
        scoreFill.addColorStop(0, darkMode ? 'rgba(89, 210, 27, 0.24)' : 'rgba(89, 210, 27, 0.18)');
        scoreFill.addColorStop(1, 'rgba(89, 210, 27, 0)');
        chartData.datasets.forEach((dataset, index) => {
            const color = seriesColors[index % seriesColors.length];
            dataset.borderColor = color;
            dataset.backgroundColor = index === 0 ? scoreFill : color;
            dataset.borderWidth = index === 0 ? 3 : 2;
            dataset.pointBackgroundColor = color;
            dataset.pointBorderColor = darkMode ? '#171f1b' : '#ffffff';
            dataset.pointBorderWidth = 2;
            const visiblePointCount = dataset.data.filter(value => value !== null && value !== undefined).length;
            dataset.pointRadius = visiblePointCount === 1 ? 4 : 0;
            dataset.pointHoverRadius = 5;
            dataset.pointHitRadius = 12;
            dataset.tension = 0.35;
            dataset.fill = index === 0;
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
                    legend: {
                        position: 'top',
                        align: 'start',
                        labels: { color: tickColor, usePointStyle: true, pointStyle: 'line', boxWidth: 24, padding: 16 }
                    },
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
                        axis: 'y', position: 'left', min: 0, max: 100,
                        ticks: { color: tickColor, maxTicksLimit: 6, padding: 8 },
                        grid: { color: gridColor, borderDash: [3, 5], drawTicks: false },
                        border: { display: false }
                    },
                    hours: {
                        axis: 'y', position: 'right', beginAtZero: true,
                        grid: { drawOnChartArea: false, color: gridColor, drawTicks: false },
                        ticks: { color: tickColor, callback: formatHours, maxTicksLimit: 6, padding: 8 },
                        border: { display: false }
                    },
                    x: { ticks: { color: tickColor, maxTicksLimit: 8, maxRotation: 0, padding: 8 }, grid: { display: false }, border: { display: false } }
                },
                animation: false
            }
        });
        lineReveal.playWhenVisible(chart);
    }
}

renderSleepTrends();
document.addEventListener('dashboard:updated', renderSleepTrends);
