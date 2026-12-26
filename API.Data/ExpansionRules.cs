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

    /// <returns>Whether every tile of a map can be used with the chosen expansions</returns>
    public static bool IsAvailable(string map, IReadOnlyDictionary<string, ICollection<Guid>> tileExpansions,
        ICollection<Guid> chosen)
    {
        return (MapString.Parse(map) ?? []).Select(x => x.Number).OfType<string>()
            .All(x => IsAvailable(tileExpansions.GetValueOrDefault(x), chosen));
    }
}
