using System.Collections.Concurrent;

namespace Hesketh.MecatolArchives.Website.Services;

/// <summary>
/// The games whose TV displays show the map, as chosen from their control page
/// </summary>
/// <remarks>
/// Only kept in memory, as every page is run by this server and it is easily chosen again after a restart
/// </remarks>
public sealed class TvMaps
{
    private readonly ConcurrentDictionary<Guid, bool> _shown = [];

    /// <summary>
    /// Raised on the thread of whichever page made the change
    /// </summary>
    public event Action? Changed;

    public bool IsShown(Guid playIdentifier) => _shown.ContainsKey(playIdentifier);

    public void Show(Guid playIdentifier, bool shown)
    {
        if (shown ? _shown.TryAdd(playIdentifier, true) : _shown.TryRemove(playIdentifier, out _)) Changed?.Invoke();
    }
}
