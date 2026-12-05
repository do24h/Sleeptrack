document.querySelectorAll('input[type="range"]').forEach(input => input.addEventListener('input', () => {
    input.parentElement.querySelector('output').textContent = input.value + '/10';
}));
document.querySelector('[data-table-search]')?.addEventListener('input', event => {
    const query = event.target.value.toLocaleLowerCase('fr');
    document.querySelectorAll('.entries tbody tr').forEach(row => {
        row.hidden = !row.textContent.toLocaleLowerCase('fr').includes(query);
    });
});
document.querySelectorAll('.delete-row').forEach(button => button.addEventListener('click', () => {
    if (confirm('Retirer cette ligne de démonstration ?')) button.closest('tr').remove();
}));

document.querySelectorAll('[data-theme-toggle]').forEach(button => {
    button.addEventListener('click', () => {
        const currentTheme = document.body.dataset.theme ?? 'light';
        const systemIsDark = window.matchMedia('(prefers-color-scheme: dark)').matches;
        const currentIsDark = currentTheme === 'dark' || (currentTheme === 'auto' && systemIsDark);
        const nextTheme = currentIsDark ? 'light' : 'dark';
        document.body.dataset.theme = nextTheme;
        document.cookie = `Sleeptrack.Theme=${nextTheme}; path=/; max-age=31536000; SameSite=Lax`;
    });
});

document.querySelector('[data-entry-form]')?.addEventListener('submit', event => {
    event.preventDefault();
    event.currentTarget.querySelector('[role="status"]').textContent =
        'Formulaire validé. Ceci est une démonstration : aucune donnée nʼa été enregistrée.';
});
document.querySelector('[data-entry-form] .discard')?.addEventListener('click', () => {
    document.querySelector('[data-entry-form]').reset();
    document.querySelectorAll('[data-entry-form] input[type="range"]').forEach(input =>
        input.dispatchEvent(new Event('input')));
});
document.querySelector('[data-night-form]')?.addEventListener('reset', event => {
    const form = event.currentTarget;
    requestAnimationFrame(() => form.querySelectorAll('input[type="range"]').forEach(input =>
        input.dispatchEvent(new Event('input'))));
});

function updateClock() {
    const clock = document.querySelector('.clock[data-clock-format]');
    const h = document.querySelector('[data-hour]');
    const m = document.querySelector('[data-minute]');
    if (!clock || !h || !m) return;
    const options = { hour: '2-digit', minute: '2-digit', hour12: clock.dataset.clockFormat === '12' };
    if (clock.dataset.timezone) options.timeZone = clock.dataset.timezone;
    const parts = new Intl.DateTimeFormat(undefined, options).formatToParts(new Date());
    const hour = parts.find(part => part.type === 'hour')?.value ?? '--';
    const dayPeriod = parts.find(part => part.type === 'dayPeriod')?.value;
    h.textContent = dayPeriod ? `${hour} ${dayPeriod}` : hour;
    m.textContent = parts.find(part => part.type === 'minute')?.value ?? '--';
}
updateClock();
setInterval(updateClock, 30000);
document.querySelector('.clock[data-clock-format]')?.addEventListener('settingschange', updateClock);

document.querySelectorAll('[data-night-details], [data-habit-details]').forEach(link => {
    const row = link.closest('tr');
    row.classList.add('night-detail-row');
    row.addEventListener('click', event => {
        if (event.defaultPrevented || event.target.closest('a, button') || window.getSelection()?.toString()) return;
        window.location.assign(link.href);
    });
});
