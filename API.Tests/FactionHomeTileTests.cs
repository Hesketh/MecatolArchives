using Xunit;
using Post = Hesketh.MecatolArchives.API.Data.Post;

namespace Hesketh.MecatolArchives.API.Tests;

public sealed class FactionHomeTileTests(SqliteApiFactory factory) : ApiTest(factory)
{
    [Fact]
    public async Task A_home_tile_can_be_chosen_and_cleared()
    {
        var faction = await Factions.CreateAsync(new Post.Faction { Name = "New", HomeTile = "DS 1" });
        Assert.Null(faction.HomeTile);

        faction.HomeTile = "14";
        await Factions.UpdateAsync(faction);
        Assert.Equal("14", (await Factions.GetAsync(faction.Identifier)).HomeTile);

        faction.HomeTile = null;
        await Factions.UpdateAsync(faction);
        Assert.Null((await Factions.GetAsync(faction.Identifier)).HomeTile);
    }

    [Fact]
    public async Task The_home_tile_is_given_with_the_players_of_a_game()
    {
        var player = await CreatePlayer();
        var faction = await Factions.GetAsync(player.FactionIdentifier);
        faction.HomeTile = "58";
        await Factions.UpdateAsync(faction);

        var play = await CreatePlay([player]);

        Assert.Equal("58", Assert.Single((await Plays.GetAsync(play.Identifier)).Players).Faction.HomeTile);
    }
}
