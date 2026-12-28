// Leaves full screen before a link opens a new tab. Otherwise the browser of a tablet leaves it while the tab opens,
// and can keep laying pages out for the full screen, with their top hidden behind its toolbar.
(() => {
    document.addEventListener("click", event => {
        const link = event.target instanceof Element ? event.target.closest("a[target=_blank]") : null;
        if (!link || !document.fullscreenElement) return;

        event.preventDefault();
        // Not full screen the second time, so the link then opens as usual
        document.exitFullscreen().then(() => link.click());
    }, true);
})();
