(() => {
    document.querySelectorAll('[data-image-preview]').forEach(preview => {
        const urlInput = document.getElementById(preview.dataset.urlInput);
        const fileInput = document.getElementById(preview.dataset.fileInput);
        const image = preview.querySelector('[data-image-preview-img]');
        const placeholder = preview.querySelector('[data-image-preview-placeholder]');
        const error = preview.querySelector('[data-image-preview-error]');
        let objectUrl;

        if (!image || !placeholder || !error) return;

        const show = source => {
            image.hidden = true;
            placeholder.hidden = !source;
            error.hidden = true;
            if (!source) return;

            image.src = source;
            image.hidden = false;
        };

        image.addEventListener('error', () => {
            image.hidden = true;
            placeholder.hidden = true;
            error.hidden = false;
        });

        if (fileInput) {
            fileInput.addEventListener('change', () => {
                if (objectUrl) URL.revokeObjectURL(objectUrl);
                objectUrl = fileInput.files?.[0] ? URL.createObjectURL(fileInput.files[0]) : undefined;
                show(objectUrl || urlInput?.value.trim());
            });
        }

        if (urlInput) {
            urlInput.addEventListener('input', () => {
                if (!fileInput?.files?.length) show(urlInput.value.trim());
            });
            show(urlInput.value.trim() || preview.dataset.initialUrl);
        } else {
            show(preview.dataset.initialUrl);
        }

        window.addEventListener('pagehide', () => {
            if (objectUrl) URL.revokeObjectURL(objectUrl);
        }, { once: true });
    });
})();
