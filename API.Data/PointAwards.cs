namespace Hesketh.MecatolArchives.API.Data;

/// <summary>
/// Points that a player gains from an agenda, or loses if they are negative
/// </summary>
public sealed record PointAward(Guid PersonIdentifier, int Points);

/// <summary>
/// Players who all gain or lose the same points for the same reason, which can be corrected before it is recorded
/// </summary>
/// <param name="Chosen">Who it should be by the rules, as far as that is known</param>
public sealed record PointAwardGroup(AgendaMoment When, AgendaTarget Target, int Points, HashSet<Guid> Chosen)
{
    /// <summary>
    /// Whether at most one player can be chosen
    /// </summary>
    public bool IsSingle => Target == AgendaTarget.Owner;

    /// <summary>
    /// Adds a player, or removes them if they are already chosen
    /// </summary>
    public void Toggle(Guid player)
    {
        if (Chosen.Remove(player)) return;
        if (IsSingle) Chosen.Clear();
        Chosen.Add(player);
    }
}

/// <summary>
/// Works out whose points an agenda changes
/// </summary>
public static class PointAwards
{
    /// <param name="state">From before the agenda is resolved, as the votes are gone after that</param>
    public static List<PointAwardGroup> ForOutcome(Agenda agenda, CompanionState state, string outcome)
    {
        if (agenda.Choice != AgendaChoice.ForOrAgainst) return ForGain(agenda, state, state.FindOwner(agenda.Choice, outcome));

        return Is(outcome, "For") ? Find(agenda, state, AgendaMoment.For, null)
            : Is(outcome, "Against") ? Find(agenda, state, AgendaMoment.Against, null)
            : [];
    }

    /// <param name="owner">Null if it is not known, as with a planet</param>
    public static List<PointAwardGroup> ForGain(Agenda agenda, CompanionState state, CompanionPlayerState? owner)
    {
        return Find(agenda, state, AgendaMoment.Gained, owner);
    }

    /// <param name="to">Null if it is not known, or if it is nobody</param>
    public static List<PointAwardGroup> ForTransfer(Agenda agenda, CompanionState state, CompanionLaw law, CompanionPlayerState? to)
    {
        if (to != null && to.Identifier == law.Holder?.Identifier) return [];
        return [..Find(agenda, state, AgendaMoment.Gained, to), ..Find(agenda, state, AgendaMoment.Lost, law.Holder)];
    }

    public static List<PointAwardGroup> ForRepeal(Agenda agenda, CompanionState state, CompanionLaw law)
    {
        return Find(agenda, state, AgendaMoment.Repealed, law.Holder);
    }

    /// <returns>What each player gains or loses in total, or null if nobody does</returns>
    public static IReadOnlyList<PointAward>? Combine(IEnumerable<PointAwardGroup> groups)
    {
        var awards = groups.SelectMany(x => x.Chosen.Select(y => (Player: y, x.Points)))
            .GroupBy(x => x.Player)
            .Select(x => new PointAward(x.Key, x.Sum(y => y.Points)))
            .Where(x => x.Points != 0).ToList();
        return awards.Count == 0 ? null : awards;
    }

    private static List<PointAwardGroup> Find(Agenda agenda, CompanionState state, AgendaMoment when, CompanionPlayerState? owner)
    {
        var players = state.Players.Where(x => !x.Eliminated).ToList();
        return agenda.Points.Where(x => x.When == when).Select(change =>
        {
            // The owner can be from before the latest change, which came with new objects for the same players
            IEnumerable<CompanionPlayerState> chosen = change.Target switch
            {
                AgendaTarget.Owner => players.Where(x => x.Identifier == owner?.Identifier),
                AgendaTarget.VotedFor => players.Where(x => state.Votes.Any(y => y.Player == x && y.Outcome != null && Is(y.Outcome, "For"))),
                AgendaTarget.MostPoints => players.Where(x => x.Points == players.Max(y => y.Points)),
                AgendaTarget.FewestPoints => players.Where(x => x.Points == players.Min(y => y.Points)),
                _ => []
            };
            // Nobody can have fewer than no points
            return new PointAwardGroup(when, change.Target, change.Points,
                chosen.Where(x => x.Points + change.Points >= 0).Select(x => x.Identifier).ToHashSet());
        }).ToList();
    }

    private static bool Is(string outcome, string expected)
    {
        return outcome.Trim().Equals(expected, StringComparison.OrdinalIgnoreCase);
    }
}
