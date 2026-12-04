// =============================================================================
// chart-motion.js — US-57 · animation des graphiques
// -----------------------------------------------------------------------------
// Les graphiques sont dessinés dans un <canvas> par Chart.js : le CSS ne peut
// rien pour eux, tout passe par la configuration de la librairie.
//
// Ce fichier ne crée aucun graphique. Il règle les valeurs par défaut de
// Chart.js, donc les quatre graphiques du projet en héritent sans qu'on
// touche à admin-registrations.js, sleep-trends.js ni home-trends.js.
// Il doit donc être chargé APRÈS chart.umd.min.js et AVANT ces trois fichiers.
//
// Chaque affectation est protégée : si une clé changeait de nom dans une
// version future de Chart.js, le graphique s'afficherait sans animation
// plutôt que de planter la page.
// =============================================================================
(function () {
    'use strict';

    var Chart = window.Chart;
    if (!Chart || !Chart.defaults) return;

    var d = Chart.defaults;

    // Même règle que dans motion.css : le réglage système prime.
    var mouvementReduit = window.matchMedia
        && window.matchMedia('(prefers-reduced-motion: reduce)').matches;

    if (mouvementReduit) {
        d.animation = false;
        return;
    }

    // --- Tracé à l'ouverture -------------------------------------------------
    // easeOutQuart décélère franchement : la courbe se déploie vite puis se pose.
    if (d.animation) {
        d.animation.duration = 900;
        d.animation.easing = 'easeOutQuart';
    }

    // --- Réaction au survol --------------------------------------------------
    // Court, sinon le graphique traîne derrière le curseur.
    if (d.transitions && d.transitions.active && d.transitions.active.animation) {
        d.transitions.active.animation.duration = 180;
    }

    // Le point le plus proche en abscisse réagit, même si le curseur n'est pas
    // exactement dessus : on lit une date, pas un pixel.
    if (d.hover) {
        d.hover.mode = 'index';
        d.hover.intersect = false;
    }

    if (d.plugins && d.plugins.tooltip) {
        d.plugins.tooltip.animation = { duration: 180 };
    }

    if (!d.elements) return;

    // --- Trait et points -----------------------------------------------------
    // Points masqués au repos, révélés au survol : la ligne reste lisible, et
    // le point qui apparaît désigne exactement la valeur lue.
    // (Pour revenir aux points toujours visibles : radius = 3.)
    if (d.elements.line) {
        d.elements.line.tension = 0.35;   // 0 = segments droits
        d.elements.line.borderWidth = 2;
    }

    if (d.elements.point) {
        d.elements.point.radius = 0;
        d.elements.point.hoverRadius = 6;
        d.elements.point.hoverBorderWidth = 3;
        d.elements.point.hitRadius = 14;  // zone de survol, invisible
    }

    // --- Barres --------------------------------------------------------------
    if (d.elements.bar) {
        d.elements.bar.borderRadius = 6;
    }
})();
