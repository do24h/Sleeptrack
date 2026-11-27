const registrations = document.getElementById('admin-registrations');
if (registrations && window.Chart) {
    new window.Chart(registrations, {
        type: 'line',
        data: {
            labels: JSON.parse(registrations.dataset.labels),
            datasets: [{
                data: JSON.parse(registrations.dataset.counts),
                borderColor: '#429c25', backgroundColor: '#429c2526', fill: true
            }]
        },
        options: {
            maintainAspectRatio: false,
            locale: document.documentElement.lang,
            plugins: { legend: { display: false } },
            scales: {
                x: { ticks: { maxTicksLimit: 7 } },
                y: { beginAtZero: true, ticks: { precision: 0 } }
            }
        }
    });
}
