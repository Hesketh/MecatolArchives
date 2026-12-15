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
[Route("colours")]
[Authorize(Policy = AuthPolicies.Admin)]
public sealed class ColourController : ControllerBase
{
    private readonly MecatolArchivesDbContext _db;
    private readonly CrudControllerHelper<Colour, Data.Colour, Data.Colour, Data.Post.Colour> _crud;

    public ColourController(MecatolArchivesDbContext db)
    {
        _db = db;
        _crud = new CrudControllerHelper<Colour, Data.Colour, Data.Colour, Data.Post.Colour>(db,
            EntityMapper.ToTransfer, EntityMapper.ToEntity, EntityMapper.ApplyTo);
    }

    [HttpGet("{identifier}")]
    [AllowAnonymous]
    public async Task<ActionResult<Data.Colour>> Get(Guid identifier)
    {
        return await _crud.GetAsync(identifier);
    }

    [HttpGet]
    [AllowAnonymous]
    public async Task<ActionResult<ICollection<Data.Colour>>> Get()
    {
        return await _crud.GetAsync();
    }

    [HttpPost]
    public async Task<ActionResult<Data.Colour>> Post(Data.Post.Colour model)
    {
        return await _crud.PostAsync(model);
    }

    [HttpPut]
    public async Task<ActionResult<Data.Colour>> Put(Data.Colour model)
    {
        return await _crud.PutAsync(model);
    }

    [HttpDelete("{identifier}")]
    public async Task<IActionResult> Delete(Guid identifier)
    {
        var people = await _db.People.CountAsync(x => x.DefaultColour!.Identifier == identifier);
        if (people > 0)
            return Conflict($"It is the default colour of {people} {(people == 1 ? "person" : "people")}");

        return await _crud.DeleteAsync(identifier,
            play => play.Players.Any(x => x.Colour.Identifier == identifier));
    }
}