namespace Hesketh.MecatolArchives.API.Data;

/// <param name="SpeakerOrder">When they pick a strategy card in the first round, with 1 being the speaker</param>
public sealed record CompanionPlayer(Person Person, Faction? Faction, Colour? Colour, int SpeakerOrder);

/// <summary>
/// What has happened so far in a game
/// </summary>
/// <remarks>The link that lets it be changed is left out, as anybody can see this</remarks>
public sealed class Companion
{
    public Guid PlayIdentifier { get; set; }
    public PlayStatus Status { get; set; }
    public uint PointGoal { get; set; }

    /// <summary>
    /// Clockwise, in the order that they sit
    /// </summary>
    public IReadOnlyList<CompanionPlayer> Players { get; set; } = [];

    /// <summary>
    /// In the order that they happened
    /// </summary>
    public IReadOnlyList<CompanionEvent> Events { get; set; } = [];

    /// <summary>
    /// Different after every change
    /// </summary>
    public int Revision { get; set; }

    /// <returns>Where the game is after everything that has happened</returns>
    public CompanionState Replay()
    {
        var state = new CompanionState(Players, PointGoal);
        foreach (var happened in Events)
            state.Apply(happened);
        return state;
    }

    /// <summary>
    /// The latest thing that can be taken back, or null if nothing can be. Pauses are passed over, as taking one back
    /// would count the time that the game was paused for.
    /// </summary>
    public CompanionEvent? FindLastToUndo()
    {
        return Events.LastOrDefault(x => !x.IsPause);
    }

    /// <param name="utcNow">
    /// When to stop counting the time of a game that is in progress, or null to leave it running. Others stop at the
    /// last thing that happened in them, as it can take a while before somebody finishes them.
    /// </param>
    public CompanionTimes MeasureTimes(DateTime? utcNow = null)
    {
        var times = new CompanionTimes();
        var state = new CompanionState(Players, PointGoal);
        foreach (var happened in Events)
        {
            state.Apply(happened);
            var timer = CompanionTimer.For(state);
            if (timer != null && state.IsDoingPrimary && SkipsPrimary(state.Current!.Identifier, happened.Number))
                timer = CompanionTimer.ForCard(StrategyCard.Imperial);
            times.Switch(timer, happened.UtcTime);
            if (happened.Kind == CompanionEventKind.StrategicAction) times.CountUse(happened.Value);
        }

        if (Status != PlayStatus.InProgress) times.Switch(null, Events.Count == 0 ? default : Events[^1].UtcTime);
        else if (utcNow is { } end) times.Switch(null, end);
        return times;
    }

    /// <summary>
    /// Whether the turn went on without the primary of Imperial being finished, as in games from before that was
    /// recorded. All of its time counted for the card in those.
    /// </summary>
    private bool SkipsPrimary(Guid player, int number)
    {
        var next = Events.Where(x => x.Number > number).FirstOrDefault(x => x.Kind is CompanionEventKind.CompletePrimary
            or CompanionEventKind.EndTurn or CompanionEventKind.TacticalAction or CompanionEventKind.StrategicAction
            or CompanionEventKind.ComponentAction || x.Kind == CompanionEventKind.Eliminate && x.PersonIdentifier == player);
        return next is { Kind: not (CompanionEventKind.CompletePrimary or CompanionEventKind.Eliminate) };
    }

    /// <returns>Why something cannot happen next, or null if it can</returns>
    public string? FindProblem(CompanionEvent next)
    {
        if (Status != PlayStatus.InProgress) return "The game is not in progress";
        if (next.Number != Events.Count + 1) return "The game has moved on since then";
        return Replay().FindProblem(next);
    }
}

/// <summary>
/// What an admin can see and change about the companion of a game
/// </summary>
/// <param name="Link">Identifies the companion to those that can change it</param>
/// <param name="ShownOnDraft">Whether the page of the draft leads to it</param>
public sealed record CompanionAccess(Guid Link, bool ShownOnDraft);
