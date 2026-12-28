using Hesketh.MecatolArchives.API.Client.Clients;
using Hesketh.MecatolArchives.API.Data;
using Hesketh.MecatolArchives.Website.Helpers;

namespace Hesketh.MecatolArchives.Website.Services;

/// <param name="Home">Whether it is in the home system of a faction</param>
public sealed record CataloguePlanet(string Name, PlanetTraits Traits, bool Home, bool MecatolRex);

/// <summary>
/// Everything that can turn up in a game with its expansions, so that it can be chosen instead of typed in
/// </summary>
public sealed class CompanionCatalogue
{
    private static readonly string[] MecatolRexTiles = ["18", "112"];

    public required IReadOnlyList<Agenda> Agendas { get; init; }
    public required IReadOnlyList<PublicObjective> PublicObjectives { get; init; }
    public required IReadOnlyList<SecretObjective> SecretObjectives { get; init; }

    /// <summary>
    /// Those of the map of the game, or all that are known if it has none that are recorded
    /// </summary>
    public required IReadOnlyList<CataloguePlanet> Planets { get; init; }

    public IEnumerable<Agenda> FindAgendas(CompanionState state)
    {
        return Agendas.Where(x => state.Laws.All(y => y.AgendaIdentifier != x.Identifier));
    }

    /// <returns>Those that have not been revealed yet</returns>
    public IEnumerable<PublicObjective> FindPublicObjectives(CompanionState state)
    {
        return PublicObjectives.Where(x => state.FindObjective(x.Identifier) == null);
    }

    /// <returns>Those that nobody has scored yet</returns>
    public IEnumerable<SecretObjective> FindSecretObjectives(CompanionState state)
    {
        return SecretObjectives.Where(x => !state.ScoredSecrets.Contains(x.Identifier));
    }

    /// <returns>The planets that an agenda can elect, or none if it does not elect one</returns>
    public IEnumerable<CataloguePlanet> FindPlanets(AgendaChoice choice)
    {
        return choice switch
        {
            AgendaChoice.Planet => Planets,
            AgendaChoice.CulturalPlanet => Planets.Where(x => x.Traits.HasFlag(PlanetTraits.Cultural)),
            AgendaChoice.HazardousPlanet => Planets.Where(x => x.Traits.HasFlag(PlanetTraits.Hazardous)),
            AgendaChoice.IndustrialPlanet => Planets.Where(x => x.Traits.HasFlag(PlanetTraits.Industrial)),
            AgendaChoice.NonHomePlanet => Planets.Where(x => x is { Home: false, MecatolRex: false }),
            _ => []
        };
    }

    public static IReadOnlyList<CataloguePlanet> FindPlanets(Play play, IReadOnlyDictionary<string, TileDetails> details,
        IReadOnlySet<string> factionHomes)
    {
        var onMap = (MapString.Parse(play.Map) ?? []).Select(x => x.Number)
            .Concat(play.Players.Select(x => x.Faction.HomeTile)).OfType<string>().ToHashSet();
        var planets = Describe(details.Where(x => onMap.Contains(x.Key)));
        return planets.Count > 0 ? planets : Describe(details);

        List<CataloguePlanet> Describe(IEnumerable<KeyValuePair<string, TileDetails>> tiles)
        {
            return tiles.SelectMany(tile => tile.Value.Planets.Where(x => !x.SpaceStation && x.Name != "").Select(x =>
                    new CataloguePlanet(x.Name, x.Traits, TileDetails.IsHome(tile.Key, tile.Value, factionHomes),
                        MecatolRexTiles.Contains(tile.Key))))
                .DistinctBy(x => x.Name).OrderBy(x => x.Name).ToList();
        }
    }
}

public sealed class CompanionCatalogueLoader(PlayClient plays, AgendaClient agendas, PublicObjectiveClient publicObjectives,
    SecretObjectiveClient secretObjectives, TileClient tiles, FactionClient factions)
{
    public async Task<CompanionCatalogue> LoadAsync(Guid playIdentifier)
    {
        var play = await plays.GetAsync(playIdentifier);
        var allAgendas = agendas.GetAsync();
        var allPublic = publicObjectives.GetAsync();
        var allSecret = secretObjectives.GetAsync();
        var details = tiles.GetDetailsAsync();
        var allFactions = factions.GetAsync();
        await Task.WhenAll(allAgendas, allPublic, allSecret, details, allFactions);

        var expansions = play.Expansions.Select(x => x.Identifier).ToList();
        return new CompanionCatalogue
        {
            Agendas = ExpansionRules.FindAvailable(await allAgendas, expansions).OrderBy(x => x.Name).ToList(),
            PublicObjectives = (await allPublic).Where(x => CompanionHelper.IsInGame(x.ExpansionIdentifier, play)).OrderBy(x => x.Name).ToList(),
            SecretObjectives = ExpansionRules.FindAvailable((await allSecret).ToList(), expansions).OrderBy(x => x.Name).ToList(),
            Planets = CompanionCatalogue.FindPlanets(play, await details,
                (await allFactions).Select(x => x.HomeTile).OfType<string>().ToHashSet())
        };
    }
}
