(function () {
    "use strict";

    var script = document.currentScript;

    function demarrer() {
        var bloc = document.querySelector("[data-messagerie]");
        if (!bloc) {
            return;
        }

        var form = bloc.querySelector("[data-form]");
        var fil = bloc.querySelector("[data-fil]");
        var champ = bloc.querySelector("#body");
        var jeton = bloc.querySelector("input[name='__RequestVerificationToken']");
        var estAdmin = bloc.getAttribute("data-role") === "admin";
        var membre = bloc.getAttribute("data-membre") || "";
        var url = script.getAttribute("data-url");
        var hubUrl = script.getAttribute("data-hub");
        var libelles = {
            moi: script.getAttribute("data-moi"),
            autre: script.getAttribute("data-autre"),
            erreur: script.getAttribute("data-erreur")
        };
        var occupe = false;

        Array.prototype.forEach.call(fil.querySelectorAll(".messagerie__tour"), function (tour, index) {
            tour.style.setProperty("--st-i", Math.min(index, 10));
        });

        function retirerVide() {
            var vide = fil.querySelector("[data-vide]");
            if (vide) {
                vide.remove();
            }
        }

        function ajouter(deMoi, texte, quand) {
            retirerVide();

            var ligne = document.createElement("div");
            ligne.className = "messagerie__tour messagerie__tour--" + (deMoi ? "moi" : "admin");

            var qui = document.createElement("span");
            qui.className = "messagerie__qui";
            qui.textContent = deMoi ? libelles.moi : libelles.autre;

            var corps = document.createElement("p");
            corps.className = "messagerie__texte";
            corps.textContent = texte;

            var heure = document.createElement("time");
            var date = quand ? new Date(quand) : new Date();
            heure.dateTime = date.toISOString();
            heure.textContent = date.toLocaleString();

            ligne.appendChild(qui);
            ligne.appendChild(corps);
            ligne.appendChild(heure);

            fil.appendChild(ligne);
            fil.scrollTop = fil.scrollHeight;
        }

        form.addEventListener("submit", function (evenement) {
            evenement.preventDefault();

            if (occupe) {
                return;
            }

            var texte = champ.value.trim();
            if (!texte) {
                return;
            }

            occupe = true;
            champ.value = "";

            var donnees = new FormData();
            donnees.append("body", texte);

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
                if (resultat && resultat.ok) {
                    ajouter(true, resultat.body, resultat.sentAt);
                    return;
                }

                ajouter(false, (resultat && resultat.message) || libelles.erreur, null);
            }).catch(function () {
                ajouter(false, libelles.erreur, null);
            }).then(function () {
                occupe = false;
                champ.focus();
            });
        });

        if (!window.signalR || !hubUrl) {
            return;
        }

        var connexion = new signalR.HubConnectionBuilder()
            .withUrl(hubUrl)
            .withAutomaticReconnect()
            .build();

        connexion.on("MessageReceived", function (message) {
            var pourMoi = estAdmin ? !message.fromAdmin : message.fromAdmin;
            if (!pourMoi) {
                return;
            }

            if (estAdmin && membre && message.memberUserId !== membre) {
                return;
            }

            ajouter(false, message.body, message.sentAtUtc);
            notifier(message);
        });

        connexion.start().catch(function () {
        });
    }

    function notifier(message) {
        var pastille = document.querySelector("[data-messages-badge]");
        if (pastille) {
            var valeur = parseInt(pastille.textContent, 10) || 0;
            pastille.textContent = String(valeur + 1);
            pastille.hidden = false;
            pastille.classList.remove("is-pop");
            void pastille.offsetWidth;
            pastille.classList.add("is-pop");
        }

        if (document.hidden && typeof Notification !== "undefined" && Notification.permission === "granted") {
            try {
                var titre = message.fromAdmin ? "Sleeptrack" : message.memberName;
                new Notification(titre, { body: message.body });
            } catch (e) {
                return;
            }
        }
    }

    if (document.readyState === "loading") {
        document.addEventListener("DOMContentLoaded", demarrer);
    } else {
        demarrer();
    }
}());
