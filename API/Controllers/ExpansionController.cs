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
[Route("expansions")]
[Authorize(Policy = AuthPolicies.Admin)]
public sealed class ExpansionController : ControllerBase
{
    private readonly MecatolArchivesDbContext _db;
    private readonly CrudControllerHelper<Expansion, Data.Expansion, Data.Expansion, Data.Post.Expansion> _crud;

    public ExpansionController(MecatolArchivesDbContext db)
    {
        _db = db;
        _crud = new CrudControllerHelper<Expansion, Data.Expansion, Data.Expansion, Data.Post.Expansion>(db,
            EntityMapper.ToTransfer, EntityMapper.ToEntity, EntityMapper.ApplyTo);
    }

    [HttpGet("{identifier}")]
    [AllowAnonymous]
    public async Task<ActionResult<Data.Expansion>> Get(Guid identifier)
    {
        return await _crud.GetAsync(identifier);
    }

    [HttpGet]
    [AllowAnonymous]
    public async Task<ActionResult<ICollection<Data.Expansion>>> Get()
    {
        return await _crud.GetAsync();
    }

    [HttpPost]
    public async Task<ActionResult<Data.Expansion>> Post(Data.Post.Expansion model)
    {
        return await _crud.PostAsync(model);
    }

    [HttpPut]
    public async Task<ActionResult<Data.Expansion>> Put(Data.Expansion model)
    {
        return await _crud.PutAsync(model);
    }

    [HttpDelete("{identifier}")]
    public async Task<IActionResult> Delete(Guid identifier)
    {
        if (await _db.Agendas.AnyAsync(x => x.ExpansionIdentifier == identifier))
            return Conflict("It has agendas");

        if (await _db.GalacticEvents.AnyAsync(x => x.Expansions.Any(y => y.Identifier == identifier)))
            return Conflict("It has galactic events");

        if (await _db.PublicObjectives.AnyAsync(x => x.ExpansionIdentifier == identifier))
            return Conflict("It has public objectives");

        if (await _db.SecretObjectives.AnyAsync(x => x.ExpansionIdentifier == identifier))
            return Conflict("It has secret objectives");

        return await _crud.DeleteAsync(identifier,
            play => play.Expansions.Any(x => x.Identifier == identifier),
            draft => draft.Expansions.Any(x => x.Identifier == identifier));
    }
}