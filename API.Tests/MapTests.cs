using System.Net;
using Hesketh.MecatolArchives.API.Auth;
using Hesketh.MecatolArchives.API.Client.Clients;
using Hesketh.MecatolArchives.API.Data;
using Hesketh.MecatolArchives.DB;
using Microsoft.Extensions.DependencyInjection;
using Xunit;
using Post = Hesketh.MecatolArchives.API.Data.Post;
using Tile = Hesketh.MecatolArchives.DB.Models.Tile;

namespace Hesketh.MecatolArchives.API.Tests;

public sealed class MapTests(SqliteApiFactory factory) : ApiTest(factory)
{
    private IServiceProvider AdminClients => CreateClients(ApiFactory.CreateToken([AuthPolicies.AdminRole]));
    private MapClient Maps => AdminClients.GetRequiredService<MapClient>();
    private TileClient Tiles => AdminClients.GetRequiredService<TileClient>();

    private async Task AddTile(string number)
    {
        using var scope = Factory.Services.CreateScope();
        var db = scope.ServiceProvider.GetRequiredService<MecatolArchivesDbContext>();
        if (await db.Tiles.FindAsync(number) != null) return;

        db.Tiles.Add(new Tile { Number = number, Content = [1], ContentType = "image/png" });
        await db.SaveChangesAsync();
    }

    private static Post.Map NewMap(string tiles = "{18} 901 902") => new()
    {
        Name = "Map",
        Description = "A description",
        PlayerCount = 6,
        Tiles = tiles
    };

    [Fact]
    public async Task Maps_can_be_managed()
    {
        var created = await Maps.CreateAsync(NewMap("{18} 903 904"));
        Assert.Empty(created.ExpansionIdentifiers);

        created.Name = "Changed";
        created.Description = null;
        created.PlayerCount = 4;
        created.Tiles = "{18} 904";
        created.Tags = ["Balanced", "Large"];
        await Maps.UpdateAsync(created);
        Assert.Equivalent(created, await Maps.GetAsync(created.Identifier), strict: true);
        Assert.Contains(await Maps.GetAsync(), x => x.Identifier == created.Identifier);

        await Maps.DeleteAsync(created.Identifier);
        await AssertFails(HttpStatusCode.NotFound, null, () => Maps.GetAsync(created.Identifier));
    }

    [Fact]
    public async Task Hyperlanes_stay_turned_in_saved_maps()
    {
        const string tiles = "{18} 83A2 500-4 905";
        var created = await Maps.CreateAsync(NewMap(tiles));

        Assert.Equal(tiles, (await Maps.GetAsync(created.Identifier)).Tiles);
    }

    [Fact]
    public async Task The_expansions_of_a_map_follow_those_of_its_tiles()
    {
        await AddTile("901");
        await AddTile("902");
        var first = await Expansions.CreateAsync(new Post.Expansion { Name = "First" });
        var second = await Expansions.CreateAsync(new Post.Expansion { Name = "Second" });
        await Tiles.UpdateExpansionsAsync("901", [first.Identifier]);
        // Comes with either, so needs nothing more
        await Tiles.UpdateExpansionsAsync("902", [first.Identifier, second.Identifier]);

        var map = await Maps.CreateAsync(NewMap());
        Assert.Equal([first.Identifier], map.ExpansionIdentifiers);

        await Tiles.UpdateExpansionsAsync("902", [second.Identifier]);
        Assert.Equivalent(new[] { first.Identifier, second.Identifier },
            (await Maps.GetAsync(map.Identifier)).ExpansionIdentifiers, strict: true);

        await Tiles.DeleteImageAsync("902");
        Assert.Equal([first.Identifier], (await Maps.GetAsync(map.Identifier)).ExpansionIdentifiers);

        await Maps.DeleteAsync(map.Identifier);
    }

    [Fact]
    public async Task Tags_are_shared_between_maps()
    {
        var first = NewMap();
        first.Tags = ["  Two   words ", "Shared", "shared", " "];
        var created = await Maps.CreateAsync(first);
        Assert.Equal(["Shared", "Two words"], created.Tags);

        // The spelling of one that is only on this map can be changed
        created.Tags = ["SHARED"];
        created = await Maps.UpdateAsync(created);
        Assert.Equal(["SHARED"], created.Tags);

        var second = NewMap();
        second.Tags = ["shared", "Other"];
        var other = await Maps.CreateAsync(second);
        Assert.Equal(["Other", "SHARED"], (await Maps.GetAsync(other.Identifier)).Tags);

        await Maps.DeleteAsync(created.Identifier);
        await Maps.DeleteAsync(other.Identifier);
    }

    [Fact]
    public async Task Too_many_or_too_long_tags_are_refused()
    {
        var map = NewMap();
        map.Tags = [new string('a', MapTags.MaxLength + 1)];
        await AssertFails(HttpStatusCode.BadRequest, "Tags must be no longer than 50 characters",
            () => Maps.CreateAsync(map));

        map.Tags = Enumerable.Range(0, MapTags.MaxCount + 1).Select(x => x.ToString()).ToList();
        await AssertFails(HttpStatusCode.BadRequest, null, () => Maps.CreateAsync(map));
    }

    [Theory]
    [InlineData("", new[] { "Balanced", "Large", "Unbalanced" })]
    [InlineData("bal", new[] { "Balanced", "Unbalanced", "bal" })]
    [InlineData(" balanced ", new[] { "Balanced", "Unbalanced" })]
    [InlineData("new one", new[] { "new one" })]
    [InlineData("chosen", new string[0])]
    public void Existing_tags_are_suggested_before_a_new_one(string typed, string[] expected)
    {
        Assert.Equal(expected, MapTags.Suggest(typed, ["Unbalanced", "Large", "Balanced", "Chosen"], ["Chosen"]));
    }

    [Fact]
    public async Task What_is_not_a_map_is_refused()
    {
        await AssertFails(HttpStatusCode.BadRequest, "That is not a map string",
            () => Maps.CreateAsync(NewMap("not a map!")));

        var map = NewMap();
        map.PlayerCount = 9;
        await AssertFails(HttpStatusCode.BadRequest, null, () => Maps.CreateAsync(map));
    }
}
