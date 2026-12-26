using Hesketh.MecatolArchives.API.Auth;
using Hesketh.MecatolArchives.API.Helpers;
using Hesketh.MecatolArchives.API.Mapping;
using Hesketh.MecatolArchives.DB;
using Hesketh.MecatolArchives.DB.Models;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using Microsoft.EntityFrameworkCore;
using Expansion = Hesketh.MecatolArchives.DB.Models.Expansion;

namespace Hesketh.MecatolArchives.API.Controllers;

[ApiController]
[Route("galactic-events")]
[Authorize(Policy = AuthPolicies.Admin)]
public sealed class GalacticEventController : ControllerBase
{
    private readonly MecatolArchivesDbContext _db;
    private readonly CrudControllerHelper<GalacticEvent, Data.GalacticEvent, Data.GalacticEvent, Data.Post.GalacticEvent> _crud;

    public GalacticEventController(MecatolArchivesDbContext db)
    {
        _db = db;
        _crud = new CrudControllerHelper<GalacticEvent, Data.GalacticEvent, Data.GalacticEvent, Data.Post.GalacticEvent>(db,
            EntityMapper.ToTransfer, EntityMapper.ToEntity, EntityMapper.ApplyTo);
    }

    [HttpGet("{identifier}")]
    [AllowAnonymous]
    public async Task<ActionResult<Data.GalacticEvent>> Get(Guid identifier)
    {
        return await _crud.GetAsync(identifier);
    }

    [HttpGet]
    [AllowAnonymous]
    public async Task<ActionResult<ICollection<Data.GalacticEvent>>> Get()
    {
        return await _crud.GetAsync();
    }

    [HttpPost]
    public async Task<ActionResult<Data.GalacticEvent>> Post(Data.Post.GalacticEvent model)
    {
        var expansions = await FindExpansions(model.ExpansionIdentifiers);
        if (expansions == null) return NotFound("Expansion could not be located");

        var entity = model.ToEntity();
        entity.Expansions = expansions;
        _db.GalacticEvents.Add(entity);
        await _db.SaveChangesAsync();

        return Ok(entity.ToTransfer());
    }

    [HttpPut]
    public async Task<ActionResult<Data.GalacticEvent>> Put(Data.GalacticEvent model)
    {
        var entity = await _db.GalacticEvents.FirstOrDefaultAsync(x => x.Identifier == model.Identifier);
        if (entity == null) return NotFound();

        var expansions = await FindExpansions(model.ExpansionIdentifiers);
        if (expansions == null) return NotFound("Expansion could not be located");

        model.ApplyTo(entity);
        entity.Expansions = expansions;
        await _db.SaveChangesAsync();

        return Ok(entity.ToTransfer());
    }

    [HttpDelete("{identifier}")]
    public async Task<IActionResult> Delete(Guid identifier)
    {
        return await _crud.DeleteAsync(identifier,
            play => play.GalacticEvents.Any(x => x.Identifier == identifier),
            draft => draft.GalacticEvents.Any(x => x.Identifier == identifier));
    }

    /// <returns>Null if there are none, or any of them do not exist</returns>
    private async Task<List<Expansion>?> FindExpansions(ICollection<Guid> identifiers)
    {
        var wanted = identifiers.Distinct().ToList();
        var found = await _db.Expansions.Where(x => wanted.Contains(x.Identifier)).ToListAsync();
        return wanted.Count > 0 && found.Count == wanted.Count ? found : null;
    }
}
