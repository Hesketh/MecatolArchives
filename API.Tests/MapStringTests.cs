using Hesketh.MecatolArchives.API.Data;
using Xunit;

namespace Hesketh.MecatolArchives.API.Tests;

public sealed class MapStringTests
{
    [Fact]
    public void Rings_go_clockwise_from_the_top_of_the_centre()
    {
        var tiles = MapString.Parse("19 20 21 22 23 24 25");

        Assert.Equal([
            new MapTile(0, 0, "18", 0),
            new MapTile(1, 0, "19", 0), new MapTile(0, 1, "20", 0), new MapTile(-1, 1, "21", 0),
            new MapTile(-1, 0, "22", 0), new MapTile(0, -1, "23", 0), new MapTile(1, -1, "24", 0),
            new MapTile(2, 0, "25", 0)
        ], tiles);
    }

    [Fact]
    public void Mecatol_Rex_can_be_away_from_the_centre()
    {
        var tiles = MapString.Parse("88A5 19 18")!;

        Assert.Equal([new MapTile(0, 0, "88A", 5), new MapTile(1, 0, "19", 0), new MapTile(0, 1, "18", 0)], tiles);
    }

    [Theory]
    [InlineData("18,19,-1,0")]
    [InlineData("[18, 19, , 0]")]
    [InlineData("https://keeganw.github.io/ti4/?settings=T8&tiles=18,19,-1,0")]
    [InlineData("19 -1 0")]
    [InlineData("{18} 19 -1 0")]
    [InlineData("18 19 -1 0")]
    public void Both_kinds_of_string_are_read(string map)
    {
        Assert.Equal([new MapTile(0, 0, "18", 0), new MapTile(1, 0, "19", 0), new MapTile(-1, 1, null, 0)],
            MapString.Parse(map));
    }

    [Theory]
    [InlineData("83a", "83A", 0)]
    [InlineData("83A2", "83A", 2)]
    [InlineData("91B-5", "91B", 5)]
    [InlineData("35-1", "35", 1)]
    [InlineData("hypflair-3", "hypflair", 3)]
    [InlineData("4253", "4253", 0)]
    [InlineData("er01", "er01", 0)]
    public void Rotations_are_read(string token, string number, int rotation)
    {
        Assert.Equal(new MapTile(1, 0, number, rotation), MapString.Parse(token)![1]);
    }

    [Theory]
    [InlineData(null)]
    [InlineData("  ")]
    public void Nothing_is_drawn_without_a_string(string? map)
    {
        Assert.Empty(MapString.Parse(map)!);
    }

    [Theory]
    [InlineData("Race for Mecatol")]
    [InlineData("19 20 twenty")]
    [InlineData("19 DS_khrask")]
    [InlineData(",,,")]
    [InlineData("[]")]
    [InlineData("https://keeganw.github.io/ti4/")]
    public void Text_that_is_not_a_map_is_refused(string map)
    {
        Assert.Null(MapString.Parse(map));
    }
}
