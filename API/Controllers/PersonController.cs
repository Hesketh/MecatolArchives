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
[Route("people")]
[Authorize(Policy = AuthPolicies.Admin)]
public sealed class PersonController : ControllerBase
{
    private readonly MecatolArchivesDbContext _db;
    private readonly CrudControllerHelper<Person, Data.Person, Data.Put.Person, Data.Post.Person> _crud;

    public PersonController(MecatolArchivesDbContext db)
    {
        _db = db;
        _crud = new CrudControllerHelper<Person, Data.Person, Data.Put.Person, Data.Post.Person>(db,
            EntityMapper.ToTransfer, EntityMapper.ToEntity, EntityMapper.ApplyTo);
    }

    [HttpGet("{identifier}")]
    [AllowAnonymous]
    public async Task<ActionResult<Data.Person>> Get(Guid identifier)
    {
        var person = await _db.People.Include(x => x.DefaultColour)
            .FirstOrDefaultAsync(x => x.Identifier == identifier);
        if (person == null)
            return NotFound();

        return person.ToTransfer();
    }

    [HttpGet]
    [AllowAnonymous]
    public async Task<ActionResult<ICollection<Data.Person>>> Get()
    {
        var res = await _db.Set<Person>()
            .Include(x => x.DefaultColour)
            .OrderBy(x => x.Name)
            .ToListAsync();
        
        var mapped = res.Select(x => x.ToTransfer()).ToList();
        return Ok(mapped);
    }

    [HttpPost]
    public async Task<ActionResult<Data.Person>> Post(Data.Post.Person model)
    {
        var person = model.ToEntity();
        if (model.DefaultColourId != null)
        {
            var colour = await _db.Colours.FirstOrDefaultAsync(x => x.Identifier == model.DefaultColourId);
            if (colour == null)
                return NotFound("The colour could not be found");

            person.DefaultColour = colour;
        }

        await _db.People.AddAsync(person);
        await _db.SaveChangesAsync();

        var mapped = person.ToTransfer();
        return Ok(mapped);
    }

    [HttpPut]
    public async Task<ActionResult<Data.Person>> Put(DTPut.Person model)
    {
        var person = await _db.People.Include(x => x.DefaultColour)
            .FirstOrDefaultAsync(x => x.Identifier == model.Identifier);
        if (person == null)
            return NotFound();

        model.ApplyTo(person);
        if (model.DefaultColourId != null)
        {
            var colour = await _db.Colours.FirstOrDefaultAsync(x => x.Identifier == model.DefaultColourId);
            if (colour == null)
                return NotFound("The colour could not be found");

            person.DefaultColour = colour;
        }
        else
        {
            person.DefaultColour = null;
        }
        
        await _db.SaveChangesAsync();

        var mapped = person.ToTransfer();
        return Ok(mapped);
    }

    [HttpDelete("{identifier}")]
    public async Task<IActionResult> Delete(Guid identifier)
    {
        return await _crud.DeleteAsync(identifier,
            play => play.Players.Any(x => x.Person.Identifier == identifier),
            draft => draft.Players.Any(x => x.PersonIdentifier == identifier));
    }
}