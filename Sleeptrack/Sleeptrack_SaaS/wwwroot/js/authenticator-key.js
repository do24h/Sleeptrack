(function () {
    "use strict";

    var button = document.getElementById("copy-authenticator-key");
    var key = document.getElementById("authenticator-key");
    var status = document.getElementById("authenticator-key-status");
    if (!button || !key || !status) return;

    button.addEventListener("click", async function () {
        try {
            await navigator.clipboard.writeText(key.dataset.secret || "");
            status.textContent = button.dataset.copied || "Copied.";
        } catch (_) {
            status.textContent = button.dataset.copyFailed || "Copy unavailable.";
        }
    });
})();
