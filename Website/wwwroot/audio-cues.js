// Plays short sounds for things that happen in a game, one at a time
window.audioCues = (() => {
    let playing = null;

    return {
        // Does not wait for the sound, or say whether there was one, as a game goes on just the same without it
        play(address) {
            playing?.pause();
            playing = new Audio(address);
            playing.play().catch(problem => console.info(`Could not play ${address}: ${problem.message}`));
        }
    };
})();
