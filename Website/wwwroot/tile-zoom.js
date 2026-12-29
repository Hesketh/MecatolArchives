// Shows a large copy of a tile while the mouse is over it, or after it is tapped.
// Tiles are marked with data-tile-zoom, or data-tile-zoom="hover" where a tap already does something else.
// Anything with the address of a picture in data-card-zoom shows that while the mouse is over it.
(() => {
    const hoverDelay = 200;
    const gap = 12;

    let overlay = null;
    let picture = null;
    let source = null;
    let tapped = false;
    let timer = 0;
    let watch = 0;
    let lastPointer = "mouse";

    const tileAt = target => target instanceof Element ? target.closest("[data-tile-zoom], [data-card-zoom]") : null;
    const imageOf = tile => tile.matches("img") ? tile : tile.querySelector("img");

    function create() {
        overlay = document.createElement("div");
        overlay.className = "tile-zoom";
        overlay.setAttribute("aria-hidden", "true");
        picture = document.createElement("img");
        picture.alt = "";
        overlay.append(picture);
    }

    function open(tile, byTap) {
        if (tile.dataset.cardZoom) return openCard(tile);

        const image = imageOf(tile);
        // Such as a place with no tile, or a tile with no picture
        if (!image || !image.naturalWidth) return close();

        if (!overlay) create();
        if (!overlay.isConnected) document.body.append(overlay);
        source = tile;
        tapped = byTap;
        picture.onload = null;
        picture.style.maxHeight = "";
        overlay.classList.remove("tile-zoom-card");
        picture.src = image.currentSrc || image.src;
        // Hyperlanes are shown turned as they are on the map
        picture.style.transform = image.style.transform;
        overlay.classList.toggle("tile-zoom-tapped", byTap);
        overlay.classList.add("tile-zoom-open");
        overlay.style.left = overlay.style.top = "";
        if (!byTap) placeBeside(tile);

        watchSource();
    }

    function openCard(from) {
        if (!overlay) create();
        if (!overlay.isConnected) document.body.append(overlay);
        source = from;
        // Not until it has loaded, as its size is not known before
        overlay.classList.remove("tile-zoom-open", "tile-zoom-tapped");
        overlay.classList.add("tile-zoom-card");
        overlay.style.left = overlay.style.top = "";
        picture.style.transform = "";
        picture.onload = () => {
            if (source !== from) return;
            overlay.classList.add("tile-zoom-open");
            placeAboveOrBelow(from);
        };
        picture.src = from.dataset.cardZoom;
        watchSource();
    }

    // The page can take the tile away without the mouse moving
    function watchSource() {
        clearInterval(watch);
        watch = setInterval(() => source.isConnected || close(), 250);
    }

    // For cards, which are wider than they are high
    function placeAboveOrBelow(name) {
        const from = name.getBoundingClientRect();
        const above = from.top - gap, below = innerHeight - from.bottom - gap;
        // Small enough to leave the name in view, unless that would be too small to read
        picture.style.maxHeight = `${Math.max(280, above, below)}px`;
        const width = overlay.offsetWidth, height = overlay.offsetHeight;
        const y = above >= below ? above - height : from.bottom + gap;
        overlay.style.left = `${Math.max(0, Math.min(from.left, innerWidth - width))}px`;
        overlay.style.top = `${Math.max(0, Math.min(y, innerHeight - height))}px`;
    }

    function placeBeside(tile) {
        const from = tile.getBoundingClientRect();
        const width = overlay.offsetWidth, height = overlay.offsetHeight;
        const right = from.right + gap, left = from.left - gap - width;
        const x = right + width <= innerWidth || left < 0 ? Math.min(right, innerWidth - width) : left;
        const y = from.top + from.height / 2 - height / 2;
        overlay.style.left = `${Math.max(0, x)}px`;
        overlay.style.top = `${Math.max(0, Math.min(y, innerHeight - height))}px`;
    }

    function close() {
        clearTimeout(timer);
        clearInterval(watch);
        source = null;
        tapped = false;
        overlay?.classList.remove("tile-zoom-open");
    }

    document.addEventListener("pointerover", event => {
        if (event.pointerType !== "mouse" || event.buttons || tapped) return;

        const tile = tileAt(event.target);
        if (tile === source && tile) return;
        clearTimeout(timer);
        if (!tile) close();
        // No waiting when going from one tile to the next
        else if (source) open(tile, false);
        else timer = setTimeout(() => tile.isConnected && open(tile, false), hoverDelay);
    });
    document.documentElement.addEventListener("pointerleave", () => tapped || close());

    document.addEventListener("pointerdown", event => {
        lastPointer = event.pointerType;
        // Out of the way of dragging and clicking
        if (!tapped) close();
    }, true);

    document.addEventListener("click", event => {
        if (tapped) {
            close();
            return;
        }

        const tile = tileAt(event.target);
        if (lastPointer === "mouse" || !tile || tile.dataset.cardZoom || tile.dataset.tileZoom === "hover" || event.target.closest("a, button")) return;
        open(tile, true);
    });

    document.addEventListener("keydown", event => event.key === "Escape" && close());
    document.addEventListener("scroll", close, true);
    addEventListener("resize", close);
})();
