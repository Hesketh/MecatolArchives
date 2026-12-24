using Hesketh.MecatolArchives.API.Auth;
using Hesketh.MecatolArchives.API.Data;
using Hesketh.MecatolArchives.API.Helpers;
using Hesketh.MecatolArchives.API.Mapping;
using Hesketh.MecatolArchives.DB;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using Microsoft.EntityFrameworkCore;
using Map = Hesketh.MecatolArchives.DB.Models.Map;

namespace Hesketh.MecatolArchives.API.Controllers;

[ApiController]
[Route("maps")]
[Authorize(Policy = AuthPolicies.Admin)]
public sealed class MapController : ControllerBase
{
    private readonly MecatolArchivesDbContext _db;
    private readonly CrudControllerHelper<Map, Data.Map, Data.Map, Data.Post.Map> _crud;

    public MapController(MecatolArchivesDbContext db)
    {
        _db = db;
        _crud = new CrudControllerHelper<Map, Data.Map, Data.Map, Data.Post.Map>(db,
            EntityMapper.ToTransfer, EntityMapper.ToEntity, EntityMapper.ApplyTo);
    }

    [HttpGet("{identifier}")]
    [AllowAnonymous]
    public async Task<ActionResult<Data.Map>> Get(Guid identifier)
    {
        return await _crud.GetAsync(identifier);
    }

    [HttpGet]
    [AllowAnonymous]
    public async Task<ActionResult<ICollection<Data.Map>>> Get()
    {
        return await _crud.GetAsync();
    }

    [HttpPost]
    public async Task<ActionResult<Data.Map>> Post(Data.Post.Map model)
    {
        if (!IsMap(model.Tiles)) return BadRequest("That is not a map string");

        var entity = model.ToEntity();
        await MapExpansions.UpdateAsync(_db, [entity]);
        _db.Maps.Add(entity);
        await _db.SaveChangesAsync();

        return Ok(entity.ToTransfer());
    }

    [HttpPut]
    public async Task<ActionResult<Data.Map>> Put(Data.Map model)
    {
        if (!IsMap(model.Tiles)) return BadRequest("That is not a map string");

        var entity = await _db.Maps.FirstOrDefaultAsync(x => x.Identifier == model.Identifier);
        if (entity == null) return NotFound();

        model.ApplyTo(entity);
        await MapExpansions.UpdateAsync(_db, [entity]);
        await _db.SaveChangesAsync();

        return Ok(entity.ToTransfer());
    }

    [HttpDelete("{identifier}")]
    public async Task<IActionResult> Delete(Guid identifier)
    {
        return await _crud.DeleteAsync(identifier);
    }

    private static bool IsMap(string tiles)
    {
        return MapString.Parse(tiles) is { Count: > 0 };
    }
}
