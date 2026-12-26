using System.Linq.Expressions;
using Hesketh.MecatolArchives.DB;
using Hesketh.MecatolArchives.DB.Models;
using Microsoft.AspNetCore.Mvc;
using Microsoft.EntityFrameworkCore;

namespace Hesketh.MecatolArchives.API.Helpers;

public sealed class CrudControllerHelper<TDatabase, TGet, TPut, TPost> : ControllerBase
    where TDatabase : class, IEntity, INamed
    where TGet : Data.IEntity
    where TPut : Data.IEntity
{
    private readonly MecatolArchivesDbContext _db;
    private readonly Func<TDatabase, TGet> _toTransfer;
    private readonly Func<TPost, TDatabase> _toEntity;
    private readonly Action<TPut, TDatabase> _applyTo;

    public CrudControllerHelper(MecatolArchivesDbContext db,
        Func<TDatabase, TGet> toTransfer,
        Func<TPost, TDatabase> toEntity,
        Action<TPut, TDatabase> applyTo)
    {
        _db = db;
        _toTransfer = toTransfer;
        _toEntity = toEntity;
        _applyTo = applyTo;
    }

    //[HttpGet("{identifier}")]
    public async Task<ActionResult<TGet>> GetAsync(Guid identifier)
    {
        var res = await _db.Set<TDatabase>().FirstOrDefaultAsync(x => x.Identifier == identifier);
        if (res == null) return NotFound();

        var mapped = _toTransfer(res);
        return Ok(mapped);
    }

    //[HttpGet]
    public async Task<ActionResult<ICollection<TGet>>> GetAsync()
    {
        var res = await _db.Set<TDatabase>()
            .OrderBy(x => x.Name)
            .ToListAsync();
        var mapped = res.Select(_toTransfer).ToList();
        return Ok(mapped);
    }

    //[HttpPost]
    public async Task<ActionResult<TGet>> PostAsync(TPost model)
    {
        var entity = _toEntity(model);
        await _db.Set<TDatabase>().AddAsync(entity);
        await _db.SaveChangesAsync();

        var mapped = _toTransfer(entity);
        return Ok(mapped);
    }

    //[HttpPut]
    public async Task<ActionResult<TGet>> PutAsync(TPut model)
    {
        var entity = await _db.Set<TDatabase>().FirstOrDefaultAsync(x => x.Identifier == model.Identifier);
        if (entity == null) return NotFound();

        _applyTo(model, entity);
        await _db.SaveChangesAsync();

        var mapped = _toTransfer(entity);
        return Ok(mapped);
    }

    /// <remarks>
    /// Deleting something that a game refers to would also remove it from the results of that game,
    /// so this is refused when any games match <paramref name="usedBy"/>. The same goes for drafts and
    /// <paramref name="usedByDraft"/>.
    /// </remarks>
    //[HttpDelete("{identifier}")]
    public async Task<IActionResult> DeleteAsync(Guid identifier, Expression<Func<Play, bool>>? usedBy = null,
        Expression<Func<Draft, bool>>? usedByDraft = null)
    {
        var entity = await _db.Set<TDatabase>().FirstOrDefaultAsync(x => x.Identifier == identifier);
        if (entity == null) return NotFound();

        if (usedBy != null)
        {
            var games = await _db.Plays.CountAsync(usedBy);
            if (games > 0) return Conflict($"It is used in {games} {(games == 1 ? "game" : "games")}");
        }

        if (usedByDraft != null)
        {
            var drafts = await _db.Drafts.CountAsync(usedByDraft);
            if (drafts > 0) return Conflict($"It is used in {drafts} {(drafts == 1 ? "draft" : "drafts")}");
        }

        _db.Set<TDatabase>().Remove(entity);
        await _db.SaveChangesAsync();

        return Ok();
    }
}