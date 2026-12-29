using Hesketh.MecatolArchives.API.Auth;
using Hesketh.MecatolArchives.API.Helpers;
using Hesketh.MecatolArchives.API.Mapping;
using Hesketh.MecatolArchives.DB;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using Microsoft.EntityFrameworkCore;
using Expansion = Hesketh.MecatolArchives.DB.Models.Expansion;
using Faction = Hesketh.MecatolArchives.DB.Models.Faction;
using FactionIcon = Hesketh.MecatolArchives.DB.Models.FactionIcon;
using FactionReferenceCard = Hesketh.MecatolArchives.DB.Models.FactionReferenceCard;

namespace Hesketh.MecatolArchives.API.Controllers;

[ApiController]
[Route("factions")]
[Authorize(Policy = AuthPolicies.Admin)]
public sealed class FactionController : ControllerBase
{
    private const int MaxIconBytes = 1024 * 1024;
    // Larger than an icon, as the text on it has to be readable
    private const int MaxReferenceCardBytes = 5 * 1024 * 1024;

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
        var expansions = await FindExpansions(model.ExpansionIdentifiers);
        if (expansions == null) return NotFound("Expansions could not be located");

        var entity = model.ToEntity();
        entity.Expansions = expansions;
        _db.Factions.Add(entity);
        await _db.SaveChangesAsync();

        return Ok(entity.ToTransfer());
    }

    [HttpPut]
    public async Task<ActionResult<Data.Faction>> Put(Data.Faction model)
    {
        var entity = await _db.Factions.FirstOrDefaultAsync(x => x.Identifier == model.Identifier);
        if (entity == null) return NotFound();

        var expansions = await FindExpansions(model.ExpansionIdentifiers);
        if (expansions == null) return NotFound("Expansions could not be located");

        model.ApplyTo(entity);
        entity.Expansions = expansions;
        await _db.SaveChangesAsync();

        return Ok(entity.ToTransfer());
    }

    [HttpGet("{identifier}/icon")]
    [AllowAnonymous]
    public async Task<IActionResult> GetIcon(Guid identifier)
    {
        var icon = await _db.FactionIcons.AsNoTracking().FirstOrDefaultAsync(x => x.FactionIdentifier == identifier);
        if (icon == null) return NotFound();

        return File(icon.Content, icon.ContentType);
    }

    [HttpPut("{identifier}/icon")]
    public async Task<IActionResult> PutIcon(Guid identifier, IFormFile file)
    {
        if (file.Length > MaxIconBytes) return BadRequest("The icon must be smaller than 1 MB");

        using var stream = new MemoryStream();
        await file.CopyToAsync(stream);
        var content = stream.ToArray();

        var contentType = ImageTypeHelper.GetContentType(content);
        if (contentType == null) return BadRequest("The icon must be a PNG, WebP or JPEG image");

        if (!await _db.Factions.AnyAsync(x => x.Identifier == identifier)) return NotFound();

        var icon = await _db.FactionIcons.FirstOrDefaultAsync(x => x.FactionIdentifier == identifier);
        if (icon == null)
        {
            icon = new FactionIcon { FactionIdentifier = identifier };
            _db.FactionIcons.Add(icon);
        }

        icon.Content = content;
        icon.ContentType = contentType;
        await _db.SaveChangesAsync();

        return Ok();
    }

    /// <returns>The factions that have a picture of their reference card</returns>
    [HttpGet("reference-cards")]
    [AllowAnonymous]
    public async Task<ActionResult<ICollection<Guid>>> GetReferenceCards()
    {
        return await _db.FactionReferenceCards.Select(x => x.FactionIdentifier).ToListAsync();
    }

    [HttpGet("{identifier}/reference-card")]
    [AllowAnonymous]
    public async Task<IActionResult> GetReferenceCard(Guid identifier)
    {
        var card = await _db.FactionReferenceCards.AsNoTracking()
            .FirstOrDefaultAsync(x => x.FactionIdentifier == identifier);
        if (card == null) return NotFound();

        return File(card.Content, card.ContentType);
    }

    [HttpPut("{identifier}/reference-card")]
    public async Task<IActionResult> PutReferenceCard(Guid identifier, IFormFile file)
    {
        if (file.Length > MaxReferenceCardBytes) return BadRequest("The reference card must be smaller than 5 MB");

        using var stream = new MemoryStream();
        await file.CopyToAsync(stream);
        var content = stream.ToArray();

        var contentType = ImageTypeHelper.GetContentType(content);
        if (contentType == null) return BadRequest("The reference card must be a PNG, WebP or JPEG image");

        if (!await _db.Factions.AnyAsync(x => x.Identifier == identifier)) return NotFound();

        var card = await _db.FactionReferenceCards.FirstOrDefaultAsync(x => x.FactionIdentifier == identifier);
        if (card == null)
        {
            card = new FactionReferenceCard { FactionIdentifier = identifier };
            _db.FactionReferenceCards.Add(card);
        }

        card.Content = content;
        card.ContentType = contentType;
        await _db.SaveChangesAsync();

        return Ok();
    }

    [HttpDelete("{identifier}")]
    public async Task<IActionResult> Delete(Guid identifier)
    {
        return await _crud.DeleteAsync(identifier,
            play => play.Players.Any(x => x.Faction.Identifier == identifier),
            draft => draft.Factions.Any(x => x.Identifier == identifier));
    }

    /// <returns>Null if any of them do not exist</returns>
    private async Task<List<Expansion>?> FindExpansions(ICollection<Guid> identifiers)
    {
        var wanted = identifiers.Distinct().ToList();
        var found = await _db.Expansions.Where(x => wanted.Contains(x.Identifier)).ToListAsync();
        return found.Count == wanted.Count ? found : null;
    }
}