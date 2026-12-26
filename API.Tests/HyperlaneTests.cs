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

    private static readonly MapLayout Layout = MapLayout.For(6);

    [Theory]
    [InlineData("83A", 0, "83A0")]
    [InlineData("91B", 5, "91B5")]
    [InlineData("500", 0, "500")]
    [InlineData("500", 4, "500-4")]
    [InlineData("hyp1", 2, "hyp1-2")]
    public void Turned_tiles_are_read_back_from_a_map_string(string number, int rotation, string token)
    {
        Assert.Equal(token, MapString.Token(number, rotation));
        Assert.Equal(new MapTile(1, 0, number, rotation), MapString.Parse($"{{18}} {token}")![1]);

        var tiles = new Dictionary<int, string> { [1] = token, [2] = "19" };
        Assert.Equal(tiles, Layout.ReadTiles(Layout.ToMapString(tiles)));
        Assert.Equal(tiles, Layout.ReadTiles(Layout.WithHyperlanes($"{{18}} {token}", Tiles).ToMapString(tiles)));
    }

    [Fact]
    public void Placed_hyperlanes_join_systems_in_a_layout()
    {
        // Above Mecatol Rex, so joins it to the second ring unless turned
        MapSlot[] Beyond(string map)
        {
            var layout = Layout.WithHyperlanes(map, Tiles);
            return layout.Neighbours(layout.Slots[0], Tiles).Where(x => Math.Abs(x.Q) > 1 || Math.Abs(x.R) > 1).ToArray();
        }

        Assert.Empty(Beyond("{18} 501"));
        Assert.Equal((2, 0), Assert.Single(Beyond("{18} 500").Select(x => (x.Q, x.R))));
        Assert.Empty(Beyond("{18} 500-1"));
        Assert.Same(Layout, Layout.WithHyperlanes("{18} 501", Tiles));
    }

    [Fact]
    public void Random_maps_are_made_around_placed_hyperlanes()
    {
        var tiles = SliceGeneratorTests.CreateTiles();
        tiles["500"] = Tiles["500"];
        var layout = Layout.WithHyperlanes("{18} 500 83A2", tiles);

        var map = MapGenerator.Generate(layout, tiles, new Random(1));

        Assert.Equal(28, map.Count);
        Assert.DoesNotContain(1, map.Keys);
        Assert.DoesNotContain(2, map.Keys);
        Assert.StartsWith("{18} 500 83A2 ", layout.ToMapString(map));
        Assert.DoesNotContain(MapClash.Find(MapString.Parse(layout.ToMapString(map))!, tiles), x => x.Anomalies);
    }

    [Fact]
    public void A_draft_keeps_the_hyperlanes_of_a_premade_map()
    {
        var draft = new Draft
        {
            Kind = DraftKind.Premade, Map = "{18} 500-2 83A4 19",
            Players = Enumerable.Range(0, 6).Select(x => new Person { Identifier = Guid.NewGuid(), Name = $"{x}" }).ToList()
        };

        Assert.StartsWith("{18} 500-2 83A4 19 ", draft.BuildMap());
    }
}
