using System.Text.Json.Serialization;

namespace Hesketh.MecatolArchives.API.Data;

[JsonConverter(typeof(JsonStringEnumConverter<DraftKind>))]
public enum DraftKind
{
    /// <summary>The map is already made, and players choose where on it to be</summary>
    Premade,

    /// <summary>Players also choose the slice of the map that is put in front of them</summary>
    Milty
}

[JsonConverter(typeof(JsonStringEnumConverter<DraftCategory>))]
public enum DraftCategory
{
    Slice,
    Position,
    Faction,
    SpeakerOrder
}

/// <param name="Number">The first pick of the draft is 1</param>
/// <param name="Value">
/// The number of the slice, position or place in the speaker order, all from 1. Not used for factions.
/// </param>
public sealed record DraftPick(int Number, Guid PersonIdentifier, DraftCategory Category, int Value,
    Guid? FactionIdentifier);

/// <summary>
/// Players taking turns to choose what they will have in a game
/// </summary>
public sealed class Draft : IEntity
{
    public const int MaxNameLength = 100;

    public string Name { get; set; } = null!;
    public DateTime UtcCreated { get; set; }
    public DraftKind Kind { get; set; }

    /// <summary>
    /// The map string of a premade map, as it was when the draft was made
    /// </summary>
    public string? Map { get; set; }

    /// <summary>
    /// The tiles of each slice of a Milty draft
    /// </summary>
    public IReadOnlyList<IReadOnlyList<string>> Slices { get; set; } = [];

    /// <summary>
    /// In the order that they pick in the first round
    /// </summary>
    public IReadOnlyList<Person> Players { get; set; } = [];

    public ICollection<Faction> Factions { get; set; } = [];
    public ICollection<Guid> ExpansionIdentifiers { get; set; } = [];

    // For the game that is made from the draft
    public uint PointGoal { get; set; } = 10;
    public double RulesVersion { get; set; } = 1.0;
    public ICollection<Variant> Variants { get; set; } = [];
    public ICollection<HouseRule> HouseRules { get; set; } = [];
    public ICollection<GalacticEvent> GalacticEvents { get; set; } = [];

    /// <summary>
    /// In the order that they were made
    /// </summary>
    public IReadOnlyList<DraftPick> Picks { get; set; } = [];

    /// <summary>
    /// Different after every change
    /// </summary>
    public int Revision { get; set; }

    /// <summary>
    /// The game that was made from the draft
    /// </summary>
    public Guid? PlayIdentifier { get; set; }

    /// <summary>
    /// Leads to the companion of the game, unless an admin has hidden it
    /// </summary>
    public Guid? CompanionLink { get; set; }

    public Guid Identifier { get; set; }

    [JsonIgnore]
    public IReadOnlyList<DraftCategory> Categories => Kind == DraftKind.Milty
        ? [DraftCategory.Slice, DraftCategory.Position, DraftCategory.Faction, DraftCategory.SpeakerOrder]
        : [DraftCategory.Position, DraftCategory.Faction, DraftCategory.SpeakerOrder];

    [JsonIgnore] public int TotalPicks => Players.Count * Categories.Count;
    [JsonIgnore] public bool IsFinished => Picks.Count >= TotalPicks;

    /// <summary>
    /// Whose turn it is, or null when everything has been picked
    /// </summary>
    [JsonIgnore] public Person? CurrentPlayer => IsFinished ? null : PlayerAt(Picks.Count + 1);

    /// <returns>Who makes a pick, with the order turning around at the end of each round</returns>
    public Person PlayerAt(int number)
    {
        var (round, place) = Math.DivRem(number - 1, Players.Count);
        return Players[round % 2 == 0 ? place : Players.Count - 1 - place];
    }

    public DraftPick? PickOf(Guid personIdentifier, DraftCategory category)
    {
        return Picks.FirstOrDefault(x => x.PersonIdentifier == personIdentifier && x.Category == category);
    }

    public Faction? FactionOf(Guid personIdentifier)
    {
        var pick = PickOf(personIdentifier, DraftCategory.Faction);
        return pick == null ? null : Factions.FirstOrDefault(x => x.Identifier == pick.FactionIdentifier);
    }

    /// <returns>Who has picked something, or null if it can still be picked</returns>
    public Person? TakenBy(DraftCategory category, int value)
    {
        return Player(Picks.FirstOrDefault(x => x.Category == category && x.Value == value));
    }

    /// <returns>Who has picked a faction, or null if it can still be picked</returns>
    public Person? TakenBy(Faction faction)
    {
        return Player(Picks.FirstOrDefault(x =>
            x.Category == DraftCategory.Faction && x.FactionIdentifier == faction.Identifier));
    }

    private Person? Player(DraftPick? pick)
    {
        return pick == null ? null : Players.FirstOrDefault(x => x.Identifier == pick.PersonIdentifier);
    }

    /// <returns>How many there are to pick from, other than for factions</returns>
    public int CountOf(DraftCategory category)
    {
        return category == DraftCategory.Slice ? Slices.Count : Players.Count;
    }

    /// <returns>Why a pick cannot be made, or null if it can</returns>
    public string? FindProblem(DraftPick pick)
    {
        if (PlayIdentifier != null) return "The game has already been started";
        if (CurrentPlayer == null) return "Everything has been picked";
        if (pick.Number != Picks.Count + 1) return "The draft has moved on since then";
        if (pick.PersonIdentifier != CurrentPlayer.Identifier) return $"It is the turn of {CurrentPlayer.Name}";
        if (!Categories.Contains(pick.Category)) return "That is not part of this draft";
        if (PickOf(pick.PersonIdentifier, pick.Category) != null)
            return $"{CurrentPlayer.Name} has already picked one of those";

        if (pick.Category == DraftCategory.Faction)
        {
            var faction = Factions.FirstOrDefault(x => x.Identifier == pick.FactionIdentifier);
            if (faction == null) return "That faction is not part of this draft";
            return TakenBy(faction) == null ? null : "That faction has already been picked";
        }

        if (pick.Value < 1 || pick.Value > CountOf(pick.Category)) return "There is no such choice";
        return TakenBy(pick.Category, pick.Value) == null ? null : "That has already been picked";
    }

    /// <returns>The pick that whoever's turn it is has to make, or null if they have a choice</returns>
    public DraftPick? FindOnlyPick()
    {
        if (CurrentPlayer is not { } player) return null;

        var number = Picks.Count + 1;
        var possible = Categories.SelectMany(category => category == DraftCategory.Faction
                ? Factions.Select(x => new DraftPick(number, player.Identifier, category, 0, x.Identifier))
                : Enumerable.Range(1, CountOf(category)).Select(x => new DraftPick(number, player.Identifier, category, x, null)))
            .Where(x => FindProblem(x) == null).Take(2).ToList();
        return possible.Count == 1 ? possible[0] : null;
    }

    /// <summary>
    /// The latest pick, and those before it back to the last one that was a choice. Without those, the draft would be
    /// left waiting for a pick that is otherwise made by itself.
    /// </summary>
    /// <returns>The latest first, or nothing if there are no picks</returns>
    public IReadOnlyList<DraftPick> FindPicksToUndo()
    {
        var undone = new List<DraftPick>();
        var before = (Draft)MemberwiseClone();
        while (before.Picks.Count > 0 && (undone.Count == 0 || before.FindOnlyPick() != null))
        {
            undone.Add(before.Picks[^1]);
            before.Picks = before.Picks.SkipLast(1).ToList();
        }

        return undone;
    }

    /// <summary>
    /// Where the home system of each position is in the map string, in the order of the positions
    /// </summary>
    [JsonIgnore]
    public IReadOnlyList<int> Homes => Kind == DraftKind.Milty
        ? MiltyLayout.For(Players.Count).Positions.Select(x => x.Home).ToList()
        : PremadeLayout.Slots.Where(x => x.Kind == MapSlotKind.Home).Select(x => x.Index).ToList();

    // Any home systems on a map with a shape of its own were taken off when the draft was made
    private MapLayout PremadeLayout => MapLayout.For(Players.Count, MapString.Parse(Map) ?? [], _ => false);

    /// <returns>The map string with everything that has been picked so far in place</returns>
    public string BuildMap()
    {
        var homes = Homes;
        var milty = Kind == DraftKind.Milty ? MiltyLayout.For(Players.Count) : null;
        var layout = milty == null ? PremadeLayout : null;
        var tiles = layout?.ReadTiles(Map) ?? [];

        // A premade map may come with home systems, but those are up to the draft
        foreach (var home in homes)
            tiles.Remove(home);

        foreach (var player in Players)
        {
            if (PickOf(player.Identifier, DraftCategory.Position) is not { } position) continue;

            if (FactionOf(player.Identifier)?.HomeTile is { } homeTile)
                tiles[homes[position.Value - 1]] = homeTile;

            if (milty == null || PickOf(player.Identifier, DraftCategory.Slice) is not { } slice) continue;
            foreach (var (index, number) in milty.Positions[position.Value - 1].Systems.Zip(Slices[slice.Value - 1]))
                tiles[index] = number;
        }

        return milty?.ToMapString(tiles) ?? layout!.ToMapString(tiles);
    }
}
