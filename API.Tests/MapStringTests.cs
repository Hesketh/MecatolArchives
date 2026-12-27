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
    [InlineData(3)]
    [InlineData(4)]
    [InlineData(5)]
    [InlineData(6)]
    [InlineData(7)]
    [InlineData(8)]
    public void The_number_of_players_is_found_from_the_homes(int players)
    {
        var layout = MapLayout.For(players);
        var open = layout.Slots.Where(x => x.Kind == MapSlotKind.Open).ToDictionary(x => x.Index, x => $"{100 + x.Index}");
        var homes = layout.Slots.Where(x => x.Kind == MapSlotKind.Home).ToDictionary(x => x.Index, x => $"{1000 + x.Index}");

        // Whether or not the homes have been filled in
        foreach (var text in new[] { layout.ToMapString(open), layout.ToMapString(open.Concat(homes).ToDictionary()) })
        foreach (var preferred in new[] { 3, 6, 8 })
        {
            var map = MapString.Parse(text)!;
            Assert.Same(layout, MapLayout.Closest(map, x => x.Length == 4, preferred));
            Assert.Empty(layout.WithoutPlace(map));
        }
    }

    [Fact]
    public void A_stray_tile_does_not_change_the_number_of_players()
    {
        var layout = MapLayout.For(3);
        var open = layout.Slots.Where(x => x.Kind == MapSlotKind.Open).ToDictionary(x => x.Index, x => $"{100 + x.Index}");
        // In the fourth ring, where the larger layouts have a home
        var map = MapString.Parse($"{layout.ToMapString(open)} -1 50")!;

        Assert.Same(layout, MapLayout.Closest(map, _ => false, 6));
        Assert.Equal(["50"], layout.WithoutPlace(map).Select(x => x.Number));
    }

    [Fact]
    public void The_number_of_players_is_kept_without_homes_to_go_by()
    {
        Assert.Equal(5, MapLayout.Closest(MapString.Parse("19 20 21")!, _ => false, 5).PlayerCount);
    }

    [Fact]
    public void Tiles_without_a_place_are_found()
    {
        // Mecatol Rex is not in the centre, and the last is in a fourth ring
        var map = MapString.Parse($"{{40}} 18 {string.Join(' ', Enumerable.Repeat("-1", 35))} 41")!;

        Assert.Equal(["40", "41"], MapLayout.For(6).WithoutPlace(map).Select(x => x.Number));
    }

    [Fact]
    public void Expansions_are_chosen_for_tiles_that_need_them()
    {
        var (first, second, third) = (Guid.NewGuid(), Guid.NewGuid(), Guid.NewGuid());
        var tiles = new Dictionary<string, ICollection<Guid>>
        {
            ["50"] = [first], ["51"] = [first, second], ["52"] = [second, third], ["53"] = []
        };

        Assert.Equal([], ExpansionRules.FindRequired(["19", "53"], tiles, [first, second, third], []));
        Assert.Equal([first], ExpansionRules.FindRequired(["50", "51"], tiles, [first, second, third], []));
        Assert.Equal([second], ExpansionRules.FindRequired(["51", "52"], tiles, [first, second, third], []));
        Assert.Equal([third], ExpansionRules.FindRequired(["52"], tiles, [first, second, third], [third]));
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
