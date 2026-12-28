namespace Hesketh.MecatolArchives.API.Data;

public enum CompanionTimerKind
{
    /// <summary>All of the time that is counted</summary>
    Game,
    Player,
    StrategyCard,

    /// <summary>The steps of the status phase that everybody does together</summary>
    StatusPhase,
    AgendaPhase,

    /// <summary>Checking the strategy cards once they have all been picked</summary>
    StrategyPhase
}

/// <summary>
/// Something that time is counted for
/// </summary>
/// <param name="Player">Only for players</param>
/// <param name="Card">Only for strategy cards</param>
public readonly record struct CompanionTimer(CompanionTimerKind Kind, Guid Player = default, int Card = 0)
{
    public static readonly CompanionTimer Game = new(CompanionTimerKind.Game);
    public static readonly CompanionTimer StatusPhase = new(CompanionTimerKind.StatusPhase);
    public static readonly CompanionTimer AgendaPhase = new(CompanionTimerKind.AgendaPhase);
    public static readonly CompanionTimer StrategyPhase = new(CompanionTimerKind.StrategyPhase);

    public static CompanionTimer ForPlayer(Guid person) => new(CompanionTimerKind.Player, Player: person);
    public static CompanionTimer ForCard(int card) => new(CompanionTimerKind.StrategyCard, Card: card);

    /// <returns>What the time is for besides the game, or null if it is not being counted</returns>
    public static CompanionTimer? For(CompanionState state)
    {
        if (!state.IsRunning) return null;
        if (state.Phase == CompanionPhase.Agenda) return AgendaPhase;
        if (state.IsCheckingCards) return StrategyPhase;
        if (state is { ResolvingCard: { } card, IsDoingPrimary: false }) return ForCard(card);
        return state.Current is { } player ? ForPlayer(player.Identifier) : StatusPhase;
    }
}

/// <summary>
/// How long everything in a game has taken. Besides the game itself, only one timer runs at a time.
/// </summary>
public sealed class CompanionTimes
{
    private readonly Dictionary<CompanionTimer, TimeSpan> _counted = [];
    private readonly Dictionary<int, int> _uses = [];
    private readonly Dictionary<int, TimeSpan> _beforeLatestUse = [];
    private DateTime _since;

    /// <summary>
    /// What is being timed besides the game, or null if nothing is
    /// </summary>
    public CompanionTimer? Running { get; private set; }

    public bool IsRunning(CompanionTimer timer)
    {
        return Running != null && (timer == Running || timer == CompanionTimer.Game);
    }

    /// <param name="utcNow">Only matters for timers that are running</param>
    public TimeSpan Of(CompanionTimer timer, DateTime utcNow)
    {
        var counted = _counted.GetValueOrDefault(timer);
        // The clock of whoever asks can be slightly behind that of the API
        return IsRunning(timer) && utcNow > _since ? counted + (utcNow - _since) : counted;
    }

    /// <param name="utcNow">Only matters while the card is being timed</param>
    /// <returns>How much of the time of a strategy card is from the last time that it was used</returns>
    public TimeSpan OfLatestUse(int card, DateTime utcNow)
    {
        return Of(CompanionTimer.ForCard(card), utcNow) - _beforeLatestUse.GetValueOrDefault(card);
    }

    /// <returns>How many times a strategy card has been used</returns>
    public int UsesOf(int card)
    {
        return _uses.GetValueOrDefault(card);
    }

    internal void CountUse(int card)
    {
        _uses[card] = UsesOf(card) + 1;
        // What is running has only just been switched to, so none of the new use has been counted yet
        _beforeLatestUse[card] = _counted.GetValueOrDefault(CompanionTimer.ForCard(card));
    }

    /// <summary>
    /// Stops what is running, and starts something else unless it is null
    /// </summary>
    internal void Switch(CompanionTimer? next, DateTime utcTime)
    {
        if (Running is { } running)
        {
            _counted[running] = Of(running, utcTime);
            _counted[CompanionTimer.Game] = Of(CompanionTimer.Game, utcTime);
        }

        Running = next;
        _since = utcTime;
    }
}
