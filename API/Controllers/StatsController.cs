using Hesketh.MecatolArchives.API.Data;
using Hesketh.MecatolArchives.DB;
using Microsoft.AspNetCore.Mvc;
using Microsoft.EntityFrameworkCore;

namespace Hesketh.MecatolArchives.API.Controllers;

[ApiController]
[Route("stats")]
public sealed class StatsController : ControllerBase
{
    private readonly MecatolArchivesDbContext _db;

    public StatsController(MecatolArchivesDbContext db)
    {
        _db = db;
    }

    [HttpGet("factions/person={personIdentifier}")]
    public ActionResult<Statistics> GetPlayersFactions(Guid personIdentifier)
    {
        var overall = new Statistics();

        var statsLookup = new Dictionary<Guid, Statistic>();
        foreach (var faction in _db.Factions.Where(x => !x.HideFromStatistics))
        {
            statsLookup[faction.Identifier] = new Statistic(faction.Name, faction.Identifier);
        }

        foreach (var play in _db.Plays.Include(x => x.Players)
                     .ThenInclude(x => x.Faction)
                     .Include(x => x.Players).ThenInclude(x => x.Person)
                     .Where(x => x.Players.Any(y => y.Winner)))
        {
            foreach (var player in play.Players.Where(x => x.Person.Identifier == personIdentifier))
            {
                if (statsLookup.TryGetValue(player.Faction.Identifier, out var stats))
                {
                    AddResult(stats, play, player);
                }
            }
        }

        foreach (var (id, stat) in statsLookup)
        {
            overall.AddStatistic(stat);
        }

        return Ok(overall);
    }

    [HttpGet("factions")]
    public ActionResult<Statistics> GetFactionStats([FromQuery] PlayFilter filter)
    {
        var overall = new Statistics();

        var statsLookup = new Dictionary<Guid, Statistic>();
        foreach (var faction in _db.Factions.Where(x => !x.HideFromStatistics))
        {
            statsLookup[faction.Identifier] = new Statistic(faction.Name, faction.Identifier);
        }

        foreach (var play in GetFinishedPlays(filter).Include(x => x.Players)
                     .ThenInclude(x => x.Faction))
        {
            foreach (var player in play.Players)
            {
                if (statsLookup.TryGetValue(player.Faction.Identifier, out var stats))
                {
                    AddResult(stats, play, player);
                }
            }
        }

        foreach (var (id, stat) in statsLookup)
        {
            overall.AddStatistic(stat);
        }

        return Ok(overall);
    }

    [HttpGet("people")]
    public ActionResult<Statistics> GetPeopleStats([FromQuery] PlayFilter filter)
    {
        var overall = new Statistics();

        var statsLookup = new Dictionary<Guid, Statistic>();
        foreach (var play in GetFinishedPlays(filter).Include(x => x.Players)
                     .ThenInclude(x => x.Person))
        {
            foreach (var player in play.Players.Where(x => !x.Person.HideFromStatistics))
            {
                if (!statsLookup.TryGetValue(player.Person.Identifier, out var stats))
                {
                    stats = new Statistic(player.Person.Name, player.Person.Identifier);
                    statsLookup[player.Person.Identifier] = stats;
                }

                AddResult(stats, play, player);
            }
        }

        foreach (var (id, stat) in statsLookup)
        {
            overall.AddStatistic(stat);
        }

        return Ok(overall);
    }

    [HttpGet("people/faction={factionIdentifier}")]
    public ActionResult<Statistics> GetFactionPeopleStats(Guid factionIdentifier)
    {
        var overall = new Statistics();
        var hiddenPeople = _db.People.Where(x => x.HideFromStatistics).Select(x => x.Identifier).ToHashSet();

        var statsLookup = new Dictionary<Guid, Statistic>();
        foreach (var play in _db.Plays.Include(x => x.Players)
                     .ThenInclude(x => x.Person)
                     .Include(x => x.Players).ThenInclude(x => x.Faction)
                     .Where(x => x.Players.Any(y => y.Winner)))
        {
            foreach (var player in play.Players.Where(x => x.Faction.Identifier == factionIdentifier))
            {
                if (!statsLookup.TryGetValue(player.Person.Identifier, out var stats))
                {
                    stats = new Statistic(player.Person.Name, player.Person.Identifier);
                    statsLookup[player.Person.Identifier] = stats;
                }

                AddResult(stats, play, player);
            }
        }

        // Hidden people still count towards the faction, which keeps its totals the same as in the list of factions
        foreach (var (id, stat) in statsLookup)
        {
            if (hiddenPeople.Contains(id))
                overall.AddToOverall(stat);
            else
                overall.AddStatistic(stat);
        }

        return Ok(overall);
    }

    /// <summary>
    /// The numbers of players that there are games for, so that only those are offered as a filter
    /// </summary>
    [HttpGet("player-counts")]
    public async Task<ActionResult<int[]>> GetPlayerCounts()
    {
        return Ok(await GetFinishedPlays(new PlayFilter())
            .Select(x => x.Players.Count).Distinct().OrderBy(x => x).ToArrayAsync());
    }

    private IQueryable<DBM.Play> GetFinishedPlays(PlayFilter filter)
    {
        var plays = _db.Plays.Where(x => x.Players.Any(y => y.Winner));

        if (filter.PlayerCounts.Length > 0)
            plays = plays.Where(x => filter.PlayerCounts.Contains(x.Players.Count));

        foreach (var person in filter.WithPeople)
            plays = plays.Where(x => x.Players.Any(y => y.Person.Identifier == person));

        if (filter.WithoutPeople.Length > 0)
            plays = plays.Where(x => !x.Players.Any(y => filter.WithoutPeople.Contains(y.Person.Identifier)));

        foreach (var expansion in filter.WithExpansions)
            plays = plays.Where(x => x.Expansions.Any(y => y.Identifier == expansion));

        if (filter.WithoutExpansions.Length > 0)
            plays = plays.Where(x => !x.Expansions.Any(y => filter.WithoutExpansions.Contains(y.Identifier)));

        return plays;
    }

    private static void AddResult(Statistic stats, DBM.Play play, DBM.Player player)
    {
        stats.Plays += 1;

        if (player.Winner)
            stats.Wins += 1;

        // Legacy games have no victory points recorded, so they don't count towards the point percentage
        if (play.PointGoal == 0 || play.Players.All(x => x.Points == 0))
            return;

        stats.ScoredPlays += 1;

        // Eliminated players finish without any points
        if (!player.Eliminated)
            stats.PointPercentSum += (double)player.Points / play.PointGoal;
    }
}