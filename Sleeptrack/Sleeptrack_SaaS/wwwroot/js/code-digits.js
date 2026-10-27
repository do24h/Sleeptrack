// Code à 6 chiffres : passe d'une case à l'autre, accepte le copier-coller
// et remplit le champ caché #Code envoyé au serveur.
(function () {
    "use strict";
    var boxes = document.querySelectorAll("[data-code-digit]");
    var hidden = document.getElementById("Code");
    if (!boxes.length || !hidden) { return; }

    function sync() {
        hidden.value = Array.prototype.map.call(boxes, function (b) { return b.value; }).join("");
    }

    boxes.forEach(function (box, i) {
        box.addEventListener("input", function () {
            box.value = box.value.replace(/\D/g, "").slice(0, 1);
            if (box.value && boxes[i + 1]) { boxes[i + 1].focus(); }
            sync();
        });
        box.addEventListener("keydown", function (e) {
            if (e.key === "Backspace" && !box.value && boxes[i - 1]) { boxes[i - 1].focus(); }
        });
        box.addEventListener("paste", function (e) {
            var text = (e.clipboardData.getData("text") || "").replace(/\D/g, "").slice(0, boxes.length);
            if (!text) { return; }
            e.preventDefault();
            boxes.forEach(function (b, k) { b.value = text.charAt(k); });
            sync();
        });
    });
})();
