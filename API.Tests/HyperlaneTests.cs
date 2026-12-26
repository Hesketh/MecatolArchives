using Hesketh.MecatolArchives.API.Data;
using Xunit;

namespace Hesketh.MecatolArchives.API.Tests;

public sealed class HyperlaneTests
{
    // A homebrew hyperlane between two anomalies that share a wormhole, which joins the top to the bottom
    private static readonly Dictionary<string, TileDetails> Tiles = new()
    {
        ["500"] = new TileDetails { Hyperlanes = [new HyperlaneConnection(0, 3)] },
        ["501"] = new TileDetails { Anomalies = Anomalies.Nebula, Wormholes = Wormholes.Alpha | Wormholes.Beta },
        ["502"] = new TileDetails { Anomalies = Anomalies.Supernova, Wormholes = Wormholes.Beta }
    };

    // The hyperlane is in the centre, with the others above and below it
    private const string Map = "{500} 501 -1 -1 502";

    [Fact]
    public void Homebrew_hyperlanes_join_what_is_recorded()
    {
        Assert.Equal([new MapClash("501", "502", true, Wormholes.Beta)], MapClash.Find(MapString.Parse(Map)!, Tiles));
    }

    [Theory]
    [InlineData("{500-3} 501 -1 -1 502", 1)]
    [InlineData("{500-1} 501 -1 -1 502", 0)]
    [InlineData("{500-1} -1 501 -1 -1 502", 1)]
    public void Turning_a_hyperlane_turns_what_it_joins(string map, int clashes)
    {
        Assert.Equal(clashes, MapClash.Find(MapString.Parse(map)!, Tiles).Count);
    }

    [Fact]
    public void Recorded_connections_are_used_over_those_of_the_game()
    {
        // 83A joins the top right to the bottom left, until it is changed
        const string map = "{83A} 501 -1 -1 502";
        Assert.Empty(MapClash.Find(MapString.Parse(map)!, Tiles));

        var changed = new Dictionary<string, TileDetails>(Tiles) { ["83A"] = Tiles["500"] };
        Assert.Single(MapClash.Find(MapString.Parse(map)!, changed));
    }

    [Fact]
    public void Homebrew_hyperlanes_are_not_placed_on_maps_as_systems()
    {
        Assert.False(MapGenerator.CanBePlaced("500", Tiles["500"]));
        Assert.True(MapGenerator.CanBePlaced("501", Tiles["501"]));
    }

    [Fact]
    public void Hyperlanes_that_lead_back_to_themselves_are_followed_once()
    {
        // Every side joined to every other
        var all = Enumerable.Range(0, 6).SelectMany(x => Enumerable.Range(0, x).Select(y => new HyperlaneConnection(y, x)));
        var tiles = new Dictionary<string, TileDetails>(Tiles) { ["500"] = new() { Hyperlanes = all.ToList() } };

        Assert.Single(MapClash.Find(MapString.Parse("{500} 501 500 500 502 500 500")!, tiles));
    }
}
