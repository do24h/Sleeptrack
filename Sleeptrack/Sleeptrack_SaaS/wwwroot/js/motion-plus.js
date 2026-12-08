(function () {
    "use strict";

    if (typeof window === "undefined" || !window.matchMedia) {
        return;
    }

    if (window.matchMedia("(prefers-reduced-motion: reduce)").matches) {
        return;
    }

    var html = document.documentElement;
    var supportsScroll = window.CSS && CSS.supports && CSS.supports("animation-timeline", "scroll()");
    var traites = new WeakSet();
    var vueReveal = null;
    var vueCompteur = null;
    var vueJauge = null;

    var cibles = [
        [".home-hero > div:first-child > h1", "gauche"],
        [".home-hero > div:first-child > p", "gauche"],
        [".home-hero > div:first-child > .intro-pill", "gauche"],
        [".hero-actions > a", "pop"],
        [".home-hero > div:first-child > small", ""],
        [".steps > div > b", "pop"],
        [".steps > div > h2", ""],
        [".steps > div > p", ""],
        [".step-connector", "trait"],
        [".home-trends > .card", "gauche"],
        [".home-trends > div > *", "droite"],
        [".home-article-grid > *", "pop"],
        [".home-cta", ""],
        [".articles-page__intro", ""],
        [".articles-grid > *", "pop"],
        [".equipment-page__intro", ""],
        [".equipment-grid > *", "pop"],
        [".article-detail > *", ""],
        [".welcome", "gauche"],
        [".metrics > .card", "pop"],
        [".metrics > .metric", "pop"],
        [".dashboard-bottom > .card", "pop"],
        [".dashboard-side > .card", "pop"],
        [".admin-metrics > .card", "pop"],
        [".admin-charts > .card", "pop"],
        [".admin-bottom > .card", "pop"],
        [".card.pink .metric", "pop"],
        [".assistant__intro", "gauche"],
        [".assistant__fil", "zoom"],
        [".assistant__saisie", ""],
        [".assistant__avis", ""],
        [".messagerie__intro", "gauche"],
        [".messagerie__fil", "zoom"],
        [".messagerie__saisie", ""],
        [".admin-list-toolbar", ""],
        [".list-card", ""],
        [".admin-user-detail__card", ""],
        [".night-detail-metrics > *", "zoom"],
        [".night-detail-scale", ""],
        [".form-layout > *", ""],
        [".entries tbody tr", ""],
        [".recent-night-list li", ""],
        ["main > section", ""],
        ["main > .card", ""]
    ];

    function creerObservateurReveal() {
        if (!window.IntersectionObserver) {
            return null;
        }

        return new IntersectionObserver(function (entrees, observateur) {
            entrees.forEach(function (entree) {
                if (!entree.isIntersecting) {
                    return;
                }

                var element = entree.target;
                element.classList.add("is-in");
                observateur.unobserve(element);

                var nettoyer = function () {
                    element.removeAttribute("data-reveal");
                    element.style.removeProperty("--st-i");
                    element.removeEventListener("transitionend", nettoyer);
                };

                element.addEventListener("transitionend", nettoyer);
                window.setTimeout(nettoyer, 2600);
            });
        }, { rootMargin: "0px 0px -10% 0px", threshold: 0.05 });
    }

    var exclus = ".home-hero, .hero-preview, .hero-preview *, .assistant, .messagerie";

    function marquer(racine) {
        var aReveler = [];

        cibles.forEach(function (paire) {
            var selecteur = paire[0];
            var variante = paire[1];
            var liste;

            try {
                liste = racine.querySelectorAll(selecteur);
            } catch (e) {
                return;
            }

            var index = 0;

            Array.prototype.forEach.call(liste, function (element) {
                if (traites.has(element) || element.matches(exclus)) {
                    return;
                }

                var parent = element.parentElement;

                if (parent && parent.closest("[data-reveal]")) {
                    return;
                }

                traites.add(element);
                element.style.setProperty("--st-i", Math.min(index, 12));
                index += 1;

                var cadre = element.getBoundingClientRect();

                if (cadre.width === 0 && cadre.height === 0) {
                    element.setAttribute("data-entree", variante);
                    return;
                }

                if (cadre.top < window.innerHeight && cadre.bottom > 0) {
                    element.setAttribute("data-entree", variante);
                    return;
                }

                element.setAttribute("data-reveal", variante);
                aReveler.push(element);
            });
        });

        if (!vueReveal) {
            aReveler.forEach(function (element) {
                element.classList.add("is-in");
                element.removeAttribute("data-reveal");
            });
            return;
        }

        aReveler.forEach(function (element) {
            vueReveal.observe(element);
        });
    }

    function progression() {
        var barre = document.createElement("div");
        barre.className = "st-progress";
        barre.setAttribute("aria-hidden", "true");
        document.body.appendChild(barre);

        if (supportsScroll) {
            return;
        }

        var enAttente = false;

        function peindre() {
            var hauteur = document.documentElement.scrollHeight - window.innerHeight;
            var ratio = hauteur > 0 ? Math.min(1, Math.max(0, window.scrollY / hauteur)) : 0;
            barre.style.transform = "scaleX(" + ratio + ")";
            enAttente = false;
        }

        window.addEventListener("scroll", function () {
            if (enAttente) {
                return;
            }

            enAttente = true;
            window.requestAnimationFrame(peindre);
        }, { passive: true });

        window.addEventListener("resize", peindre, { passive: true });
        peindre();
    }

    function inclinaison(racine) {
        if (!window.matchMedia("(hover: hover) and (pointer: fine)").matches) {
            return;
        }

        var cartes = racine.querySelectorAll(".article-card, .equipment-card, .list-card, .admin-user-detail__card");

        Array.prototype.forEach.call(cartes, function (carte) {
            if (carte.hasAttribute("data-tilt")) {
                return;
            }

            carte.setAttribute("data-tilt", "");

            carte.addEventListener("pointermove", function (evenement) {
                var cadre = carte.getBoundingClientRect();
                var x = (evenement.clientX - cadre.left) / cadre.width;
                var y = (evenement.clientY - cadre.top) / cadre.height;

                carte.classList.add("is-pointing");
                carte.style.setProperty("--st-ry", ((x - 0.5) * 7).toFixed(2) + "deg");
                carte.style.setProperty("--st-rx", ((0.5 - y) * 7).toFixed(2) + "deg");
                carte.style.setProperty("--st-hx", (x * 100).toFixed(1) + "%");
                carte.style.setProperty("--st-hy", (y * 100).toFixed(1) + "%");
            });

            carte.addEventListener("pointerleave", function () {
                carte.classList.remove("is-pointing");
                carte.style.setProperty("--st-rx", "0deg");
                carte.style.setProperty("--st-ry", "0deg");
            });
        });
    }

    function creerObservateurCompteur() {
        if (!window.IntersectionObserver) {
            return null;
        }

        return new IntersectionObserver(function (entrees, observateur) {
            entrees.forEach(function (entree) {
                if (!entree.isIntersecting) {
                    return;
                }

                var element = entree.target;
                observateur.unobserve(element);

                var brut = element.textContent.trim();
                var final = parseInt(brut, 10);

                if (!isFinite(final)) {
                    return;
                }

                var debut = 0;
                var duree = 1100;

                function pas(maintenant) {
                    if (!debut) {
                        debut = maintenant;
                    }

                    var avancement = Math.min(1, (maintenant - debut) / duree);
                    var adouci = 1 - Math.pow(1 - avancement, 3);
                    element.textContent = String(Math.round(final * adouci));

                    if (avancement < 1) {
                        window.requestAnimationFrame(pas);
                        return;
                    }

                    element.textContent = brut;
                }

                element.textContent = "0";
                window.requestAnimationFrame(pas);
            });
        }, { threshold: 0.4 });
    }

    function compteurs(racine) {
        if (!vueCompteur) {
            return;
        }

        var liste = racine.querySelectorAll(".metric, .huge, .score-ring > strong");

        Array.prototype.forEach.call(liste, function (element) {
            if (element.hasAttribute("data-compteur")) {
                return;
            }

            if (!/^\d{1,6}$/.test(element.textContent.trim())) {
                return;
            }

            element.setAttribute("data-compteur", "");
            vueCompteur.observe(element);
        });
    }

    function creerObservateurJauge() {
        if (!window.IntersectionObserver) {
            return null;
        }

        return new IntersectionObserver(function (entrees, observateur) {
            entrees.forEach(function (entree) {
                if (!entree.isIntersecting) {
                    return;
                }

                var jauge = entree.target;
                observateur.unobserve(jauge);

                var final = Number(jauge.getAttribute("data-valeur"));
                var debut = 0;
                var duree = 1200;

                function pas(maintenant) {
                    if (!debut) {
                        debut = maintenant;
                    }

                    var avancement = Math.min(1, (maintenant - debut) / duree);
                    var adouci = 1 - Math.pow(1 - avancement, 3);
                    jauge.value = final * adouci;

                    if (avancement < 1) {
                        window.requestAnimationFrame(pas);
                        return;
                    }

                    jauge.value = final;
                }

                window.requestAnimationFrame(pas);
            });
        }, { threshold: 0.3 });
    }

    function jauges(racine) {
        if (!vueJauge) {
            return;
        }

        var liste = racine.querySelectorAll("progress[value]");

        Array.prototype.forEach.call(liste, function (jauge) {
            if (jauge.hasAttribute("data-valeur")) {
                return;
            }

            var valeur = Number(jauge.value);

            if (!isFinite(valeur) || valeur <= 0) {
                return;
            }

            jauge.setAttribute("data-valeur", valeur);
            jauge.value = 0;
            vueJauge.observe(jauge);

            window.setTimeout(function () {
                if (Number(jauge.value) === 0) {
                    vueJauge.unobserve(jauge);
                    jauge.value = valeur;
                }
            }, 6000);
        });
    }

    function balayer(racine) {
        marquer(racine);
        inclinaison(racine);
        compteurs(racine);
        jauges(racine);
    }

    function surveiller() {
        if (!window.MutationObserver) {
            return;
        }

        var enAttente = false;

        var observateur = new MutationObserver(function (mutations) {
            var utile = mutations.some(function (mutation) {
                return mutation.addedNodes.length > 0;
            });

            if (!utile || enAttente) {
                return;
            }

            enAttente = true;

            window.requestAnimationFrame(function () {
                enAttente = false;
                balayer(document);
            });
        });

        observateur.observe(document.body, { childList: true, subtree: true });
    }

    function demarrer() {
        html.classList.add("st-motion");
        vueReveal = creerObservateurReveal();
        vueCompteur = creerObservateurCompteur();
        vueJauge = creerObservateurJauge();
        balayer(document);
        progression();
        surveiller();
    }

    if (document.readyState === "loading") {
        document.addEventListener("DOMContentLoaded", demarrer);
    } else {
        demarrer();
    }
}());
