using Hesketh.MecatolArchives.API.Auth;
using Hesketh.MecatolArchives.API.Helpers;
using Hesketh.MecatolArchives.API.Mapping;
using Hesketh.MecatolArchives.DB;
using Hesketh.MecatolArchives.DB.Models;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using Microsoft.EntityFrameworkCore;

namespace Hesketh.MecatolArchives.API.Controllers;

[ApiController]
[Route("plays")]
[Authorize(Policy = AuthPolicies.Admin)]
public sealed class PlayController : ControllerBase
{
    private const string MovedOn = "The game has moved on since then";

    private readonly MecatolArchivesDbContext _db;
    private readonly CrudControllerHelper<Play, Data.Play, Data.Put.Play, Data.Post.Play> _crud;

    public PlayController(MecatolArchivesDbContext db)
    {
        _db = db;
        _crud = new CrudControllerHelper<Play, Data.Play, Data.Put.Play, Data.Post.Play>(db,
            EntityMapper.ToTransfer, EntityMapper.ToEntity, EntityMapper.ApplyTo);
    }

    [HttpGet("{identifier}")]
    [AllowAnonymous]
    public async Task<ActionResult<Data.Play>> Get(Guid identifier)
    {
        var res = await _db.Set<Play>()
            .Include(x => x.Players).ThenInclude(x => x.Person)
            .Include(x => x.Players).ThenInclude(x => x.Faction)
            .Include(x => x.Players).ThenInclude(x => x.Colour)
            .Include(x => x.Variants)
            .Include(x => x.HouseRules)
            .Include(x => x.GalacticEvents)
            .Include(x => x.DraftPlan)
            .Include(x => x.Expansions)
            .FirstOrDefaultAsync(x => x.Identifier == identifier);
        if (res == null)
            return NotFound();

        return Ok(res.ToTransfer());
    }

    [HttpGet]
    [AllowAnonymous]
    public async Task<ActionResult<ICollection<Data.Play>>> Get([FromQuery] Data.PlayFilter filter)
    {
        var res = await _db.Set<Play>()
            .Matching(filter)
            .OrderByDescending(x => x.UtcDate)
            .Include(x => x.Players).ThenInclude(x => x.Person)
            .Include(x => x.Players).ThenInclude(x => x.Faction)
            .Include(x => x.Players).ThenInclude(x => x.Colour)
            .Include(x => x.Variants)
            .Include(x => x.HouseRules)
            .Include(x => x.GalacticEvents)
            .Include(x => x.DraftPlan)
            .Include(x => x.Expansions)
            .ToListAsync();
        var mapped = res.Select(x => x.ToTransfer()).ToList();
        return Ok(mapped);
    }
    
    [HttpGet("person={personIdentifier}")]
    [AllowAnonymous]
    public async Task<ActionResult<ICollection<Data.Play>>> GetWithPlayer(Guid personIdentifier)
    {
        var res = await _db.Set<Play>()
            .OrderByDescending(x => x.UtcDate)
            .Include(x => x.Players).ThenInclude(x => x.Person)
            .Include(x => x.Players).ThenInclude(x => x.Faction)
            .Include(x => x.Players).ThenInclude(x => x.Colour)
            .Include(x => x.Variants)
            .Include(x => x.HouseRules)
            .Include(x => x.GalacticEvents)
            .Include(x => x.DraftPlan)
            .Include(x => x.Expansions)
            .Where(x => x.Players.Any(y => y.Person.Identifier == personIdentifier))
            .ToListAsync();
        var mapped = res.Select(x => x.ToTransfer()).ToList();
        return Ok(mapped);
    }
    
    [HttpGet("faction={factionIdentifier}")]
    [AllowAnonymous]
    public async Task<ActionResult<ICollection<Data.Play>>> GetWithFaction(Guid factionIdentifier)
    {
        var res = await _db.Set<Play>()
            .OrderByDescending(x => x.UtcDate)
            .Include(x => x.Players).ThenInclude(x => x.Person)
            .Include(x => x.Players).ThenInclude(x => x.Faction)
            .Include(x => x.Players).ThenInclude(x => x.Colour)
            .Include(x => x.Variants)
            .Include(x => x.HouseRules)
            .Include(x => x.GalacticEvents)
            .Include(x => x.DraftPlan)
            .Include(x => x.Expansions)
            .Where(x => x.Players.Any(y => y.Faction.Identifier == factionIdentifier))
            .ToListAsync();
        var mapped = res.Select(x => x.ToTransfer()).ToList();
        return Ok(mapped);
    }

    [HttpPost]
    public async Task<ActionResult<Data.Play>> Post(Data.Post.Play model)
    {
        var entity = model.ToEntity();

        entity.Variants = await _db.Variants.Where(x => model.VariantIdentifiers.Contains(x.Identifier)).ToListAsync();
        if (entity.Variants.Count != model.VariantIdentifiers.Count)
            return NotFound("Variants could not be located");

        entity.HouseRules = await _db.HouseRules.Where(x => model.HouseRuleIdentifiers.Contains(x.Identifier)).ToListAsync();
        if (entity.HouseRules.Count != model.HouseRuleIdentifiers.Count)
            return NotFound("House rules could not be located");

        entity.GalacticEvents = await _db.GalacticEvents.Where(x => model.GalacticEventIdentifiers.Contains(x.Identifier)).ToListAsync();
        if (entity.GalacticEvents.Count != model.GalacticEventIdentifiers.Count)
            return NotFound("Galactic events could not be located");

        entity.DraftPlan = await _db.DraftPlans.FirstOrDefaultAsync(x => x.Identifier == model.DraftPlanIdentifier);
        if (entity.DraftPlan == null && model.DraftPlanIdentifier != null)
            return NotFound("Draft plan could not be located");

        entity.Expansions = await _db.Expansions.Where(x => model.ExpansionIdentifiers.Contains(x.Identifier)).ToListAsync();
        if (entity.Expansions.Count != model.ExpansionIdentifiers.Count)
            return NotFound("Expansions could not be located");

        entity.Players = new List<Player>();
        foreach (var playerPost in model.Players)
        {
            var playerEntity = playerPost.ToEntity();
            
            var person = await _db.People.FirstOrDefaultAsync(x => x.Identifier == playerPost.PersonIdentifier);
            if (person == null)
                return NotFound($"Player person could not be found");

            var faction = await _db.Factions.FirstOrDefaultAsync(x => x.Identifier == playerPost.FactionIdentifier);
            if (faction == null)
                return NotFound($"Player faction could not be found");

            var colour = await _db.Colours.FirstOrDefaultAsync(x => x.Identifier == playerPost.ColourIdentifier);
            if (colour == null)
                return NotFound($"Player colour could not be found");

            playerEntity.Person = person;
            playerEntity.Faction = faction;
            playerEntity.Colour = colour;

            entity.Players.Add(playerEntity);
            playerEntity.Play = entity;
            await _db.Set<Player>().AddAsync(playerEntity);
        }

        await _db.Set<Play>().AddAsync(entity);
        await _db.SaveChangesAsync();

        var mapped = entity.ToTransfer();
        return Ok(mapped);
    }

    [HttpPut]
    public async Task<ActionResult<Data.Play>> Put(Data.Put.Play model)
    {
        var existingEntity = await _db.Set<Play>()
            .Include(x => x.Players).ThenInclude(x => x.Person)
            .Include(x => x.Players).ThenInclude(x => x.Faction)
            .Include(x => x.Players).ThenInclude(x => x.Colour)
            .Include(x => x.Variants)
            .Include(x => x.HouseRules)
            .Include(x => x.GalacticEvents)
            .Include(x => x.DraftPlan)
            .Include(x => x.Expansions)
            .FirstOrDefaultAsync(x => x.Identifier == model.Identifier);
        if (existingEntity == null)
            return NotFound("Play could not be located");

        var entity = existingEntity;
        model.ApplyTo(entity);

        entity.Variants = await _db.Variants.Where(x => model.VariantIdentifiers.Contains(x.Identifier)).ToListAsync();
        if (entity.Variants.Count != model.VariantIdentifiers.Count)
            return NotFound("Variants could not be located");

        entity.HouseRules = await _db.HouseRules.Where(x => model.HouseRuleIdentifiers.Contains(x.Identifier)).ToListAsync();
        if (entity.HouseRules.Count != model.HouseRuleIdentifiers.Count)
            return NotFound("House rules could not be located");

        entity.GalacticEvents = await _db.GalacticEvents.Where(x => model.GalacticEventIdentifiers.Contains(x.Identifier)).ToListAsync();
        if (entity.GalacticEvents.Count != model.GalacticEventIdentifiers.Count)
            return NotFound("Galactic events could not be located");

        entity.DraftPlan = await _db.DraftPlans.FirstOrDefaultAsync(x => x.Identifier == model.DraftPlanIdentifier);
        if (entity.DraftPlan == null && model.DraftPlanIdentifier != null)
            return NotFound("Draft plan could not be located");

        entity.Expansions = await _db.Expansions.Where(x => model.ExpansionIdentifiers.Contains(x.Identifier)).ToListAsync();
        if (entity.Expansions.Count != model.ExpansionIdentifiers.Count)
            return NotFound("Expansions could not be located");

        if (entity.Status == (int)Data.PlayStatus.InProgress)
        {
            // The companion keeps track of everything else about the players until the game is finished
            foreach (var player in entity.Players)
            {
                var colour = model.Players.FirstOrDefault(x => x.PersonIdentifier == player.Person.Identifier)?.ColourIdentifier;
                if (colour == null || colour == player.Colour.Identifier) continue;

                var found = await _db.Colours.FirstOrDefaultAsync(x => x.Identifier == colour);
                if (found == null) return NotFound("Player colour could not be found");
                player.Colour = found;
            }

            return await TrySaveAsync(entity) ? Ok(entity.ToTransfer()) : Conflict(MovedOn);
        }

        entity.Players.Clear();
        foreach (var playerPost in model.Players)
        {
            var playerEntity = playerPost.ToEntity();

            var person = await _db.People.FirstOrDefaultAsync(x => x.Identifier == playerPost.PersonIdentifier);
            if (person == null)
                return NotFound($"Player person could not be found");

            var faction = await _db.Factions.FirstOrDefaultAsync(x => x.Identifier == playerPost.FactionIdentifier);
            if (faction == null)
                return NotFound($"Player faction could not be found");

            var colour = await _db.Colours.FirstOrDefaultAsync(x => x.Identifier == playerPost.ColourIdentifier);
            if (colour == null)
                return NotFound($"Player colour could not be found");

            playerEntity.Person = person;
            playerEntity.Faction = faction;
            playerEntity.Colour = colour;

            entity.Players.Add(playerEntity);
            playerEntity.Play = entity;
            await _db.Players.AddAsync(playerEntity);
        }
        
        await _db.SaveChangesAsync();

        var mapped = entity.ToTransfer();
        return Ok(mapped);
    }

    /// <summary>
    /// Records who won a game that is in progress, after which it counts towards statistics
    /// </summary>
    [HttpPost("{identifier}/finish")]
    public async Task<IActionResult> Finish(Guid identifier, Data.Post.FinishPlay model)
    {
        var play = await LoadWithPlayersAsync(identifier);
        if (play == null) return NotFound();
        if (play.Status != (int)Data.PlayStatus.InProgress) return Conflict("The game is not in progress");
        if (model.WinnerIdentifiers.Count == 0) return BadRequest("Somebody must have won");
        if (model.WinnerIdentifiers.Any(x => play.Players.All(y => y.Person.Identifier != x)))
            return BadRequest("The winner must be one of the players");

        foreach (var player in play.Players)
            player.Winner = model.WinnerIdentifiers.Contains(player.Person.Identifier);
        play.Status = (int)Data.PlayStatus.Finished;
        return await TrySaveAsync(play) ? Ok() : Conflict(MovedOn);
    }

    /// <summary>
    /// Stops a game that is in progress without a result
    /// </summary>
    [HttpPost("{identifier}/abandon")]
    public async Task<IActionResult> Abandon(Guid identifier)
    {
        var play = await LoadWithPlayersAsync(identifier);
        if (play == null) return NotFound();
        if (play.Status != (int)Data.PlayStatus.InProgress) return Conflict("The game is not in progress");

        play.Status = (int)Data.PlayStatus.Abandoned;
        return await TrySaveAsync(play) ? Ok() : Conflict(MovedOn);
    }

    /// <summary>
    /// Carries on with a game that was finished or abandoned by mistake
    /// </summary>
    [HttpPost("{identifier}/reopen")]
    public async Task<IActionResult> Reopen(Guid identifier)
    {
        var play = await LoadWithPlayersAsync(identifier);
        if (play == null) return NotFound();
        if (play.Status == (int)Data.PlayStatus.InProgress) return Conflict("The game is already in progress");

        var companion = await _db.Companions.Include(x => x.Seats).Include(x => x.Events)
            .AsSplitQuery().FirstOrDefaultAsync(x => x.PlayIdentifier == identifier);
        if (companion == null) return Conflict("Only games that came from a draft can be in progress");
        if (!companion.Seats.Select(x => x.PersonIdentifier).ToHashSet()
                .SetEquals(play.Players.Select(x => x.Person.Identifier)))
            return Conflict("The players have been changed since the game was in progress");

        foreach (var player in play.Players)
            player.Winner = false;
        // They may have been changed by hand since
        companion.ApplyToPlay();
        PauseAtLastEvent(companion);
        play.Status = (int)Data.PlayStatus.InProgress;
        return await TrySaveAsync(play) ? Ok() : Conflict(MovedOn);
    }

    /// <summary>
    /// Leaves a game that is reopened paused, so that the time since it was finished does not count
    /// </summary>
    private static void PauseAtLastEvent(Companion companion)
    {
        if (!companion.ToTransfer().Replay().IsRunning) return;

        var last = companion.Events.MaxBy(x => x.Number)!;
        companion.Events.Add(new CompanionEvent
        {
            Number = last.Number + 1,
            UtcTime = last.UtcTime,
            Kind = (int)Data.CompanionEventKind.PauseGame
        });
    }

    /// <summary>
    /// Saves a change to a game that has a companion, which is told about it
    /// </summary>
    /// <returns>False if the companion was changed at the same time, in which case nothing is saved</returns>
    private async Task<bool> TrySaveAsync(Play play)
    {
        var companion = await _db.Companions.FirstOrDefaultAsync(x => x.PlayIdentifier == play.Identifier);
        if (companion != null) companion.Revision++;
        try
        {
            await _db.SaveChangesAsync();
            return true;
        }
        catch (DbUpdateConcurrencyException)
        {
            return false;
        }
    }

    private Task<Play?> LoadWithPlayersAsync(Guid identifier)
    {
        return _db.Plays
            .Include(x => x.Players).ThenInclude(x => x.Person)
            .Include(x => x.Players).ThenInclude(x => x.Faction)
            .Include(x => x.Players).ThenInclude(x => x.Colour)
            .FirstOrDefaultAsync(x => x.Identifier == identifier);
    }

    [HttpDelete("{identifier}")]
    public async Task<IActionResult> Delete(Guid identifier)
    {
        return await _crud.DeleteAsync(identifier);
    }
}