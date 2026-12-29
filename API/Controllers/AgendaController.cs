using Hesketh.MecatolArchives.API.Auth;
using Hesketh.MecatolArchives.API.Data;
using Hesketh.MecatolArchives.API.Helpers;
using Hesketh.MecatolArchives.API.Mapping;
using Hesketh.MecatolArchives.DB;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using Microsoft.EntityFrameworkCore;

namespace Hesketh.MecatolArchives.API.Controllers;

[ApiController]
[Route("agendas")]
[Authorize(Policy = AuthPolicies.Admin)]
public sealed class AgendaController : ControllerBase
{
    private readonly MecatolArchivesDbContext _db;
    private readonly CrudControllerHelper<DBM.Agenda, Agenda, Agenda, Data.Post.Agenda> _crud;

    public AgendaController(MecatolArchivesDbContext db)
    {
        _db = db;
        _crud = new CrudControllerHelper<DBM.Agenda, Agenda, Agenda, Data.Post.Agenda>(db,
            EntityMapper.ToTransfer, EntityMapper.ToEntity, EntityMapper.ApplyTo);
    }

    [HttpGet("{identifier}")]
    [AllowAnonymous]
    public async Task<ActionResult<Agenda>> Get(Guid identifier)
    {
        return await _crud.GetAsync(identifier);
    }

    [HttpGet]
    [AllowAnonymous]
    public async Task<ActionResult<ICollection<Agenda>>> Get()
    {
        return await _crud.GetAsync();
    }

    [HttpPost]
    public async Task<ActionResult<Agenda>> Post(Data.Post.Agenda model)
    {
        var entity = model.ToEntity();
        if (await SetRemovedBy(entity, model.RemovedByIdentifiers) is { } problem) return problem;
        if (SetPoints(entity, model.Points) is { } pointsProblem) return pointsProblem;

        _db.Agendas.Add(entity);
        await _db.SaveChangesAsync();

        return Ok(entity.ToTransfer());
    }

    [HttpPut]
    public async Task<ActionResult<Agenda>> Put(Agenda model)
    {
        var entity = await _db.Agendas.FirstOrDefaultAsync(x => x.Identifier == model.Identifier);
        if (entity == null) return NotFound();

        model.ApplyTo(entity);
        if (await SetRemovedBy(entity, model.RemovedByIdentifiers) is { } problem) return problem;
        if (SetPoints(entity, model.Points) is { } pointsProblem) return pointsProblem;

        await _db.SaveChangesAsync();

        return Ok(entity.ToTransfer());
    }

    [HttpDelete("{identifier}")]
    public async Task<IActionResult> Delete(Guid identifier)
    {
        return await _crud.DeleteAsync(identifier);
    }

    /// <summary>
    /// Checks an agenda that has yet to be saved, and sets the expansions that remove it
    /// </summary>
    /// <returns>Null if there is nothing wrong</returns>
    private async Task<ActionResult?> SetRemovedBy(DBM.Agenda agenda, ICollection<Guid> removedBy)
    {
        if (agenda.Choice != (int)AgendaChoice.ForOrAgainst && !(string.IsNullOrEmpty(agenda.ForEffect) && string.IsNullOrEmpty(agenda.AgainstEffect)))
            return BadRequest("Only an agenda that is voted for or against can have effects for each of them");

        if (agenda.ExpansionIdentifier is { } expansion)
        {
            if (!await _db.Expansions.AnyAsync(x => x.Identifier == expansion))
                return NotFound("Expansion could not be located");

            // It would never be in a deck
            if (removedBy.Contains(expansion))
                return Conflict("An agenda cannot be removed by the expansion that it comes with");
        }

        var wanted = removedBy.Distinct().ToList();
        var found = await _db.Expansions.Where(x => wanted.Contains(x.Identifier)).ToListAsync();
        if (found.Count != wanted.Count) return NotFound("Expansions that remove it could not be located");

        agenda.RemovedBy = found;
        return null;
    }

    /// <summary>
    /// Checks and sets whose points an agenda changes
    /// </summary>
    /// <returns>Null if there is nothing wrong</returns>
    private ActionResult? SetPoints(DBM.Agenda agenda, ICollection<AgendaPoints> points)
    {
        if (AgendaPoints.FindProblem(points.ToList(), (AgendaType)agenda.Type, (AgendaChoice)agenda.Choice) is { } problem)
            return BadRequest(problem);

        // Those that are still there are changed in place, as their keys cannot be added again
        foreach (var old in agenda.Points.Where(x => !points.Any(y => Matches(x, y))).ToList()) agenda.Points.Remove(old);
        foreach (var change in points)
        {
            var entity = agenda.Points.FirstOrDefault(x => Matches(x, change));
            if (entity == null)
                agenda.Points.Add(entity = new DBM.AgendaPoints { Moment = (int)change.When, Target = (int)change.Target });
            entity.Points = change.Points;
        }

        return null;

        static bool Matches(DBM.AgendaPoints entity, AgendaPoints model) =>
            entity.Moment == (int)model.When && entity.Target == (int)model.Target;
    }
}
