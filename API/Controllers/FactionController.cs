using Hesketh.MecatolArchives.API.Auth;
using Hesketh.MecatolArchives.API.Helpers;
using Hesketh.MecatolArchives.API.Mapping;
using Hesketh.MecatolArchives.DB;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using Faction = Hesketh.MecatolArchives.DB.Models.Faction;

namespace Hesketh.MecatolArchives.API.Controllers;

[ApiController]
[Route("factions")]
[Authorize(Policy = AuthPolicies.Admin)]
public sealed class FactionController : ControllerBase
{
    private readonly MecatolArchivesDbContext _db;
    private readonly CrudControllerHelper<Faction, Data.Faction, Data.Faction, Data.Post.Faction> _crud;

    public FactionController(MecatolArchivesDbContext db)
    {
        _db = db;
        _crud = new CrudControllerHelper<Faction, Data.Faction, Data.Faction, Data.Post.Faction>(db,
            EntityMapper.ToTransfer, EntityMapper.ToEntity, EntityMapper.ApplyTo);
    }

    [HttpGet("{identifier}")]
    [AllowAnonymous]
    public async Task<ActionResult<Data.Faction>> Get(Guid identifier)
    {
        return await _crud.GetAsync(identifier);
    }

    [HttpGet]
    [AllowAnonymous]
    public async Task<ActionResult<ICollection<Data.Faction>>> Get()
    {
        return await _crud.GetAsync();
    }

    [HttpPost]
    public async Task<ActionResult<Data.Faction>> Post(Data.Post.Faction model)
    {
        return await _crud.PostAsync(model);
    }

    [HttpPut]
    public async Task<ActionResult<Data.Faction>> Put(Data.Faction model)
    {
        return await _crud.PutAsync(model);
    }

    [HttpDelete("{identifier}")]
    public async Task<IActionResult> Delete(Guid identifier)
    {
        return await _crud.DeleteAsync(identifier,
            play => play.Players.Any(x => x.Faction.Identifier == identifier));
    }
}