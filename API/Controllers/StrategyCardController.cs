using Hesketh.MecatolArchives.API.Auth;
using Hesketh.MecatolArchives.API.Data;
using Hesketh.MecatolArchives.API.Helpers;
using Hesketh.MecatolArchives.DB;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using Microsoft.EntityFrameworkCore;
using StrategyCardCue = Hesketh.MecatolArchives.DB.Models.StrategyCardCue;

namespace Hesketh.MecatolArchives.API.Controllers;

[ApiController]
[Route("strategy-cards")]
[Authorize(Policy = AuthPolicies.Admin)]
public sealed class StrategyCardController : ControllerBase
{
    private readonly MecatolArchivesDbContext _db;

    public StrategyCardController(MecatolArchivesDbContext db)
    {
        _db = db;
    }

    /// <returns>The strategy cards that have an audio cue</returns>
    [HttpGet("cues")]
    [AllowAnonymous]
    public async Task<ActionResult<ICollection<int>>> GetCues()
    {
        return await _db.StrategyCardCues.Select(x => x.Card).OrderBy(x => x).ToListAsync();
    }

    [HttpGet("{card:int}/cue")]
    [AllowAnonymous]
    public async Task<IActionResult> GetCue(int card)
    {
        var cue = await _db.StrategyCardCues.AsNoTracking().FirstOrDefaultAsync(x => x.Card == card);
        if (cue == null) return NotFound();

        return File(cue.Content, cue.ContentType);
    }

    /// <summary>
    /// Adds or replaces the audio cue of a strategy card
    /// </summary>
    [HttpPut("{card:int}/cue")]
    public async Task<IActionResult> PutCue(int card, IFormFile file)
    {
        if (!StrategyCard.All.Contains(card)) return NotFound("There is no such strategy card");
        if (file.Length > Data.StrategyCardCue.MaxBytes) return BadRequest("The audio cue must be no larger than 2 MB");

        using var stream = new MemoryStream();
        await file.CopyToAsync(stream);
        var content = stream.ToArray();

        var contentType = AudioTypeHelper.GetContentType(content);
        if (contentType == null) return BadRequest("The audio cue must be a WAV, MP3, Ogg or M4A file");

        var cue = await _db.StrategyCardCues.FirstOrDefaultAsync(x => x.Card == card);
        if (cue == null)
        {
            cue = new StrategyCardCue { Card = card };
            _db.StrategyCardCues.Add(cue);
        }

        cue.Content = content;
        cue.ContentType = contentType;
        await _db.SaveChangesAsync();

        return Ok();
    }

    [HttpDelete("{card:int}/cue")]
    public async Task<IActionResult> DeleteCue(int card)
    {
        var cue = await _db.StrategyCardCues.FirstOrDefaultAsync(x => x.Card == card);
        if (cue == null) return NotFound();

        _db.StrategyCardCues.Remove(cue);
        await _db.SaveChangesAsync();

        return Ok();
    }
}
