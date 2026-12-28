using System.Collections.Concurrent;

namespace Hesketh.MecatolArchives.Website.Services;

/// <summary>
/// The games whose link for players is being shared from their control page, so that their TV displays show it as well
/// </summary>
/// <remarks>
/// Only kept in memory, as every page is run by this server and a link is only shared for a moment
/// </remarks>
public sealed class SharedCompanions
{
    private readonly ConcurrentDictionary<Guid, (Guid Play, string Link)> _shared = [];

    /// <summary>
    /// Raised on the thread of whichever page made the change
    /// </summary>
    public event Action? Changed;

    /// <returns>Stops sharing it when disposed</returns>
    public IDisposable Share(Guid playIdentifier, string link)
    {
        // Each has its own key, as a game can be controlled from more than one device
        var key = Guid.NewGuid();
        _shared[key] = (playIdentifier, link);
        Changed?.Invoke();
        return new Sharing(this, key);
    }

    /// <returns>The link that is being shared, or null if there is none</returns>
    public string? Find(Guid playIdentifier)
    {
        return _shared.Values.Where(x => x.Play == playIdentifier).Select(x => x.Link).FirstOrDefault();
    }

    private sealed class Sharing(SharedCompanions owner, Guid key) : IDisposable
    {
        public void Dispose()
        {
            if (owner._shared.TryRemove(key, out _)) owner.Changed?.Invoke();
        }
    }
}
