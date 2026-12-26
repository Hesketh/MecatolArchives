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
        if (await FindSuccessorProblem(null, model.SucceededByIdentifier) is { } problem) return problem;

        return await _crud.PostAsync(model);
    }

    [HttpPut]
    public async Task<ActionResult<Data.SecretObjective>> Put(Data.SecretObjective model)
    {
        if (!await ExpansionExists(model.ExpansionIdentifier)) return NotFound("Expansion could not be located");
        if (await FindSuccessorProblem(model.Identifier, model.SucceededByIdentifier) is { } problem) return problem;

        return await _crud.PutAsync(model);
    }

    [HttpDelete("{identifier}")]
    public async Task<IActionResult> Delete(Guid identifier)
    {
        if (await _db.SecretObjectives.AnyAsync(x => x.SucceededByIdentifier == identifier))
            return Conflict("It has succeeded another secret objective");

        return await _crud.DeleteAsync(identifier);
    }

    /// <returns>Also true if there is none, as with those from the base game</returns>
    private async Task<bool> ExpansionExists(Guid? identifier)
    {
        return identifier == null || await _db.Expansions.AnyAsync(x => x.Identifier == identifier);
    }

    /// <param name="identifier">The objective being changed, or null if it is new</param>
    /// <param name="successor">What it would be succeeded by</param>
    /// <returns>Null if there is nothing wrong</returns>
    private async Task<ActionResult?> FindSuccessorProblem(Guid? identifier, Guid? successor)
    {
        if (successor == null) return null;

        var successors = await _db.SecretObjectives.ToDictionaryAsync(x => x.Identifier, x => x.SucceededByIdentifier);
        if (!successors.ContainsKey(successor.Value)) return NotFound("The objective that succeeds it could not be located");

        // Otherwise each would be replaced by the other, and none of them would be left
        for (var next = successor; next != null; next = successors[next.Value])
            if (next == identifier)
                return Conflict("An objective cannot be succeeded by itself or by one that it succeeds");

        return null;
    }
}
