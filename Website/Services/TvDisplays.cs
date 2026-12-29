namespace Hesketh.MecatolArchives.Website.Services;

/// <summary>
/// What the TV displays of games show other than the game itself, as chosen from their control page. That is either the
/// map or the reference cards of some of the factions, whichever was chosen last. A tile of the map can be magnified.
/// </summary>
/// <remarks>
/// Only kept in memory, as every page is run by this server and it is easily chosen again after a restart
/// </remarks>
public sealed class TvDisplays
{
    private readonly Lock _lock = new();
    private readonly HashSet<Guid> _maps = [];
    private readonly Dictionary<Guid, IReadOnlySet<Guid>> _factions = [];
    private readonly Dictionary<Guid, (int Q, int R)> _tiles = [];

    /// <summary>
    /// Raised on the thread of whichever page made the change
    /// </summary>
    public event Action? Changed;

    public bool IsMapShown(Guid playIdentifier)
    {
        lock (_lock) return _maps.Contains(playIdentifier);
    }

    /// <returns>The factions whose reference cards are shown</returns>
    public IReadOnlySet<Guid> FindFactions(Guid playIdentifier)
    {
        lock (_lock) return _factions.GetValueOrDefault(playIdentifier) ?? new HashSet<Guid>();
    }

    public void ShowMap(Guid playIdentifier, bool shown)
    {
        lock (_lock)
        {
            if (shown)
            {
                _maps.Add(playIdentifier);
                _factions.Remove(playIdentifier);
            }
            else
            {
                _maps.Remove(playIdentifier);
            }
        }

        Changed?.Invoke();
    }

    /// <returns>Where the tile that is magnified is on the map, or null if none is</returns>
    public (int Q, int R)? FindTile(Guid playIdentifier)
    {
        lock (_lock) return _tiles.TryGetValue(playIdentifier, out var tile) ? tile : null;
    }

    /// <param name="playIdentifier">The game whose map it is</param>
    /// <param name="tile">Where the tile to magnify is on the map, or null to go back to the whole map</param>
    public void MagnifyTile(Guid playIdentifier, (int Q, int R)? tile)
    {
        lock (_lock)
        {
            if (tile is { } position) _tiles[playIdentifier] = position;
            else if (!_tiles.Remove(playIdentifier)) return;
        }

        Changed?.Invoke();
    }

    /// <summary>
    /// Shows the cards of these factions and no others, or goes back to the game if there are none
    /// </summary>
    public void ShowFactions(Guid playIdentifier, IEnumerable<Guid> factions)
    {
        lock (_lock) SetFactions(playIdentifier, factions.ToHashSet());
        Changed?.Invoke();
    }

    /// <summary>
    /// Shows the card of a faction next to those that already are, or takes it away
    /// </summary>
    public void ToggleFaction(Guid playIdentifier, Guid faction)
    {
        lock (_lock)
        {
            // A copy, as pages can be reading the one that is there
            var factions = _factions.GetValueOrDefault(playIdentifier)?.ToHashSet() ?? [];
            if (!factions.Remove(faction)) factions.Add(faction);
            SetFactions(playIdentifier, factions);
        }

        Changed?.Invoke();
    }

    private void SetFactions(Guid playIdentifier, HashSet<Guid> factions)
    {
        if (factions.Count == 0)
        {
            _factions.Remove(playIdentifier);
            return;
        }

        _factions[playIdentifier] = factions;
        _maps.Remove(playIdentifier);
    }
}
