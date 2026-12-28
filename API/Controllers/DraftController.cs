using Hesketh.MecatolArchives.API.Auth;
using Hesketh.MecatolArchives.API.Data;
using Hesketh.MecatolArchives.API.Helpers;
using Hesketh.MecatolArchives.API.Mapping;
using Hesketh.MecatolArchives.DB;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using Microsoft.EntityFrameworkCore;

namespace Hesketh.MecatolArchives.API.Controllers;

/// <remarks>
/// Players do not log in, so anybody that has been given the identifier of a draft can see it and pick in it.
/// Only admins can list the drafts, as that gives away their identifiers.
/// </remarks>
[ApiController]
[Route("drafts")]
[Authorize(Policy = AuthPolicies.Admin)]
public sealed class DraftController : ControllerBase
{
    private const string MovedOn = "The draft has moved on since then";

    private static readonly Guid UnknownColour = Guid.Parse("CBDFDDA9-13BF-4A45-BE5D-0882F6DCBAD8");

    // The built-in draft plans that describe each kind of draft
    private static readonly Guid MiltyPlan = Guid.Parse("71fa3c86-d95b-4e02-a4c8-0b6d82e517f9");
    private static readonly Guid PremadePlan = Guid.Parse("c25b7e49-83a0-4716-9fde-14a9360cb85d");

    private readonly MecatolArchivesDbContext _db;

    public DraftController(MecatolArchivesDbContext db)
    {
        _db = db;
    }

    [HttpGet]
    public async Task<ActionResult<ICollection<Data.Draft>>> Get()
    {
        var identifiers = await _db.Drafts.OrderByDescending(x => x.UtcCreated).Select(x => x.Identifier).ToListAsync();

        var drafts = new List<Data.Draft>();
        foreach (var identifier in identifiers)
            if (await LoadAsync(identifier) is { } draft)
                drafts.Add(draft.ToTransfer());

        return drafts;
    }

    [HttpGet("{identifier}")]
    [AllowAnonymous]
    public async Task<ActionResult<Data.Draft>> Get(Guid identifier)
    {
        var draft = await LoadAsync(identifier);
        if (draft == null) return NotFound();

        var transfer = draft.ToTransfer();
        transfer.CompanionLink = await _db.Companions
            .Where(x => x.PlayIdentifier == draft.PlayIdentifier && x.ShownOnDraft)
            .Select(x => (Guid?)x.Link).FirstOrDefaultAsync();
        return transfer;
    }

    /// <returns>A number that is different after every change, to find out cheaply whether there has been one</returns>
    [HttpGet("{identifier}/revision")]
    [AllowAnonymous]
    public async Task<ActionResult<int>> GetRevision(Guid identifier)
    {
        var revision = await _db.Drafts.Where(x => x.Identifier == identifier)
            .Select(x => (int?)x.Revision).FirstOrDefaultAsync();
        return revision == null ? NotFound() : revision.Value;
    }

    [HttpPost]
    public async Task<ActionResult<Data.Draft>> Post(Data.Post.Draft model)
    {
        if (!Enum.IsDefined(model.Kind)) return BadRequest("There is no such kind of draft");

        var playerCount = model.PersonIdentifiers.Count;
        if (playerCount is < MapLayout.MinPlayers or > MapLayout.MaxPlayers)
            return BadRequest($"A draft needs {MapLayout.MinPlayers} to {MapLayout.MaxPlayers} players");
        if (model.PersonIdentifiers.Contains(Person.UnknownIdentifier))
            return BadRequest("Every player must be known");

        var people = await _db.People.Where(x => model.PersonIdentifiers.Contains(x.Identifier)).ToListAsync();
        if (people.Count != playerCount) return NotFound("People could not be located");

        var expansions = await _db.Expansions.Where(x => model.ExpansionIdentifiers.Contains(x.Identifier)).ToListAsync();
        if (expansions.Count != model.ExpansionIdentifiers.Count) return NotFound("Expansions could not be located");

        var factions = await _db.Factions.Where(x => model.FactionIdentifiers.Contains(x.Identifier)).ToListAsync();
        if (factions.Count != model.FactionIdentifiers.Count) return NotFound("Factions could not be located");
        if (factions.Count < playerCount) return BadRequest("There must be a faction for every player");
        if (factions.Any(x => x.Identifier == Faction.UnknownIdentifier
                              || !ExpansionRules.IsAvailable(x.Expansions.Select(y => y.Identifier).ToList(),
                                  model.ExpansionIdentifiers)))
            return BadRequest("Some of the factions cannot be used with the chosen expansions");

        var variants = await _db.Variants.Where(x => model.VariantIdentifiers.Contains(x.Identifier)).ToListAsync();
        if (variants.Count != model.VariantIdentifiers.Count) return NotFound("Variants could not be located");

        var houseRules = await _db.HouseRules.Where(x => model.HouseRuleIdentifiers.Contains(x.Identifier)).ToListAsync();
        if (houseRules.Count != model.HouseRuleIdentifiers.Count) return NotFound("House rules could not be located");

        var galacticEvents = await _db.GalacticEvents.Where(x => model.GalacticEventIdentifiers.Contains(x.Identifier)).ToListAsync();
        if (galacticEvents.Count != model.GalacticEventIdentifiers.Count) return NotFound("Galactic events could not be located");
        if (galacticEvents.Any(x => !x.Expansions.Any(y => model.ExpansionIdentifiers.Contains(y.Identifier))))
            return BadRequest("Some of the galactic events cannot be used with the chosen expansions");

        var entity = new DBM.Draft
        {
            // Knowing this is all that it takes to pick, so it must not be guessable from that of another draft
            Identifier = Guid.NewGuid(),
            Name = model.Name.Trim(),
            UtcCreated = DateTime.UtcNow,
            Kind = (int)model.Kind,
            Factions = factions,
            Expansions = expansions,
            PointGoal = model.PointGoal,
            RulesVersion = model.RulesVersion,
            Variants = variants,
            HouseRules = houseRules,
            GalacticEvents = galacticEvents
        };

        var tileExpansions = await _db.GetTileExpansionsAsync();
        if (model.Kind == DraftKind.Milty)
        {
            var available = (await _db.GetTileDetailsAsync())
                .Where(x => ExpansionRules.IsAvailable(tileExpansions.GetValueOrDefault(x.Key), model.ExpansionIdentifiers))
                .ToDictionary(x => x.Key, x => x.Value);
            if (SliceGenerator.FindShortage(playerCount, available) is { } shortage) return BadRequest(shortage);

            var slices = model.Slices.Select(x => x.ToList()).ToList();
            if (!SliceGenerator.IsValid(playerCount, slices, available))
                return BadRequest("The slices do not suit the players and expansions, so must be generated again");

            entity.Slices = string.Join(';', slices.Select(x => string.Join(' ', x)));
        }
        else
        {
            var map = await _db.Maps.FirstOrDefaultAsync(x => x.Identifier == model.MapIdentifier);
            if (map == null) return NotFound("The map could not be located");
            if (map.PlayerCount != playerCount) return BadRequest($"That map is for {map.PlayerCount} players");
            if (!ExpansionRules.IsAvailable(map.Tiles, tileExpansions, model.ExpansionIdentifiers))
                return BadRequest("That map has tiles from expansions that have not been chosen");

            entity.Map = await WithoutHomesAsync(map);
        }

        var order = people.ToArray();
        Random.Shared.Shuffle(order);
        entity.Players = order.Select((x, i) => new DBM.DraftPlayer { Order = i + 1, Person = x }).ToList();

        _db.Drafts.Add(entity);
        await _db.SaveChangesAsync();

        return entity.ToTransfer();
    }

    /// <summary>
    /// Takes the home systems off a map with a shape of its own, as nothing else about the draft tells which tiles they
    /// are. The standard layouts have known places for them.
    /// </summary>
    private async Task<string> WithoutHomesAsync(DBM.Map map)
    {
        var details = await _db.GetTileDetailsAsync();
        var factionHomes = (await _db.Factions.Where(x => x.HomeTile != null).Select(x => x.HomeTile!).ToListAsync()).ToHashSet();
        var layout = MapLayout.For(map.PlayerCount, MapString.Parse(map.Tiles) ?? [],
            x => TileDetails.IsHome(x, details.GetValueOrDefault(x), factionHomes));
        if (layout == MapLayout.For(map.PlayerCount)) return map.Tiles;

        var tiles = layout.ReadTiles(map.Tiles);
        foreach (var home in layout.Slots.Where(x => x.Kind == MapSlotKind.Home))
            tiles.Remove(home.Index);
        return layout.ToMapString(tiles);
    }

    /// <summary>
    /// Makes a pick for whoever's turn it is, along with any after it that leave no choice
    /// </summary>
    [HttpPost("{identifier}/picks")]
    [AllowAnonymous]
    public async Task<ActionResult<Data.Draft>> PostPick(Guid identifier, DraftPick pick)
    {
        var entity = await LoadAsync(identifier);
        if (entity == null) return NotFound();
        if (entity.ToTransfer().FindProblem(pick) is { } problem) return Conflict(problem);

        for (var next = pick; next != null; next = entity.ToTransfer().FindOnlyPick())
            entity.Picks.Add(ToEntity(next));

        return await TrySaveAsync(entity) ? entity.ToTransfer() : Conflict(MovedOn);
    }

    /// <summary>
    /// Takes back a pick, which must be the latest so that nothing that followed from it is left behind. If there was no
    /// choice but to make it, then so are those before it, back to the last one that was a choice.
    /// </summary>
    [HttpDelete("{identifier}/picks/{number:int}")]
    public async Task<IActionResult> DeletePick(Guid identifier, int number)
    {
        var entity = await LoadAsync(identifier);
        if (entity == null) return NotFound();
        if (entity.PlayIdentifier != null) return Conflict("The game has already been started");

        var undone = entity.ToTransfer().FindPicksToUndo();
        if (undone.Count == 0 || undone[0].Number != number) return Conflict(MovedOn);

        foreach (var pick in undone)
            entity.Picks.Remove(entity.Picks.First(x => x.Number == pick.Number));
        return await TrySaveAsync(entity) ? Ok() : Conflict(MovedOn);
    }

    /// <summary>
    /// Starts a game from a draft in which everything has been picked
    /// </summary>
    [HttpPost("{identifier}/start")]
    public async Task<ActionResult<Data.Play>> Start(Guid identifier)
    {
        var entity = await LoadAsync(identifier);
        if (entity == null) return NotFound();
        if (entity.PlayIdentifier != null) return Conflict("The game has already been started");

        var draft = entity.ToTransfer();
        if (!draft.IsFinished) return Conflict("Not everything has been picked");

        var plan = draft.Kind == DraftKind.Milty ? MiltyPlan : PremadePlan;
        var unknownColour = await _db.Colours.FirstOrDefaultAsync(x => x.Identifier == UnknownColour);
        var play = new DBM.Play
        {
            UtcDate = DateTime.UtcNow,
            Status = (int)PlayStatus.InProgress,
            Map = draft.BuildMap(),
            Expansions = entity.Expansions.ToList(),
            PointGoal = entity.PointGoal,
            RulesVersion = entity.RulesVersion,
            Variants = entity.Variants.ToList(),
            HouseRules = entity.HouseRules.ToList(),
            GalacticEvents = entity.GalacticEvents.ToList(),
            DraftPlan = await _db.DraftPlans.FirstOrDefaultAsync(x => x.Identifier == plan),
            Players = []
        };
        foreach (var player in entity.Players.OrderBy(x => x.Order))
        {
            var colour = player.Person.DefaultColour ?? unknownColour;
            if (colour == null) return Conflict($"{player.Person.Name} needs a default colour");

            var faction = draft.FactionOf(player.PersonIdentifier)!.Identifier;
            play.Players.Add(new DBM.Player
            {
                Play = play,
                Person = player.Person,
                Faction = entity.Factions.First(x => x.Identifier == faction),
                Colour = colour,
                DraftOrder = (uint)player.Order
            });
        }

        _db.Plays.Add(play);
        _db.Companions.Add(new DBM.Companion
        {
            Play = play,
            Link = Guid.NewGuid(),
            ControlLink = Guid.NewGuid(),
            Seats = entity.Players.Select(x => new DBM.CompanionSeat
            {
                Seat = draft.PickOf(x.PersonIdentifier, DraftCategory.Position)!.Value,
                SpeakerOrder = draft.PickOf(x.PersonIdentifier, DraftCategory.SpeakerOrder)!.Value,
                Person = x.Person
            }).ToList()
        });
        entity.Play = play;
        return await TrySaveAsync(entity) ? play.ToTransfer() : Conflict(MovedOn);
    }

    [HttpDelete("{identifier}")]
    public async Task<IActionResult> Delete(Guid identifier)
    {
        var entity = await LoadAsync(identifier);
        if (entity == null) return NotFound();

        _db.Drafts.Remove(entity);
        await _db.SaveChangesAsync();

        return Ok();
    }

    private static DBM.DraftPick ToEntity(DraftPick pick)
    {
        var faction = pick.Category == DraftCategory.Faction;
        return new DBM.DraftPick
        {
            Number = pick.Number,
            Category = (int)pick.Category,
            Value = faction ? 0 : pick.Value,
            FactionIdentifier = faction ? pick.FactionIdentifier : null
        };
    }

    /// <returns>False if somebody else changed the draft at the same time, in which case nothing is saved</returns>
    private async Task<bool> TrySaveAsync(DBM.Draft entity)
    {
        entity.Revision++;
        try
        {
            await _db.SaveChangesAsync();
            return true;
        }
        catch (DbUpdateException) when (HasChanged(entity))
        {
            return false;
        }
    }

    private bool HasChanged(DBM.Draft entity)
    {
        var known = _db.Entry(entity).Property(x => x.Revision).OriginalValue;
        return !_db.Drafts.AsNoTracking().Any(x => x.Identifier == entity.Identifier && x.Revision == known);
    }

    private async Task<DBM.Draft?> LoadAsync(Guid identifier)
    {
        var draft = await _db.Drafts.FirstOrDefaultAsync(x => x.Identifier == identifier);
        if (draft == null) return null;

        // One at a time, as together they would give a row for every combination
        var entry = _db.Entry(draft);
        await entry.Collection(x => x.Players).Query()
            .Include(x => x.Person).ThenInclude(x => x.DefaultColour).LoadAsync();
        await entry.Collection(x => x.Picks).LoadAsync();
        await entry.Collection(x => x.Factions).LoadAsync();
        await entry.Collection(x => x.Expansions).LoadAsync();
        await entry.Collection(x => x.Variants).LoadAsync();
        await entry.Collection(x => x.HouseRules).LoadAsync();
        await entry.Collection(x => x.GalacticEvents).LoadAsync();
        return draft;
    }
}
