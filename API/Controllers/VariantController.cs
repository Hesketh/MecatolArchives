using Hesketh.MecatolArchives.API.Auth;
using Hesketh.MecatolArchives.API.Helpers;
using Hesketh.MecatolArchives.API.Mapping;
using Hesketh.MecatolArchives.DB;
using Hesketh.MecatolArchives.DB.Models;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;

namespace Hesketh.MecatolArchives.API.Controllers;

[ApiController]
[Route("variants")]
[Authorize(Policy = AuthPolicies.Admin)]
public sealed class VariantController : ControllerBase
{
    private readonly CrudControllerHelper<Variant, Data.Variant, Data.Variant, Data.Post.Variant> _crud;

    public VariantController(MecatolArchivesDbContext db)
    {
        _crud = new CrudControllerHelper<Variant, Data.Variant, Data.Variant, Data.Post.Variant>(db,
            EntityMapper.ToTransfer, EntityMapper.ToEntity, EntityMapper.ApplyTo);
    }

    [HttpGet("{identifier}")]
    [AllowAnonymous]
    public async Task<ActionResult<Data.Variant>> Get(Guid identifier)
    {
        return await _crud.GetAsync(identifier);
    }

    [HttpGet]
    [AllowAnonymous]
    public async Task<ActionResult<ICollection<Data.Variant>>> Get()
    {
        return await _crud.GetAsync();
    }

    [HttpPost]
    public async Task<ActionResult<Data.Variant>> Post(Data.Post.Variant model)
    {
        return await _crud.PostAsync(model);
    }

    [HttpPut]
    public async Task<ActionResult<Data.Variant>> Put(Data.Variant model)
    {
        return await _crud.PutAsync(model);
    }

    [HttpDelete("{identifier}")]
    public async Task<IActionResult> Delete(Guid identifier)
    {
        return await _crud.DeleteAsync(identifier,
            play => play.Variants.Any(x => x.Identifier == identifier),
            draft => draft.Variants.Any(x => x.Identifier == identifier));
    }
}