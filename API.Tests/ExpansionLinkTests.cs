using System.Net;
using Hesketh.MecatolArchives.API.Auth;
using Hesketh.MecatolArchives.API.Client.Clients;
using Hesketh.MecatolArchives.API.Data;
using Microsoft.Extensions.DependencyInjection;
using Xunit;
using Post = Hesketh.MecatolArchives.API.Data.Post;

namespace Hesketh.MecatolArchives.API.Tests;

public sealed class ExpansionLinkTests(SqliteApiFactory factory) : ApiTest(factory)
{
    private TileClient Tiles => CreateClients(ApiFactory.CreateToken([AuthPolicies.AdminRole]))
        .GetRequiredService<TileClient>();

    [Fact]
    public async Task A_faction_can_belong_to_many_expansions()
    {
        var first = await CreateExpansion("First");
        var second = await CreateExpansion("Second");

        var faction = await Factions.CreateAsync(new Post.Faction
            { Name = "Faction", ExpansionIdentifiers = [first, second] });
        Assert.Equal(new[] { first, second }.Order(),
            (await Factions.GetAsync(faction.Identifier)).ExpansionIdentifiers.Order());

        faction.ExpansionIdentifiers = [second];
        await Factions.UpdateAsync(faction);
        Assert.Equal([second], (await Factions.GetAsync(faction.Identifier)).ExpansionIdentifiers);

        // They are included with the factions of a game
        var player = await CreatePlayer();
        player.FactionIdentifier = faction.Identifier;
        var play = await CreatePlay([player]);
        Assert.Equal([second], Assert.Single((await Plays.GetAsync(play.Identifier)).Players).Faction.ExpansionIdentifiers);

        // Removing an expansion leaves the faction
        await Expansions.DeleteAsync(second);
        Assert.Empty((await Factions.GetAsync(faction.Identifier)).ExpansionIdentifiers);
    }

    [Fact]
    public async Task A_faction_cannot_be_given_an_unknown_expansion()
    {
        await AssertFails(HttpStatusCode.NotFound, "Expansions could not be located", () => Factions.CreateAsync(
            new Post.Faction { Name = "Faction", ExpansionIdentifiers = [Guid.NewGuid()] }));
    }

    [Fact]
    public async Task A_tile_can_belong_to_many_expansions()
    {
        var first = await CreateExpansion("First");
        var second = await CreateExpansion("Second");
        await Tiles.UpdateImageAsync("18", TileTests.Png(TileImage.Width, TileImage.Height));

        await Tiles.UpdateExpansionsAsync("18", [first, second]);
        Assert.Equal(new[] { first, second }.Order(), (await Tiles.GetExpansionsAsync())["18"].Order());

        // Replacing the picture keeps them
        await Tiles.UpdateImageAsync("18", TileTests.Png(TileImage.Width, TileImage.Height));
        Assert.Equal(2, (await Tiles.GetExpansionsAsync())["18"].Count);

        await Tiles.UpdateExpansionsAsync("18", []);
        Assert.False((await Tiles.GetExpansionsAsync()).ContainsKey("18"));

        await AssertFails(HttpStatusCode.NotFound, "Expansions could not be located",
            () => Tiles.UpdateExpansionsAsync("18", [Guid.NewGuid()]));
        await AssertFails(HttpStatusCode.NotFound, null, () => Tiles.UpdateExpansionsAsync("19", [first]));

        await Tiles.UpdateExpansionsAsync("18", [first]);
        await Tiles.DeleteImageAsync("18");
        Assert.False((await Tiles.GetExpansionsAsync()).ContainsKey("18"));
    }

    private async Task<Guid> CreateExpansion(string name)
    {
        return (await Expansions.CreateAsync(new Post.Expansion { Name = name })).Identifier;
    }
}
