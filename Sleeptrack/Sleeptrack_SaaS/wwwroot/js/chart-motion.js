function createLineReveal() {
    const reducedMotion = window.matchMedia('(prefers-reduced-motion: reduce)');
    let progress = reducedMotion.matches ? 1 : 0;
    let frame;
    let observer;

    function stop() {
        cancelAnimationFrame(frame);
        observer?.disconnect();
    }

    function play(chart) {
        stop();
        progress = reducedMotion.matches ? 1 : 0;
        chart.draw();
        if (progress === 1) return;

        const start = performance.now();
        function step(now) {
            const elapsed = reducedMotion.matches ? 1 : Math.min(1, (now - start) / 650);
            progress = 1 - (1 - elapsed) ** 2;
            chart.draw();
            if (elapsed < 1) frame = requestAnimationFrame(step);
        }
        frame = requestAnimationFrame(step);
    }

    function playWhenVisible(chart) {
        if (reducedMotion.matches) return;
        if (!('IntersectionObserver' in window)) {
            play(chart);
            return;
        }

        observer = new IntersectionObserver(entries => {
            if (entries.some(entry => entry.isIntersecting)) play(chart);
        }, { threshold: 0.2 });
        observer.observe(chart.canvas);
    }

    return {
        play,
        playWhenVisible,
        plugin: {
            id: 'lineReveal',
            beforeDatasetsDraw(chart) {
                chart.ctx.save();
                if (progress === 1) return;
                chart.ctx.beginPath();
                chart.ctx.rect(0, 0, chart.width * progress, chart.height);
                chart.ctx.clip();
            },
            afterDatasetsDraw(chart) {
                chart.ctx.restore();
            },
            afterDestroy: stop
        }
    };
}

// Configure les animations après Chart.js et avant la création des graphiques.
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
