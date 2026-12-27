using System.Net;
using System.Net.Http.Headers;
using System.Net.Http.Json;
using Hesketh.MecatolArchives.API.Auth;
using Hesketh.MecatolArchives.API.Client.Clients;
using Hesketh.MecatolArchives.API.Data;
using Xunit;
using Post = Hesketh.MecatolArchives.API.Data.Post;

namespace Hesketh.MecatolArchives.API.Tests;

/// <summary>
/// Covers the types that only have their own values: colours, expansions, variants, house rules, draft plans and factions
/// </summary>
public sealed class CrudTests(SqliteApiFactory factory) : ApiTest(factory)
{
    [Fact]
    public Task Colours_can_be_managed()
    {
        return CheckCrud(Colours, x => x.Name,
            name => new Post.Colour { Name = name, Hex = "#112233" },
            id => new Colour { Identifier = id, Name = "Changed", Hex = "#445566" });
    }

    [Fact]
    public Task Expansions_can_be_managed()
    {
        return CheckCrud(Expansions, x => x.Name,
            name => new Post.Expansion { Name = name },
            id => new Expansion { Identifier = id, Name = "Changed" });
    }

    [Fact]
    public async Task Expansions_can_be_hidden()
    {
        var expansion = await Expansions.CreateAsync(new Post.Expansion { Name = "Old", Hidden = true });
        Assert.True((await Expansions.GetAsync(expansion.Identifier)).Hidden);

        expansion.Hidden = false;
        await Expansions.UpdateAsync(expansion);
        Assert.False((await Expansions.GetAsync(expansion.Identifier)).Hidden);
    }

    [Fact]
    public Task Variants_can_be_managed()
    {
        return CheckCrud(Variants, x => x.Name,
            name => new Post.Variant { Name = name },
            id => new Variant { Identifier = id, Name = "Changed" });
    }

    [Fact]
    public Task House_rules_can_be_managed()
    {
        return CheckCrud(HouseRules, x => x.Name,
            name => new Post.HouseRule { Name = name },
            id => new HouseRule { Identifier = id, Name = "Changed" });
    }

    [Fact]
    public Task Draft_plans_can_be_managed()
    {
        return CheckCrud(DraftPlans, x => x.Name,
            name => new Post.DraftPlan { Name = name },
            id => new DraftPlan { Identifier = id, Name = "Changed" });
    }

    [Fact]
    public Task Factions_can_be_managed()
    {
        return CheckCrud(Factions, x => x.Name,
            name => new Post.Faction { Name = name, Link = "https://example.com/1", HideFromStatistics = true },
            id => new Faction { Identifier = id, Name = "Changed", Link = "https://example.com/2" });
    }

    [Theory]
    [InlineData("agendas")]
    [InlineData("colours")]
    [InlineData("expansions")]
    [InlineData("variants")]
    [InlineData("house-rules")]
    [InlineData("galactic-events")]
    [InlineData("public-objectives")]
    [InlineData("secret-objectives")]
    [InlineData("draft-plans")]
    [InlineData("factions")]
    [InlineData("people")]
    public async Task A_name_is_required(string path)
    {
        foreach (var method in new[] { HttpMethod.Post, HttpMethod.Put })
        foreach (var name in new[] { null, "", " " })
        {
            using var request = new HttpRequestMessage(method, path);
            request.Headers.Authorization =
                new AuthenticationHeaderValue("Bearer", ApiFactory.CreateToken([AuthPolicies.AdminRole]));
            request.Content = JsonContent.Create(new { identifier = Guid.NewGuid(), name, hex = "#ffffff" });

            using var response = await Http.SendAsync(request, TestContext.Current.CancellationToken);

            Assert.Equal(HttpStatusCode.BadRequest, response.StatusCode);
            Assert.Contains("Name", await response.Content.ReadAsStringAsync(TestContext.Current.CancellationToken));
        }
    }

    [Fact]
    public async Task An_invalid_identifier_is_rejected()
    {
        using var response = await Http.GetAsync("variants/abc", TestContext.Current.CancellationToken);

        Assert.Equal(HttpStatusCode.BadRequest, response.StatusCode);
    }

    private static async Task CheckCrud<TGet, TPut, TPost>(EntityClient<TGet, TPut, TPost> client,
        Func<TGet, string> getName, Func<string, TPost> create, Func<Guid, TPut> update)
        where TGet : IEntity
        where TPut : IEntity
    {
        // Created out of order to check the list is sorted
        var second = await client.CreateAsync(create("Test B"));
        var first = await client.CreateAsync(create("Test A"));
        Assert.NotEqual(Guid.Empty, first.Identifier);
        Assert.Equivalent(create("Test A"), first);

        Assert.Equivalent(first, await client.GetAsync(first.Identifier), strict: true);
        Assert.Equal([first.Identifier, second.Identifier],
            (await client.GetAsync()).Where(x => getName(x).StartsWith("Test ")).Select(x => x.Identifier));

        var change = update(first.Identifier);
        Assert.Equivalent(change, await client.UpdateAsync(change), strict: true);
        Assert.Equivalent(change, await client.GetAsync(first.Identifier), strict: true);
        Assert.Equivalent(second, await client.GetAsync(second.Identifier), strict: true);

        await client.DeleteAsync(first);
        await AssertFails(HttpStatusCode.NotFound, null, () => client.GetAsync(first.Identifier));
        await AssertFails(HttpStatusCode.NotFound, null, () => client.UpdateAsync(change));
        await AssertFails(HttpStatusCode.NotFound, null, () => client.DeleteAsync(first.Identifier));
        Assert.Equivalent(second, await client.GetAsync(second.Identifier), strict: true);
    }
}
