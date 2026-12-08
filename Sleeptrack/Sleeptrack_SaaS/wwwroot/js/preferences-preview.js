const preferencesForm = document.querySelector('#preferences-form');

if (preferencesForm) {
    const selectedValue = name => preferencesForm.querySelector(`input[name="${name}"]:checked`)?.value;
    const clock = document.querySelector('.clock[data-clock-format]');
    const timezoneSelect = preferencesForm.querySelector('[name="Timezone"]');
    const deviceTimezone = () => Intl.DateTimeFormat().resolvedOptions().timeZone;

    function ensureTimezoneOption(timezone) {
        if (!timezoneSelect || !timezone) return;
        let option = [...timezoneSelect.options].find(item => item.value === timezone);
        if (!option) {
            option = new Option(`(device) ${timezone} · ${timezone}`, timezone);
            option.dataset.search = timezone;
            timezoneSelect.add(option);
        }
        timezoneSelect.value = timezone;
    }

    function previewPreferences() {
        const theme = selectedValue('Theme');
        const banner = selectedValue('Banner');
        if (theme) document.body.dataset.theme = theme;
        if (banner) document.body.dataset.banner = banner;

        const showClock = preferencesForm.querySelector('input[name="ShowClock"][type="checkbox"]');
        if (clock && showClock) clock.hidden = !showClock.checked;

        if (clock) {
            const clockColor = preferencesForm.elements.ClockColor.value;
            clock.dataset.clockColor = clockColor === 'match' ? document.body.dataset.banner : clockColor;
            clock.dataset.clockFormat = selectedValue('ClockFormat') ?? clock.dataset.clockFormat;
            const useDeviceTimezone = preferencesForm.querySelector('[name="UseDeviceTimezone"]')?.checked;
            if (useDeviceTimezone) {
                ensureTimezoneOption(deviceTimezone());
            }
            if (timezoneSelect) timezoneSelect.disabled = Boolean(useDeviceTimezone);
            clock.dataset.timezone = timezoneSelect?.value ?? clock.dataset.timezone;
            clock.dispatchEvent(new Event('settingschange'));
        }
    }

    preferencesForm.addEventListener('change', previewPreferences);
    preferencesForm.addEventListener('submit', () => {
        const useDeviceTimezone = preferencesForm.querySelector('[name="UseDeviceTimezone"]')?.checked;
        if (useDeviceTimezone) ensureTimezoneOption(deviceTimezone());
        if (timezoneSelect) timezoneSelect.disabled = false;
    });
    previewPreferences();
}
