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

    /// <summary>
    /// Works out the expansions that are needed for all of the given tiles
    /// </summary>
    /// <param name="expansions">Every expansion, with those to take first when several would do as well at the start</param>
    /// <param name="chosen">Those already chosen, which are included whether or not they are needed</param>
    public static HashSet<Guid> FindRequired(IEnumerable<string> tiles,
        IReadOnlyDictionary<string, ICollection<Guid>> tileExpansions, IReadOnlyCollection<Guid> expansions,
        IEnumerable<Guid> chosen)
    {
        var choices = tiles.Select(tileExpansions.GetValueOrDefault).OfType<ICollection<Guid>>()
            .Where(x => x.Count > 0).ToList();

        // Tiles that only come with one expansion need it. A tile that comes with several needs any one of them,
        // for which whichever covers the most of the remaining tiles is taken.
        var required = choices.Where(x => x.Count == 1).Select(x => x.First()).Concat(chosen).ToHashSet();
        var remaining = choices.Where(x => !x.Any(required.Contains)).ToList();
        while (remaining.Count > 0)
        {
            var next = expansions.MaxBy(x => remaining.Count(y => y.Contains(x)));
            // None of the expansions given have what is left
            if (remaining.RemoveAll(x => x.Contains(next)) == 0) break;
            required.Add(next);
        }

        return required;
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
