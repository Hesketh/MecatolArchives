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
[Route("secret-objectives")]
[Authorize(Policy = AuthPolicies.Admin)]
public sealed class SecretObjectiveController : ControllerBase
{
    private readonly MecatolArchivesDbContext _db;
    private readonly CrudControllerHelper<SecretObjective, Data.SecretObjective, Data.SecretObjective, Data.Post.SecretObjective> _crud;

    public SecretObjectiveController(MecatolArchivesDbContext db)
    {
        _db = db;
        _crud = new CrudControllerHelper<SecretObjective, Data.SecretObjective, Data.SecretObjective, Data.Post.SecretObjective>(db,
            EntityMapper.ToTransfer, EntityMapper.ToEntity, EntityMapper.ApplyTo);
    }

    [HttpGet("{identifier}")]
    [AllowAnonymous]
    public async Task<ActionResult<Data.SecretObjective>> Get(Guid identifier)
    {
        return await _crud.GetAsync(identifier);
    }

    [HttpGet]
    [AllowAnonymous]
    public async Task<ActionResult<ICollection<Data.SecretObjective>>> Get()
    {
        return await _crud.GetAsync();
    }

    [HttpPost]
    public async Task<ActionResult<Data.SecretObjective>> Post(Data.Post.SecretObjective model)
    {
        if (!await ExpansionExists(model.ExpansionIdentifier)) return NotFound("Expansion could not be located");

        return await _crud.PostAsync(model);
    }

    [HttpPut]
    public async Task<ActionResult<Data.SecretObjective>> Put(Data.SecretObjective model)
    {
        if (!await ExpansionExists(model.ExpansionIdentifier)) return NotFound("Expansion could not be located");

        return await _crud.PutAsync(model);
    }

    [HttpDelete("{identifier}")]
    public async Task<IActionResult> Delete(Guid identifier)
    {
        return await _crud.DeleteAsync(identifier);
    }

    /// <returns>Also true if there is none, as with those from the base game</returns>
    private async Task<bool> ExpansionExists(Guid? identifier)
    {
        return identifier == null || await _db.Expansions.AnyAsync(x => x.Identifier == identifier);
    }
}
