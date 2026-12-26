using Hesketh.MecatolArchives.API.Auth;
using Hesketh.MecatolArchives.API.Helpers;
using Hesketh.MecatolArchives.API.Mapping;
using Hesketh.MecatolArchives.DB;
using Hesketh.MecatolArchives.DB.Models;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;

namespace Hesketh.MecatolArchives.API.Controllers;

[ApiController]
[Route("house-rules")]
[Authorize(Policy = AuthPolicies.Admin)]
public sealed class HouseRuleController : ControllerBase
{
    private readonly CrudControllerHelper<HouseRule, Data.HouseRule, Data.HouseRule, Data.Post.HouseRule> _crud;

    public HouseRuleController(MecatolArchivesDbContext db)
    {
        _crud = new CrudControllerHelper<HouseRule, Data.HouseRule, Data.HouseRule, Data.Post.HouseRule>(db,
            EntityMapper.ToTransfer, EntityMapper.ToEntity, EntityMapper.ApplyTo);
    }

    [HttpGet("{identifier}")]
    [AllowAnonymous]
    public async Task<ActionResult<Data.HouseRule>> Get(Guid identifier)
    {
        return await _crud.GetAsync(identifier);
    }

    [HttpGet]
    [AllowAnonymous]
    public async Task<ActionResult<ICollection<Data.HouseRule>>> Get()
    {
        return await _crud.GetAsync();
    }

    [HttpPost]
    public async Task<ActionResult<Data.HouseRule>> Post(Data.Post.HouseRule model)
    {
        return await _crud.PostAsync(model);
    }

    [HttpPut]
    public async Task<ActionResult<Data.HouseRule>> Put(Data.HouseRule model)
    {
        return await _crud.PutAsync(model);
    }

    [HttpDelete("{identifier}")]
    public async Task<IActionResult> Delete(Guid identifier)
    {
        return await _crud.DeleteAsync(identifier,
            play => play.HouseRules.Any(x => x.Identifier == identifier),
            draft => draft.HouseRules.Any(x => x.Identifier == identifier));
    }
}