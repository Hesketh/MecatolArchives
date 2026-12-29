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
/// Players do not log in, so anybody that has been given the link of a companion can do what the player whose turn it is
/// can. The control link lets anything be changed, without having to stay logged in for a whole game. Anybody at all can
/// see a companion by its game, so that must never give away either link.
/// </remarks>
[ApiController]
[Authorize(Policy = AuthPolicies.Admin)]
public sealed class CompanionController : ControllerBase
{
    private const string MovedOn = "The game has moved on since then";

    // More than there can be players
    private const int MaxAttempts = 10;

    private readonly MecatolArchivesDbContext _db;

    public CompanionController(MecatolArchivesDbContext db)
    {
        _db = db;
    }

    [HttpGet("companions/{link}")]
    [AllowAnonymous]
    public async Task<ActionResult<Data.Companion>> Get(Guid link)
    {
        var companion = await LoadAsync(link);
        if (companion == null) return NotFound();

        return ToTransfer(companion, link);
    }

    /// <returns>A number that is different after every change, to find out cheaply whether there has been one</returns>
    [HttpGet("companions/{link}/revision")]
    [AllowAnonymous]
    public async Task<ActionResult<int>> GetRevision(Guid link)
    {
        var revision = await _db.Companions.Where(x => x.Link == link || x.ControlLink == link)
            .Select(x => (int?)x.Revision).FirstOrDefaultAsync();
        return revision == null ? NotFound() : revision.Value;
    }

    [HttpPost("companions/{link}/events")]
    [AllowAnonymous]
    public async Task<ActionResult<Data.Companion>> PostEvent(Guid link, CompanionEvent next)
    {
        for (var attempt = 1;; attempt++)
        {
            var entity = await LoadAsync(link);
            if (entity == null) return NotFound();

            var companion = entity.ToTransfer();
            var described = await DescribeAsync(companion, companion.MoveAfterFollowers(next));
            if (companion.FindProblem(described) is { } problem) return Conflict(problem);
            if (link != entity.ControlLink && companion.FindPlayerProblem(described) is { } playerProblem)
                return Conflict(playerProblem);

            entity.Events.Add(ToEntity(described));
            entity.ApplyToPlay();
            if (await TrySaveAsync(entity)) return ToTransfer(entity, link);

            // It may still be possible after what somebody else did at the same time, which has to be loaded again
            if (attempt == MaxAttempts) return Conflict(MovedOn);
            _db.ChangeTracker.Clear();
        }
    }

    /// <summary>
    /// Takes back an event, which must be the latest so that nothing that followed from it is left behind. Any pauses
    /// since then are kept.
    /// </summary>
    [HttpDelete("companions/{link}/events/{number:int}")]
    [AllowAnonymous]
    public async Task<IActionResult> DeleteEvent(Guid link, int number)
    {
        var entity = await LoadAsync(link);
        if (entity == null) return NotFound();
        if (entity.Play.Status != (int)PlayStatus.InProgress) return Conflict("The game is not in progress");

        var companion = entity.ToTransfer();
        if (companion.FindLastToUndo()?.Number != number) return Conflict(MovedOn);
        if (link != entity.ControlLink && companion.FindWhoCanUndo() == null)
            return Conflict("Only whoever controls the game can undo that");

        TakeBack(entity, number);
        entity.ApplyToPlay();
        return await TrySaveAsync(entity) ? Ok() : Conflict(MovedOn);
    }

    /// <summary>
    /// What has happened in a game, without the link that lets it be changed
    /// </summary>
    [HttpGet("plays/{identifier}/companion")]
    [AllowAnonymous]
    public async Task<ActionResult<Data.Companion>> GetByPlay(Guid identifier)
    {
        var link = await _db.Companions.Where(x => x.PlayIdentifier == identifier)
            .Select(x => (Guid?)x.Link).FirstOrDefaultAsync();
        // By the link for players, as the control link would give that one away
        return link == null ? NotFound() : await Get(link.Value);
    }

    /// <returns>As for a link, a number that is different after every change</returns>
    [HttpGet("plays/{identifier}/companion/revision")]
    [AllowAnonymous]
    public async Task<ActionResult<int>> GetRevisionByPlay(Guid identifier)
    {
        var revision = await _db.Companions.Where(x => x.PlayIdentifier == identifier)
            .Select(x => (int?)x.Revision).FirstOrDefaultAsync();
        return revision == null ? NotFound() : revision.Value;
    }

    [HttpGet("plays/{identifier}/companion/access")]
    public async Task<ActionResult<CompanionAccess>> GetAccess(Guid identifier)
    {
        var companion = await _db.Companions.FirstOrDefaultAsync(x => x.PlayIdentifier == identifier);
        return companion == null ? NotFound() : new CompanionAccess(companion.Link, companion.ControlLink, companion.ShownOnDraft);
    }

    /// <summary>
    /// Replaces both links, so that those who only have the old ones can no longer change the game
    /// </summary>
    [HttpPost("plays/{identifier}/companion/reset-link")]
    public async Task<IActionResult> ResetLink(Guid identifier)
    {
        var companion = await _db.Companions.FirstOrDefaultAsync(x => x.PlayIdentifier == identifier);
        if (companion == null) return NotFound();

        companion.Link = Guid.NewGuid();
        companion.ControlLink = Guid.NewGuid();
        return await TrySaveAsync(companion) ? Ok() : Conflict(MovedOn);
    }

    /// <summary>
    /// Chooses whether the page of the draft leads to the companion
    /// </summary>
    [HttpPut("plays/{identifier}/companion/shown-on-draft")]
    public async Task<IActionResult> PutShownOnDraft(Guid identifier, [FromBody] bool shown)
    {
        var companion = await _db.Companions.FirstOrDefaultAsync(x => x.PlayIdentifier == identifier);
        if (companion == null) return NotFound();

        companion.ShownOnDraft = shown;
        return await TrySaveAsync(companion) ? Ok() : Conflict(MovedOn);
    }

    /// <param name="number">Of an event with nothing but pauses after it</param>
    private static void TakeBack(DBM.Companion entity, int number)
    {
        var events = entity.Events.Where(x => x.Number >= number).OrderBy(x => x.Number).ToList();
        if (events[0].Kind == (int)CompanionEventKind.StartGame)
        {
            // There is nothing to pause before the game has started
            foreach (var happened in events) entity.Events.Remove(happened);
            return;
        }

        // Numbers cannot change, so each pause is moved into the place of the event before it
        for (var i = 1; i < events.Count; i++)
        {
            var (place, pause) = (events[i - 1], events[i]);
            place.UtcTime = pause.UtcTime;
            place.Kind = pause.Kind;
            place.PersonIdentifier = pause.PersonIdentifier;
            place.Value = pause.Value;
            place.Source = pause.Source;
            place.Text = pause.Text;
            place.ObjectiveIdentifier = pause.ObjectiveIdentifier;
            place.AgendaIdentifier = pause.AgendaIdentifier;
            place.AgendaType = pause.AgendaType;
            place.Elected = pause.Elected;
            place.SupporterIdentifier = pause.SupporterIdentifier;
            // Pauses never have any
            place.Awards.Clear();
        }

        entity.Events.Remove(events[^1]);
    }

    private static DBM.CompanionEvent ToEntity(CompanionEvent next) => new()
    {
        Number = next.Number,
        UtcTime = DateTime.UtcNow,
        Kind = (int)next.Kind,
        PersonIdentifier = next.PersonIdentifier,
        Value = next.Value,
        Source = (int?)next.Source,
        Text = next.Text,
        ObjectiveIdentifier = next.ObjectiveIdentifier,
        AgendaIdentifier = next.AgendaIdentifier,
        AgendaType = (int?)next.AgendaType,
        Elected = next.Elected,
        SupporterIdentifier = next.SupporterIdentifier,
        Awards = (next.Awards ?? []).Select(x => new DBM.CompanionAward
        {
            PersonIdentifier = x.PersonIdentifier, Points = x.Points
        }).ToList()
    };

    private async Task<CompanionEvent> DescribeAsync(Data.Companion companion, CompanionEvent next)
    {
        next = next with
        {
            Text = string.IsNullOrWhiteSpace(next.Text) ? null : next.Text.Trim(),
            Elected = string.IsNullOrWhiteSpace(next.Elected) ? null : next.Elected.Trim()
        };
        if (next.ObjectiveIdentifier != null) next = await DescribeObjectiveAsync(companion, next);
        if (next.AgendaIdentifier != null) next = await DescribeAgendaAsync(next);
        if (next.Kind is CompanionEventKind.DiscardLaw or CompanionEventKind.ChangeLaw)
            next = next with { Text = companion.Replay().FindLaw(next.Value)?.Name };
        return next;
    }

    /// <summary>
    /// Fills in what is known about the objective of an event, rather than trusting what was sent
    /// </summary>
    /// <returns>The event without its objective's name if there is no such objective</returns>
    private async Task<CompanionEvent> DescribeObjectiveAsync(Data.Companion companion, CompanionEvent next)
    {
        var identifier = next.ObjectiveIdentifier;
        string? name;
        switch (next)
        {
            case { Kind: CompanionEventKind.RevealObjective }:
                var objective = await _db.PublicObjectives.FirstOrDefaultAsync(x => x.Identifier == identifier);
                next = next with { Value = objective?.Points ?? 0 };
                name = objective?.Name;
                break;
            case { Kind: CompanionEventKind.Score, Source: PointSource.SecretObjective }:
                name = await _db.SecretObjectives.Where(x => x.Identifier == identifier).Select(x => x.Name).FirstOrDefaultAsync();
                break;
            default:
                // Those that have been revealed can be scored even if they have been deleted since
                name = companion.Replay().FindObjective(identifier)?.Name;
                break;
        }

        return next with { Text = Shorten(name) };
    }

    /// <summary>
    /// Fills in what is known about the agenda of an event, rather than trusting what was sent
    /// </summary>
    /// <returns>The event without its agenda's name if there is no such agenda</returns>
    private async Task<CompanionEvent> DescribeAgendaAsync(CompanionEvent next)
    {
        var agenda = await _db.Agendas.FirstOrDefaultAsync(x => x.Identifier == next.AgendaIdentifier);
        if (next.Kind == CompanionEventKind.Score) return next with { Text = Shorten(agenda?.Name) };

        return next with
        {
            Text = Shorten(agenda?.Name), Value = agenda?.Choice ?? 0, AgendaType = (AgendaType?)agenda?.Type
        };
    }

    private static string? Shorten(string? name)
    {
        return name?.Length > CompanionEvent.MaxTextLength ? name[..CompanionEvent.MaxTextLength] : name;
    }

    /// <returns>False if somebody else changed the game at the same time, in which case nothing is saved</returns>
    private async Task<bool> TrySaveAsync(DBM.Companion entity)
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

    private bool HasChanged(DBM.Companion entity)
    {
        var known = _db.Entry(entity).Property(x => x.Revision).OriginalValue;
        return !_db.Companions.AsNoTracking().Any(x => x.PlayIdentifier == entity.PlayIdentifier && x.Revision == known);
    }

    /// <param name="link">What was used to get to it</param>
    private static Data.Companion ToTransfer(DBM.Companion entity, Guid link)
    {
        var companion = entity.ToTransfer();
        if (link == entity.ControlLink) companion.PlayerLink = entity.Link;
        return companion;
    }

    /// <param name="link">Either of its links</param>
    private async Task<DBM.Companion?> LoadAsync(Guid link)
    {
        var companion = await _db.Companions.Include(x => x.Play)
            .FirstOrDefaultAsync(x => x.Link == link || x.ControlLink == link);
        if (companion == null) return null;

        // One at a time, as together they would give a row for every combination
        var entry = _db.Entry(companion);
        await entry.Collection(x => x.Seats).Query().Include(x => x.Person).LoadAsync();
        await entry.Collection(x => x.Events).LoadAsync();
        await _db.Entry(companion.Play).Collection(x => x.Players).Query()
            .Include(x => x.Person).Include(x => x.Faction).Include(x => x.Colour).LoadAsync();
        return companion;
    }
}
