// Lets the games on the TV be chosen with the arrows of a remote or keyboard, as there is no mouse
window.tvGames = (() => {
    const games = () => [...document.querySelectorAll(".tv-game")];
    let last = null;

    const focus = game => {
        if (!game) return;
        last = game.href;
        game.focus();
    };

    document.addEventListener("keydown", event => {
        const step = { ArrowDown: 1, ArrowRight: 1, ArrowUp: -1, ArrowLeft: -1 }[event.key];
        const all = games();
        if (!step || all.length === 0) return;

        event.preventDefault();
        const current = all.indexOf(document.activeElement);
        focus(current < 0 ? all[0] : all[Math.min(Math.max(current + step, 0), all.length - 1)]);
    });

    return {
        // Chooses the game that was chosen last, such as after coming back from it, unless there is one already
        start() {
            const all = games();
            if (!all.includes(document.activeElement)) focus(all.find(x => x.href === last) ?? all[0]);
        }
    };
})();
