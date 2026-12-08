(() => {
    const forms = document.querySelectorAll(
        ".articles-page__toolbar form[role='search'], .equipment-page__toolbar form[role='search']"
    );

    forms.forEach((form) => {
        const search = form.querySelector("input[type='search']");
        const filters = form.querySelectorAll("select");
        let timer;
        let composing = false;

        const scheduleSubmit = (delay = 300) => {
            window.clearTimeout(timer);
            timer = window.setTimeout(() => form.requestSubmit(), delay);
        };

        search?.addEventListener("input", () => {
            if (composing) return;

            const characterCount = Array.from(search.value.trim()).length;
            if (characterCount === 1) {
                window.clearTimeout(timer);
                return;
            }

            scheduleSubmit(350);
        });
        search?.addEventListener("compositionstart", () => {
            composing = true;
            window.clearTimeout(timer);
        });
        search?.addEventListener("compositionend", () => {
            composing = false;
            const characterCount = Array.from(search.value.trim()).length;
            if (characterCount !== 1) scheduleSubmit(350);
        });

        filters.forEach((filter) => {
            filter.addEventListener("change", () => scheduleSubmit());
        });

        form.addEventListener("submit", () => window.clearTimeout(timer));
    });
})();
