(() => {
    const lists = document.querySelectorAll("[data-favorites-scope][data-favorites-user]");

    lists.forEach((list) => {
        const userId = list.dataset.favoritesUser;
        const scope = list.dataset.favoritesScope;
        const cards = list.querySelector(".articles-grid, .equipment-grid");

        if (!userId || !scope || !cards) return;

        const storageKey = `sleeptrack.catalogFavorites.v1.${encodeURIComponent(userId)}.${scope}`;
        let favorites = new Set();

        try {
            const saved = JSON.parse(localStorage.getItem(storageKey) || "[]");
            if (Array.isArray(saved)) favorites = new Set(saved.filter((id) => typeof id === "string"));
        } catch {
            favorites = new Set();
        }

        const cardElements = () => Array.from(cards.querySelectorAll("[data-favorite-card]"));

        const refresh = () => {
            cardElements().forEach((card) => {
                const button = card.querySelector("[data-favorite-toggle]");
                if (!button) return;
                const isFavorite = favorites.has(button.dataset.favoriteId);
                button.setAttribute("aria-pressed", String(isFavorite));
            });

            cardElements()
                .map((card, index) => ({ card, index, favorite: favorites.has(card.querySelector("[data-favorite-toggle]")?.dataset.favoriteId) }))
                .sort((left, right) => Number(right.favorite) - Number(left.favorite) || left.index - right.index)
                .forEach(({ card }) => cards.append(card));
        };

        list.addEventListener("click", (event) => {
            const button = event.target.closest("[data-favorite-toggle]");
            if (!button || !list.contains(button)) return;

            const id = button.dataset.favoriteId;
            if (!id) return;

            if (favorites.has(id)) favorites.delete(id);
            else favorites.add(id);

            try {
                localStorage.setItem(storageKey, JSON.stringify([...favorites]));
            } catch {
                // Keep the favorite state for this page session if storage is unavailable.
            }

            refresh();
        });

        refresh();
    });
})();
