namespace Hesketh.MecatolArchives.API.Data;

/// <param name="SpeakerOrder">When they pick a strategy card in the first round, with 1 being the speaker</param>
public sealed record CompanionPlayer(Person Person, Faction? Faction, Colour? Colour, int SpeakerOrder);

/// <summary>
/// What has happened so far in a game
/// </summary>
/// <remarks>The links that let it be changed are left out, as anybody can see this</remarks>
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

    /// <summary>
    /// The link to share with players. Only there when the control link was used, as nobody else needs it.
    /// </summary>
    public Guid? PlayerLink { get; set; }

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
            if (timer == CompanionTimer.StrategyPhase && SkipsConfirming(happened.Number))
                timer = CompanionTimer.ForPlayer(state.InitiativeOrder[0].Identifier);
            times.Switch(timer, happened.UtcTime);
            if (happened.Kind == CompanionEventKind.StrategicAction) times.CountUse(happened.Value);
        }

        if (Status != PlayStatus.InProgress) times.Switch(null, Events.Count == 0 ? default : Events[^1].UtcTime);
        else if (utcNow is { } end) times.Switch(null, end);
        return times;
    }

    /// <summary>
    /// Whether the action phase started without the strategy cards being confirmed, as in games from before that was
    /// recorded. The time counted for whoever went first in those.
    /// </summary>
    private bool SkipsConfirming(int number)
    {
        return Events.Where(x => x.Number > number)
            .FirstOrDefault(x => x.IsInActionPhase || x.Kind == CompanionEventKind.ConfirmCards) is { IsInActionPhase: true };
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

    /// <returns>
    /// Why the player whose turn it is cannot do something by themselves, or null if they can. It must be possible as
    /// well, for which see <see cref="FindProblem"/>.
    /// </returns>
    public string? FindPlayerProblem(CompanionEvent next)
    {
        return IsForPlayer(Replay(), next) ? null : "Only whoever controls the game can do that";
    }

    /// <summary>
    /// Whoever can take back the latest thing by themselves, as they did it and nothing has happened since
    /// </summary>
    /// <returns>Null if nobody can</returns>
    public Guid? FindWhoCanUndo()
    {
        if (Status != PlayStatus.InProgress || Events.Count == 0) return null;

        var state = new CompanionState(Players, PointGoal);
        foreach (var happened in Events.SkipLast(1)) state.Apply(happened);
        if (!IsForPlayer(state, Events[^1])) return null;
        return Events[^1].Kind == CompanionEventKind.FinishFollowing ? Events[^1].PersonIdentifier : state.Current?.Identifier;
    }

    private static bool IsForPlayer(CompanionState state, CompanionEvent next)
    {
        return next.Kind switch
        {
            CompanionEventKind.PickCard or CompanionEventKind.TacticalAction or CompanionEventKind.StrategicAction
                or CompanionEventKind.ComponentAction or CompanionEventKind.CompletePrimary
                or CompanionEventKind.Pass or CompanionEventKind.FinishFollowing => true,
            // The others may not be done with a strategy card yet
            CompanionEventKind.EndTurn => state.ResolvingCard == null,
            CompanionEventKind.BecomeSpeaker => state.IsChoosingSpeaker,
            CompanionEventKind.GiveCard => state.CardToGive != null,
            CompanionEventKind.Score when next.PersonIdentifier == state.Current?.Identifier => next.Source switch
            {
                PointSource.Custodians => true,
                PointSource.Imperial => state is { IsDoingPrimary: true, ImperialPointScored: false },
                PointSource.PublicObjective => next.ObjectiveIdentifier != null
                                               && state is { IsDoingPrimary: true, ImperialObjectiveScored: false },
                _ => false
            },
            _ => false
        };
    }

    /// <summary>
    /// Everybody finishes following a strategy card at about the same time, before they see that others did. That does
    /// not get in the way of anything else, so what was meant to be in the same place comes after those.
    /// </summary>
    /// <returns>The event with the number that it can have now, or as it was if something else has happened</returns>
    public CompanionEvent MoveAfterFollowers(CompanionEvent next)
    {
        // Each card is only used once in a round, so this cannot be about a later use
        var canMove = next.Kind == CompanionEventKind.FinishFollowing || next.Number > 0 && next.Number <= Events.Count
            && Events.Skip(next.Number - 1).All(x => x.Kind == CompanionEventKind.FinishFollowing)
            && Replay().ResolvingCard != null;
        return canMove ? next with { Number = Events.Count + 1 } : next;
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
/// <param name="Link">Lets players do what they can on their own turn</param>
/// <param name="ControlLink">Lets anything about the game be changed</param>
/// <param name="ShownOnDraft">Whether the page of the draft leads to the link for players</param>
public sealed record CompanionAccess(Guid Link, Guid ControlLink, bool ShownOnDraft);
