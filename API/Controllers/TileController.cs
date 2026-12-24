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
