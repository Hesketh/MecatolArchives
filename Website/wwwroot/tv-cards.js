// Lays out the reference cards on the TV in as many columns as makes them the largest, whatever shape they are.
window.tvCards = (() => {
    function fit() {
        const area = document.querySelector(".tv-factions");
        if (!area) return;

        const cards = [...area.children];
        const images = cards.map(card => card.querySelector("img")).filter(image => image.naturalWidth);
        if (!images.length) return;

        const style = getComputedStyle(area);
        const gap = parseFloat(style.columnGap);
        const width = area.clientWidth - 2 * parseFloat(style.paddingLeft);
        const height = area.clientHeight - 2 * parseFloat(style.paddingTop);
        const ratio = Math.min(...images.map(image => image.naturalWidth / image.naturalHeight));

        let best = 0;
        for (let columns = 1; columns <= cards.length; columns++) {
            const rows = Math.ceil(cards.length / columns);
            const size = Math.min((width - gap * (columns - 1)) / columns, (height - gap * (rows - 1)) / rows * ratio);
            if (size <= best) continue;

            best = size;
            area.style.setProperty("--columns", columns);
            area.style.setProperty("--rows", rows);
        }
        area.style.setProperty("--size", `${Math.floor(best)}px`);
    }

    addEventListener("resize", fit);
    return { fit };
})();
