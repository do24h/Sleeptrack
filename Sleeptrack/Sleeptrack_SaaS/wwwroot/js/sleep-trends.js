const trendsCanvas = document.getElementById('sleep-trends');
if (trendsCanvas && window.Chart) {
    const formatHours = hours => {
        const minutes = Math.round(hours * 60);
        if (minutes < 60) return minutes + ' min';
        const wholeHours = Math.floor(minutes / 60);
        const remainder = minutes % 60;
        return wholeHours + ' h' + (remainder ? ' ' + String(remainder).padStart(2, '0') : '');
    };

    new window.Chart(trendsCanvas, {
        type: 'line',
        data: JSON.parse(trendsCanvas.dataset.series),
        options: {
            locale: document.documentElement.lang,
            spanGaps: false,
            interaction: { mode: 'index', intersect: false },
            plugins: {
                tooltip: {
                    callbacks: {
                        label: context => context.dataset.label + ' · ' + (context.dataset.yAxisID === 'hours'
                            ? formatHours(context.parsed.y)
                            : context.formattedValue)
                    }
                }
            },
            scales: {
                score: { axis: 'y', position: 'left', min: 0, max: 100 },
                hours: {
                    axis: 'y', position: 'right', beginAtZero: true,
                    grid: { drawOnChartArea: false },
                    ticks: { callback: formatHours }
                },
                x: { ticks: { maxTicksLimit: 10 } }
            }
        }
    });
}
