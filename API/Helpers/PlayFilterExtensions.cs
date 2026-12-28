using Hesketh.MecatolArchives.API.Data;

namespace Hesketh.MecatolArchives.API.Helpers;

public static class PlayFilterExtensions
{
    /// <summary>
    /// Only includes the games that match everything that is set in the filter
    /// </summary>
    public static IQueryable<DBM.Play> Matching(this IQueryable<DBM.Play> plays, PlayFilter filter)
    {
        if (filter.Status is { } status)
            plays = plays.Where(x => x.Status == (int)status);

        if (filter.PlayerCounts.Length > 0)
            plays = plays.Where(x => filter.PlayerCounts.Contains(x.Players.Count));

        foreach (var person in filter.WithPeople)
            plays = plays.Where(x => x.Players.Any(y => y.Person.Identifier == person));

        if (filter.WithoutPeople.Length > 0)
            plays = plays.Where(x => !x.Players.Any(y => filter.WithoutPeople.Contains(y.Person.Identifier)));

        foreach (var faction in filter.WithFactions)
            plays = plays.Where(x => x.Players.Any(y => y.Faction.Identifier == faction));

        if (filter.WithoutFactions.Length > 0)
            plays = plays.Where(x => !x.Players.Any(y => filter.WithoutFactions.Contains(y.Faction.Identifier)));

        foreach (var expansion in filter.WithExpansions)
            plays = plays.Where(x => x.Expansions.Any(y => y.Identifier == expansion));

        if (filter.WithoutExpansions.Length > 0)
            plays = plays.Where(x => !x.Expansions.Any(y => filter.WithoutExpansions.Contains(y.Identifier)));

        return plays;
    }
}
