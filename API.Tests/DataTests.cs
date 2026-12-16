using System.Net;
using System.Net.Http.Json;
using Hesketh.MecatolArchives.API.Client.Clients;
using Hesketh.MecatolArchives.DB;
using Microsoft.Extensions.DependencyInjection;
using Xunit;
using Post = Hesketh.MecatolArchives.API.Data.Post;
using Put = Hesketh.MecatolArchives.API.Data.Put;

namespace Hesketh.MecatolArchives.API.Tests;

/// <summary>
/// Cases that have previously lost data, crashed or given the wrong statistics
/// </summary>
public sealed class DataTests(SqliteApiFactory factory) : ApiTest(factory)
{
    [Fact]
    public async Task New_people_are_saved_with_their_default_colour()
    {
        var colour = await CreateColour();

        var created = await People.CreateAsync(new Post.Person { Name = "Ada", DefaultColourId = colour.Identifier });

        var saved = await People.GetAsync(created.Identifier);
        Assert.Equal("Ada", saved.Name);
        Assert.Equal(colour.Identifier, saved.DefaultColour?.Identifier);
    }

    [Fact]
    public async Task Things_used_in_a_game_can_not_be_deleted()
    {
        var variant = await Variants.CreateAsync(new Post.Variant { Name = "Variant" });
        var expansion = await Expansions.CreateAsync(new Post.Expansion { Name = "Expansion" });
        var houseRule = await HouseRules.CreateAsync(new Post.HouseRule { Name = "House rule" });
        var draftPlan = await DraftPlans.CreateAsync(new Post.DraftPlan { Name = "Draft plan" });
        var play = await CreatePlay([await CreatePlayer()], variant, expansion);
        await Plays.UpdateAsync(new Put.Play(play)
        {
            HouseRuleIdentifiers = [houseRule.Identifier],
            DraftPlanIdentifier = draftPlan.Identifier
        });
        var player = play.Players.Single();

        await AssertFails(HttpStatusCode.Conflict, "It is used in 1 game", () => People.DeleteAsync(player.Person.Identifier));
        await AssertFails(HttpStatusCode.Conflict, "It is used in 1 game", () => Factions.DeleteAsync(player.Faction.Identifier));
        await AssertFails(HttpStatusCode.Conflict, "It is used in 1 game", () => Colours.DeleteAsync(player.Colour.Identifier));
        await AssertFails(HttpStatusCode.Conflict, "It is used in 1 game", () => Variants.DeleteAsync(variant.Identifier));
        await AssertFails(HttpStatusCode.Conflict, "It is used in 1 game", () => HouseRules.DeleteAsync(houseRule.Identifier));
        await AssertFails(HttpStatusCode.Conflict, "It is used in 1 game", () => DraftPlans.DeleteAsync(draftPlan.Identifier));
        await AssertFails(HttpStatusCode.Conflict, "It is used in 1 game", () => Expansions.DeleteAsync(expansion.Identifier));

        var saved = await Plays.GetAsync(play.Identifier);
        Assert.Single(saved.Players);
        Assert.Single(saved.Variants);
        Assert.Single(saved.HouseRules);
        Assert.NotNull(saved.DraftPlan);
        Assert.Single(saved.Expansions);

        // They can be deleted once the game is gone
        await Plays.DeleteAsync(play.Identifier);
        await People.DeleteAsync(player.Person.Identifier);
        await Factions.DeleteAsync(player.Faction.Identifier);
        await Colours.DeleteAsync(player.Colour.Identifier);
        await Variants.DeleteAsync(variant.Identifier);
        await HouseRules.DeleteAsync(houseRule.Identifier);
        await DraftPlans.DeleteAsync(draftPlan.Identifier);
        await Expansions.DeleteAsync(expansion.Identifier);
    }

    [Fact]
    public async Task Default_colours_can_not_be_deleted()
    {
        var colour = await CreateColour();
        await People.CreateAsync(new Post.Person { Name = "Ada", DefaultColourId = colour.Identifier });

        await AssertFails(HttpStatusCode.Conflict, "It is the default colour of 1 person",
            () => Colours.DeleteAsync(colour.Identifier));
    }

    [Theory]
    [InlineData("Ada ", "A")]
    [InlineData("Ada  Lovelace", "AL")]
    [InlineData(" Ada Lovelace", "AL")]
    public async Task Extra_spaces_in_a_name_are_ignored(string name, string initials)
    {
        var person = await People.CreateAsync(new Post.Person { Name = name });

        // Initials are worked out again by the client, so this reads what the API sent
        var saved = await Http.GetFromJsonAsync<Dictionary<string, object?>>($"people/{person.Identifier}",
            TestContext.Current.CancellationToken);
        Assert.Equal(initials, saved!["initials"]?.ToString());
    }

    [Fact]
    public async Task Draft_order_is_saved()
    {
        var player = await CreatePlayer();
        player.DraftOrder = 4;

        var play = await CreatePlay([player]);

        Assert.Equal(4u, (await Plays.GetAsync(play.Identifier)).Players.Single().DraftOrder);
    }

    [Fact]
    public async Task Games_need_a_point_goal()
    {
        var play = await CreatePlay([await CreatePlayer()]);

        var create = await Assert.ThrowsAsync<ApiException>(() => Plays.CreateAsync(new Post.Play { PointGoal = 0 }));
        var update = await Assert.ThrowsAsync<ApiException>(() => Plays.UpdateAsync(new Put.Play(play) { PointGoal = 0 }));

        Assert.Equal("The point goal must be at least 1", create.Message);
        Assert.Equal("The point goal must be at least 1", update.Message);
    }

    [Fact]
    public async Task Statistics_work_with_old_games_that_have_no_point_goal()
    {
        var play = await CreatePlay([await CreatePlayer(points: 5, winner: true)]);
        using (var scope = Factory.Services.CreateScope())
        {
            var db = scope.ServiceProvider.GetRequiredService<MecatolArchivesDbContext>();
            (await db.Plays.FindAsync([play.Identifier], TestContext.Current.CancellationToken))!.PointGoal = 0;
            await db.SaveChangesAsync(TestContext.Current.CancellationToken);
        }

        var person = play.Players.Single().Person.Identifier;
        var statistics = (await Statistics.GetPeopleStatistics()).Stats.Single(x => x.LinkedIdentifier == person);
        Assert.Equal(1, statistics.Wins);
        Assert.Equal(0, statistics.ScoredPlays);
        Assert.Equal(0, statistics.PointPercentage);
    }

    [Fact]
    public async Task Eliminated_players_do_not_score_points()
    {
        var play = await CreatePlay([
            await CreatePlayer(points: 10, winner: true),
            await CreatePlayer(points: 5, eliminated: true)
        ]);

        var person = play.Players.Single(x => x.Eliminated).Person.Identifier;
        var statistics = (await Statistics.GetPeopleStatistics()).Stats.Single(x => x.LinkedIdentifier == person);
        Assert.Equal(1, statistics.Plays);
        Assert.Equal(0, statistics.PointPercentage);
    }

    [Fact]
    public async Task Hidden_people_are_not_listed_for_a_faction_but_count_towards_it()
    {
        var hidden = await CreatePlayer(points: 10, winner: true, hidePerson: true);
        var visible = await CreatePlayer(points: 5);
        visible.FactionIdentifier = hidden.FactionIdentifier;
        await CreatePlay([hidden, visible]);

        var statistics = await Statistics.GetFactionPeopleStatistics(hidden.FactionIdentifier);

        Assert.Equal(visible.PersonIdentifier, Assert.Single(statistics.Stats).LinkedIdentifier);
        Assert.Equal(2, statistics.Overall.Plays);
        Assert.Equal(1, statistics.Overall.Wins);
        Assert.Equal(75, statistics.Overall.PointPercentage);
    }

    [Fact]
    public async Task A_missing_game_is_not_found()
    {
        var exception = await Assert.ThrowsAsync<ApiException>(() => Plays.GetAsync(Guid.NewGuid()));

        Assert.Equal(HttpStatusCode.NotFound, exception.StatusCode);
    }
}
