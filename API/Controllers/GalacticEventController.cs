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
        if (!await ExpansionExists(model.ExpansionIdentifier))
            return NotFound("Expansion could not be located");

        return await _crud.PostAsync(model);
    }

    [HttpPut]
    public async Task<ActionResult<Data.GalacticEvent>> Put(Data.GalacticEvent model)
    {
        if (!await ExpansionExists(model.ExpansionIdentifier))
            return NotFound("Expansion could not be located");

        return await _crud.PutAsync(model);
    }

    [HttpDelete("{identifier}")]
    public async Task<IActionResult> Delete(Guid identifier)
    {
        return await _crud.DeleteAsync(identifier,
            play => play.GalacticEvents.Any(x => x.Identifier == identifier));
    }

    private Task<bool> ExpansionExists(Guid identifier)
    {
        return _db.Expansions.AnyAsync(x => x.Identifier == identifier);
    }
}
