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
[Route("achievements")]
[Authorize(Policy = AuthPolicies.Admin)]
public sealed class AchievementController : ControllerBase
{
    private readonly MecatolArchivesDbContext _db;
    private readonly CrudControllerHelper<Achievement, Data.Achievement, Data.Achievement, Data.Post.Achievement> _crud;

    public AchievementController(MecatolArchivesDbContext db)
    {
        _db = db;
        _crud = new CrudControllerHelper<Achievement, Data.Achievement, Data.Achievement, Data.Post.Achievement>(db,
            EntityMapper.ToTransfer, EntityMapper.ToEntity, EntityMapper.ApplyTo);
    }

    [HttpGet("{identifier}")]
    [AllowAnonymous]
    public async Task<ActionResult<Data.Achievement>> Get(Guid identifier)
    {
        return await _crud.GetAsync(identifier);
    }

    [HttpGet]
    [AllowAnonymous]
    public async Task<ActionResult<ICollection<Data.Achievement>>> Get()
    {
        return await _crud.GetAsync();
    }

    [HttpPost]
    public async Task<ActionResult<Data.Achievement>> Post(Data.Post.Achievement model)
    {
        return await _crud.PostAsync(model);
    }

    [HttpPut]
    public async Task<ActionResult<Data.Achievement>> Put(Data.Achievement model)
    {
        return await _crud.PutAsync(model);
    }

    [HttpDelete("{identifier}")]
    public async Task<IActionResult> Delete(Guid identifier)
    {
        var people = await _db.PersonAchievements.CountAsync(x => x.Achievement.Identifier == identifier);
        if (people > 0)
            return Conflict($"It has been earned by {people} {(people == 1 ? "person" : "people")}");

        return await _crud.DeleteAsync(identifier);
    }
}