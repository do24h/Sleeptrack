// Please see documentation at https://learn.microsoft.com/aspnet/core/client-side/bundling-and-minification
// for details on configuring this project to bundle and minify static web assets.

// Write your JavaScript code.
document.querySelectorAll('[data-cover-image]').forEach(image => {
    image.addEventListener('error', () => {
        image.hidden = true;
        const fallback = image.parentElement?.querySelector('[data-cover-fallback]');
        if (fallback) fallback.hidden = false;
    }, { once: true });
});
