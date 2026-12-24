using Hesketh.MecatolArchives.API.Auth;
using Hesketh.MecatolArchives.API.Data;
using Hesketh.MecatolArchives.API.Helpers;
using Hesketh.MecatolArchives.DB;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using Microsoft.EntityFrameworkCore;
using Tile = Hesketh.MecatolArchives.DB.Models.Tile;

namespace Hesketh.MecatolArchives.API.Controllers;

[ApiController]
[Route("tiles")]
[Authorize(Policy = AuthPolicies.Admin)]
public sealed class TileController : ControllerBase
{
    private const int MaxImageBytes = 1024 * 1024;

    private readonly MecatolArchivesDbContext _db;

    public TileController(MecatolArchivesDbContext db)
    {
        _db = db;
    }

    /// <returns>The numbers of the tiles that have an image</returns>
    [HttpGet]
    [AllowAnonymous]
    public async Task<ActionResult<ICollection<string>>> Get()
    {
        return await _db.Tiles.Select(x => x.Number).ToListAsync();
    }

    /// <returns>The expansions of each tile that is not from the base game, by tile number</returns>
    [HttpGet("expansions")]
    [AllowAnonymous]
    public async Task<ActionResult<Dictionary<string, ICollection<Guid>>>> GetExpansions()
    {
        var tiles = await _db.Tiles
            .Where(x => x.Expansions.Any())
            .Select(x => new { x.Number, Expansions = x.Expansions.Select(y => y.Identifier).ToList() })
            .ToListAsync();

        return tiles.ToDictionary(x => x.Number, x => (ICollection<Guid>)x.Expansions);
    }

    /// <summary>
    /// Replaces the expansions that a tile comes with
    /// </summary>
    [HttpPut("{number}/expansions")]
    public async Task<IActionResult> PutExpansions(string number, ICollection<Guid> identifiers)
    {
        var normalised = TileNumber.Normalise(number);
        var tile = await _db.Tiles.Include(x => x.Expansions).FirstOrDefaultAsync(x => x.Number == normalised);
        if (tile == null) return NotFound();

        var wanted = identifiers.Distinct().ToList();
        var expansions = await _db.Expansions.Where(x => wanted.Contains(x.Identifier)).ToListAsync();
        if (expansions.Count != wanted.Count) return NotFound("Expansions could not be located");

        tile.Expansions = expansions;
        await _db.SaveChangesAsync();

        return Ok();
    }

    [HttpGet("{number}/image")]
    [AllowAnonymous]
    public async Task<IActionResult> GetImage(string number)
    {
        var normalised = TileNumber.Normalise(number);
        var tile = await _db.Tiles.AsNoTracking().FirstOrDefaultAsync(x => x.Number == normalised);
        if (tile == null) return NotFound();

        return File(tile.Content, tile.ContentType);
    }

    [HttpPut("{number}/image")]
    public async Task<IActionResult> PutImage(string number, IFormFile file)
    {
        var normalised = TileNumber.Normalise(number);
        if (normalised is null or "0") return BadRequest("That is not a tile number");
        if (file.Length > MaxImageBytes) return BadRequest("The tile must be smaller than 1 MB");

        using var stream = new MemoryStream();
        await file.CopyToAsync(stream);
        var content = stream.ToArray();

        var contentType = ImageTypeHelper.GetContentType(content);
        var size = ImageTypeHelper.GetSize(content);
        if (contentType == null || size == null) return BadRequest("The tile must be a PNG or WebP image");

        if (!TileImage.IsSuitableSize(size.Value.Width, size.Value.Height))
            return BadRequest(
                $"The tile must be at least {TileImage.Width} pixels wide and shaped like a flat topped hexagon");

        var tile = await _db.Tiles.FirstOrDefaultAsync(x => x.Number == normalised);
        if (tile == null)
        {
            tile = new Tile { Number = normalised };
            _db.Tiles.Add(tile);
        }

        tile.Content = content;
        tile.ContentType = contentType;
        await _db.SaveChangesAsync();

        return Ok();
    }

    [HttpDelete("{number}")]
    public async Task<IActionResult> Delete(string number)
    {
        var normalised = TileNumber.Normalise(number);
        var tile = await _db.Tiles.FirstOrDefaultAsync(x => x.Number == normalised);
        if (tile == null) return NotFound();

        _db.Tiles.Remove(tile);
        await _db.SaveChangesAsync();

        return Ok();
    }
}
