const preferencesForm = document.querySelector('#preferences-form');

if (preferencesForm) {
    const selectedValue = name => preferencesForm.querySelector(`input[name="${name}"]:checked`)?.value;
    const clock = document.querySelector('.clock[data-clock-format]');

    function previewPreferences() {
        const theme = selectedValue('Theme');
        const banner = selectedValue('Banner');
        if (theme) document.body.dataset.theme = theme;
        if (banner) document.body.dataset.banner = banner;

        const showClock = preferencesForm.querySelector('input[name="ShowClock"][type="checkbox"]');
        if (clock && showClock) clock.hidden = !showClock.checked;

        if (clock) {
            clock.dataset.clockFormat = selectedValue('ClockFormat') ?? clock.dataset.clockFormat;
            clock.dataset.timezone = preferencesForm.querySelector('[name="Timezone"]')?.value ?? clock.dataset.timezone;
            clock.dispatchEvent(new Event('settingschange'));
        }
    }

    preferencesForm.addEventListener('change', previewPreferences);
    previewPreferences();
}
