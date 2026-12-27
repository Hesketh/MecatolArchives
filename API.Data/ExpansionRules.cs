namespace Hesketh.MecatolArchives.API.Data;

public static class ExpansionRules
{
    /// <returns>
    /// Whether something can be used with the chosen expansions, which is when it comes with any of them or is from
    /// the base game
    /// </returns>
    public static bool IsAvailable(ICollection<Guid>? expansions, ICollection<Guid> chosen)
    {
        return expansions is not { Count: > 0 } || expansions.Any(chosen.Contains);
    }

    /// <returns>
    /// The secret objectives that can be used with the chosen expansions, leaving out those that have a later version
    /// which can be used as well
    /// </returns>
    public static IEnumerable<SecretObjective> FindAvailable(ICollection<SecretObjective> objectives, ICollection<Guid> chosen)
    {
        var known = objectives.ToDictionary(x => x.Identifier);
        return objectives.Where(x => IsUsable(x) && !Successors(x).Any(IsUsable));

        bool IsUsable(SecretObjective objective) =>
            objective.ExpansionIdentifier is not { } expansion || chosen.Contains(expansion);

        // Every later version, as the expansion of one further on can be chosen without that of the next
        IEnumerable<SecretObjective> Successors(SecretObjective objective)
        {
            var seen = new HashSet<Guid> { objective.Identifier };
            while (objective.SucceededByIdentifier is { } next && seen.Add(next) && known.TryGetValue(next, out var successor))
                yield return objective = successor;
        }
    }

    /// <returns>
    /// The agendas that can be used with the chosen expansions, leaving out those that any of them removes
    /// </returns>
    public static IEnumerable<Agenda> FindAvailable(IEnumerable<Agenda> agendas, ICollection<Guid> chosen)
    {
        return agendas.Where(x => (x.ExpansionIdentifier is not { } expansion || chosen.Contains(expansion))
                                  && !x.RemovedByIdentifiers.Any(chosen.Contains));
    }

    /// <returns>Whether every tile of a map can be used with the chosen expansions</returns>
    public static bool IsAvailable(string map, IReadOnlyDictionary<string, ICollection<Guid>> tileExpansions,
        ICollection<Guid> chosen)
    {
        return (MapString.Parse(map) ?? []).Select(x => x.Number).OfType<string>()
            .All(x => IsAvailable(tileExpansions.GetValueOrDefault(x), chosen));
    }
}
