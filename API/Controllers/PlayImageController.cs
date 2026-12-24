using Hesketh.MecatolArchives.API.Auth;
using Hesketh.MecatolArchives.API.Helpers;
using Hesketh.MecatolArchives.DB;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using Microsoft.EntityFrameworkCore;
using PlayImage = Hesketh.MecatolArchives.DB.Models.PlayImage;

namespace Hesketh.MecatolArchives.API.Controllers;

/// <summary>
/// Pictures from games. Unlike the rest of the API, only admins can read these, so nothing here
/// may allow anonymous access
/// </summary>
[ApiController]
[Route("plays/{playIdentifier:guid}/images")]
[Authorize(Policy = AuthPolicies.Admin)]
public sealed class PlayImageController : ControllerBase
{
    private const int MaxImageBytes = 10 * 1024 * 1024;

    private readonly MecatolArchivesDbContext _db;

    public PlayImageController(MecatolArchivesDbContext db)
    {
        _db = db;
    }

    /// <returns>The oldest first</returns>
    [HttpGet]
    public async Task<ActionResult<ICollection<Data.PlayImage>>> Get(Guid playIdentifier)
    {
        if (!await _db.Plays.AnyAsync(x => x.Identifier == playIdentifier)) return NotFound();

        return await _db.PlayImages
            .Where(x => x.PlayIdentifier == playIdentifier)
            .OrderBy(x => x.UploadedUtc)
            .Select(x => new Data.PlayImage { Identifier = x.Identifier, UploadedUtc = x.UploadedUtc })
            .ToListAsync();
    }

    [HttpGet("{identifier:guid}")]
    public async Task<IActionResult> GetContent(Guid playIdentifier, Guid identifier)
    {
        var image = await _db.PlayImages.AsNoTracking()
            .FirstOrDefaultAsync(x => x.Identifier == identifier && x.PlayIdentifier == playIdentifier);
        if (image == null) return NotFound();

        Response.Headers.CacheControl = "private, no-store";
        return File(image.Content, image.ContentType);
    }

    [HttpPost]
    public async Task<ActionResult<Data.PlayImage>> Post(Guid playIdentifier, IFormFile file)
    {
        if (file.Length > MaxImageBytes) return BadRequest("The image must be smaller than 10 MB");

        using var stream = new MemoryStream();
        await file.CopyToAsync(stream);
        var content = stream.ToArray();

        var contentType = ImageTypeHelper.GetContentType(content);
        if (contentType == null) return BadRequest("The image must be a PNG, WebP or JPEG image");

        if (!await _db.Plays.AnyAsync(x => x.Identifier == playIdentifier)) return NotFound();

        var image = new PlayImage { PlayIdentifier = playIdentifier, ContentType = contentType, Content = content };
        _db.PlayImages.Add(image);
        await _db.SaveChangesAsync();

        return new Data.PlayImage { Identifier = image.Identifier, UploadedUtc = image.UploadedUtc };
    }

    [HttpDelete("{identifier:guid}")]
    public async Task<IActionResult> Delete(Guid playIdentifier, Guid identifier)
    {
        var image = await _db.PlayImages
            .FirstOrDefaultAsync(x => x.Identifier == identifier && x.PlayIdentifier == playIdentifier);
        if (image == null) return NotFound();

        _db.PlayImages.Remove(image);
        await _db.SaveChangesAsync();

        return Ok();
    }
}
