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
    button.addEventListener('click', async () => {
        const currentTheme = document.body.dataset.theme ?? 'light';
        const systemIsDark = window.matchMedia('(prefers-color-scheme: dark)').matches;
        const currentIsDark = currentTheme === 'dark' || (currentTheme === 'auto' && systemIsDark);
        const nextTheme = currentIsDark ? 'light' : 'dark';
        document.body.dataset.theme = nextTheme;

        const token = document.querySelector('#theme-preference-antiforgery input[name="__RequestVerificationToken"]')?.value;
        const url = button.dataset.themeSaveUrl;
        if (!url || !token) return;

        button.disabled = true;
        try {
            const response = await fetch(url, {
                method: 'POST',
                credentials: 'same-origin',
                keepalive: true,
                headers: {
                    'Content-Type': 'application/x-www-form-urlencoded; charset=UTF-8',
                    'RequestVerificationToken': token
                },
                body: new URLSearchParams({ theme: nextTheme })
            });
            if (!response.ok) throw new Error(`Theme preference request failed: ${response.status}`);
        } catch (error) {
            document.body.dataset.theme = currentTheme;
            console.error('Could not save the theme preference.', error);
        } finally {
            button.disabled = false;
        }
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

const bannerMenu = document.querySelector('.banner-menu-toggle');
if (bannerMenu) {
    const banner = bannerMenu.closest('.banner');
    const closeMenu = () => bannerMenu.setAttribute('aria-expanded', 'false');
    banner.classList.add('banner--compact');
    bannerMenu.addEventListener('click', () => {
        bannerMenu.setAttribute('aria-expanded', String(bannerMenu.getAttribute('aria-expanded') !== 'true'));
    });
    banner.addEventListener('keydown', event => {
        if (event.key === 'Escape' && bannerMenu.getAttribute('aria-expanded') === 'true') {
            closeMenu();
            bannerMenu.focus();
        }
    });
    document.addEventListener('click', event => {
        if (!banner.contains(event.target)) closeMenu();
    });
}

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
