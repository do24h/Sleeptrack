(function () {
    "use strict";

    var script = document.currentScript;

    function demarrer() {
        var bloc = document.querySelector("[data-assistant]");
        if (!bloc) {
            return;
        }

        var form = bloc.querySelector("[data-form]");
        var fil = bloc.querySelector("[data-fil]");
        var champ = bloc.querySelector("#question");
        var vider = bloc.querySelector("[data-vider]");
        var jeton = bloc.querySelector("input[name='__RequestVerificationToken']");
        var url = script.getAttribute("data-url");
        var libelles = {
            vous: script.getAttribute("data-vous"),
            bot: script.getAttribute("data-bot"),
            reflechit: script.getAttribute("data-reflechit"),
            erreur: script.getAttribute("data-erreur")
        };
        var historique = [];
        var occupe = false;

        function ajouter(role, texte, provisoire) {
            var ligne = document.createElement("div");
            ligne.className = "assistant__tour assistant__tour--" + role;

            var qui = document.createElement("span");
            qui.className = "assistant__qui";
            qui.textContent = role === "user" ? libelles.vous : libelles.bot;

            var corps = document.createElement("p");
            corps.className = "assistant__texte";
            corps.textContent = texte;

            ligne.appendChild(qui);
            ligne.appendChild(corps);

            if (provisoire) {
                ligne.setAttribute("data-provisoire", "");
                ligne.classList.add("is-attente");
            }

            fil.appendChild(ligne);
            fil.scrollTop = fil.scrollHeight;
            return ligne;
        }

        form.addEventListener("submit", function (evenement) {
            evenement.preventDefault();

            if (occupe) {
                return;
            }

            var question = champ.value.trim();
            if (!question) {
                return;
            }

            occupe = true;
            champ.value = "";
            ajouter("user", question, false);
            historique.push({ role: "user", content: question });

            var attente = ajouter("assistant", libelles.reflechit, true);

            var donnees = new FormData();
            donnees.append("question", question);
            donnees.append("history", JSON.stringify(historique.slice(-8)));

            if (jeton) {
                donnees.append("__RequestVerificationToken", jeton.value);
            }

            fetch(url, {
                method: "POST",
                body: donnees,
                headers: { "X-Requested-With": "XMLHttpRequest" },
                credentials: "same-origin"
            }).then(function (reponse) {
                if (!reponse.ok) {
                    throw new Error(String(reponse.status));
                }

                return reponse.json();
            }).then(function (resultat) {
                attente.remove();
                var texte = resultat && resultat.message ? resultat.message : libelles.erreur;
                ajouter("assistant", texte, false);

                if (resultat && resultat.ok) {
                    historique.push({ role: "assistant", content: texte });
                } else {
                    historique.pop();
                }
            }).catch(function () {
                attente.remove();
                ajouter("assistant", libelles.erreur, false);
                historique.pop();
            }).then(function () {
                occupe = false;
                champ.focus();
            });
        });

        vider.addEventListener("click", function () {
            historique = [];
            fil.innerHTML = "";
            champ.focus();
        });
    }

    if (document.readyState === "loading") {
        document.addEventListener("DOMContentLoaded", demarrer);
    } else {
        demarrer();
    }
}());
