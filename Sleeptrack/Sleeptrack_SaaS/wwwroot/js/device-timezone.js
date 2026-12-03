(() => {
    const clock = document.querySelector('.clock[data-clock-format]');
    const form = document.querySelector('#device-timezone-sync');
    if (!clock || !form || clock.dataset.timezoneMode !== 'device') return;
    let lastSyncedTimezone = clock.dataset.timezone;

    async function syncDeviceTimezone() {
        const timezone = Intl.DateTimeFormat().resolvedOptions().timeZone;
        if (!timezone) return;

        clock.dataset.timezone = timezone;
        clock.dispatchEvent(new Event('settingschange'));
        if (timezone === lastSyncedTimezone) return;

        form.querySelector('[name="timezone"]').value = timezone;
        const token = form.querySelector('[name="__RequestVerificationToken"]')?.value;
        try {
            const response = await fetch(form.action, {
                method: 'POST',
                credentials: 'same-origin',
                headers: { 'Content-Type': 'application/x-www-form-urlencoded;charset=UTF-8' },
                body: new URLSearchParams({ timezone, __RequestVerificationToken: token ?? '' })
            });
            if (response.ok) lastSyncedTimezone = timezone;
        } catch {
            // The visible clock still follows the device; a later check can retry
            // syncing the timezone used by server-side sleep calculations.
        }
    }

    syncDeviceTimezone();
    document.addEventListener('visibilitychange', () => {
        if (document.visibilityState === 'visible') syncDeviceTimezone();
    });
    window.setInterval(syncDeviceTimezone, 5 * 60 * 1000);
})();
