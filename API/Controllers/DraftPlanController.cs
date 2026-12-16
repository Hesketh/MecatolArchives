using Hesketh.MecatolArchives.API.Auth;
using Hesketh.MecatolArchives.API.Helpers;
using Hesketh.MecatolArchives.API.Mapping;
using Hesketh.MecatolArchives.DB;
using Hesketh.MecatolArchives.DB.Models;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;

namespace Hesketh.MecatolArchives.API.Controllers;

[ApiController]
[Route("draft-plans")]
[Authorize(Policy = AuthPolicies.Admin)]
public sealed class DraftPlanController : ControllerBase
{
    private readonly CrudControllerHelper<DraftPlan, Data.DraftPlan, Data.DraftPlan, Data.Post.DraftPlan> _crud;

    public DraftPlanController(MecatolArchivesDbContext db)
    {
        _crud = new CrudControllerHelper<DraftPlan, Data.DraftPlan, Data.DraftPlan, Data.Post.DraftPlan>(db,
            EntityMapper.ToTransfer, EntityMapper.ToEntity, EntityMapper.ApplyTo);
    }

    [HttpGet("{identifier}")]
    [AllowAnonymous]
    public async Task<ActionResult<Data.DraftPlan>> Get(Guid identifier)
    {
        return await _crud.GetAsync(identifier);
    }

    [HttpGet]
    [AllowAnonymous]
    public async Task<ActionResult<ICollection<Data.DraftPlan>>> Get()
    {
        return await _crud.GetAsync();
    }

    [HttpPost]
    public async Task<ActionResult<Data.DraftPlan>> Post(Data.Post.DraftPlan model)
    {
        return await _crud.PostAsync(model);
    }

    [HttpPut]
    public async Task<ActionResult<Data.DraftPlan>> Put(Data.DraftPlan model)
    {
        return await _crud.PutAsync(model);
    }

    [HttpDelete("{identifier}")]
    public async Task<IActionResult> Delete(Guid identifier)
    {
        return await _crud.DeleteAsync(identifier,
            play => play.DraftPlan!.Identifier == identifier);
    }
}