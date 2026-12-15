using System.Net;
using System.Net.Http.Headers;
using System.Net.Http.Json;
using Hesketh.MecatolArchives.API.Auth;
using Hesketh.MecatolArchives.API.Client.Auth;
using Hesketh.MecatolArchives.API.Client.Clients;
using Hesketh.MecatolArchives.API.Data;
using Hesketh.MecatolArchives.DB;
using Microsoft.Extensions.DependencyInjection;
using Xunit;
using Post = Hesketh.MecatolArchives.API.Data.Post;
using Put = Hesketh.MecatolArchives.API.Data.Put;

namespace Hesketh.MecatolArchives.API.Tests;

/// <summary>
/// Uses the same client as the website, logged in as an admin
/// </summary>
public sealed class DataTests : IClassFixture<ApiFactory>
{
    private readonly ApiFactory _factory;
    private readonly HttpClient _http;
    private readonly PersonClient _people;
    private readonly FactionClient _factions;
    private readonly ColourClient _colours;
    private readonly VariantClient _variants;
    private readonly ExpansionClient _expansions;
    private readonly AchievementClient _achievements;
    private readonly PlayClient _plays;
    private readonly StatisticClient _statistics;

    public DataTests(ApiFactory factory)
    {
        _factory = factory;
        _http = factory.CreateClient();
        var auth = new AdminHeaderProvider();
        _people = new PersonClient(_http, auth);
        _factions = new FactionClient(_http, auth);
        _colours = new ColourClient(_http, auth);
        _variants = new VariantClient(_http, auth);
        _expansions = new ExpansionClient(_http, auth);
        _achievements = new AchievementClient(_http, auth);
        _plays = new PlayClient(_http, auth);
        _statistics = new StatisticClient(_http, auth);
    }

    [Fact]
    public async Task New_people_are_saved_with_their_default_colour()
    {
        var colour = await CreateColour();

        var created = await _people.CreateAsync(new Post.Person { Name = "Ada", DefaultColourId = colour.Identifier });

        var saved = await _people.GetAsync(created.Identifier);
        Assert.Equal("Ada", saved.Name);
        Assert.Equal(colour.Identifier, saved.DefaultColour?.Identifier);
    }

    [Fact]
    public async Task Things_used_in_a_game_can_not_be_deleted()
    {
        var variant = await _variants.CreateAsync(new Post.Variant { Name = "Variant" });
        var expansion = await _expansions.CreateAsync(new Post.Expansion { Name = "Expansion" });
        var play = await CreatePlay([await CreatePlayer()], variant, expansion);
        var player = play.Players.Single();

        await AssertConflict("It is used in 1 game", () => _people.DeleteAsync(player.Person.Identifier));
        await AssertConflict("It is used in 1 game", () => _factions.DeleteAsync(player.Faction.Identifier));
        await AssertConflict("It is used in 1 game", () => _colours.DeleteAsync(player.Colour.Identifier));
        await AssertConflict("It is used in 1 game", () => _variants.DeleteAsync(variant.Identifier));
        await AssertConflict("It is used in 1 game", () => _expansions.DeleteAsync(expansion.Identifier));

        var saved = await _plays.GetAsync(play.Identifier);
        Assert.Single(saved.Players);
        Assert.Single(saved.Variants);
        Assert.Single(saved.Expansions);

        // They can be deleted once the game is gone
        await _plays.DeleteAsync(play.Identifier);
        await _people.DeleteAsync(player.Person.Identifier);
        await _factions.DeleteAsync(player.Faction.Identifier);
        await _colours.DeleteAsync(player.Colour.Identifier);
        await _variants.DeleteAsync(variant.Identifier);
        await _expansions.DeleteAsync(expansion.Identifier);
    }

    [Fact]
    public async Task Default_colours_and_earned_achievements_can_not_be_deleted()
    {
        var colour = await CreateColour();
        var achievement = await _achievements.CreateAsync(new Post.Achievement { Name = "First", Condition = "Win" });
        var person = await _people.CreateAsync(new Post.Person { Name = "Ada", DefaultColourId = colour.Identifier });
        await _people.GrantAchievementAsync(person.Identifier, achievement.Identifier);

        await AssertConflict("It is the default colour of 1 person", () => _colours.DeleteAsync(colour.Identifier));
        await AssertConflict("It has been earned by 1 person", () => _achievements.DeleteAsync(achievement.Identifier));
    }

    [Theory]
    [InlineData("Ada ", "A")]
    [InlineData("Ada  Lovelace", "AL")]
    [InlineData(" Ada Lovelace", "AL")]
    public async Task Extra_spaces_in_a_name_are_ignored(string name, string initials)
    {
        var person = await _people.CreateAsync(new Post.Person { Name = name });

        // Initials are worked out again by the client, so this reads what the API sent
        var saved = await _http.GetFromJsonAsync<Dictionary<string, object?>>($"people/{person.Identifier}",
            TestContext.Current.CancellationToken);
        Assert.Equal(initials, saved!["initials"]?.ToString());
    }

    [Fact]
    public async Task Draft_order_is_saved()
    {
        var player = await CreatePlayer();
        player.DraftOrder = 4;

        var play = await CreatePlay([player]);

        Assert.Equal(4u, (await _plays.GetAsync(play.Identifier)).Players.Single().DraftOrder);
    }

    [Fact]
    public async Task Games_need_a_point_goal()
    {
        var play = await CreatePlay([await CreatePlayer()]);

        var create = await Assert.ThrowsAsync<ApiException>(() => _plays.CreateAsync(new Post.Play { PointGoal = 0 }));
        var update = await Assert.ThrowsAsync<ApiException>(() => _plays.UpdateAsync(new Put.Play(play) { PointGoal = 0 }));

        Assert.Equal("The point goal must be at least 1", create.Message);
        Assert.Equal("The point goal must be at least 1", update.Message);
    }

    [Fact]
    public async Task Statistics_work_with_old_games_that_have_no_point_goal()
    {
        var play = await CreatePlay([await CreatePlayer(points: 5, winner: true)]);
        using (var scope = _factory.Services.CreateScope())
        {
            var db = scope.ServiceProvider.GetRequiredService<MecatolArchivesDbContext>();
            (await db.Plays.FindAsync([play.Identifier], TestContext.Current.CancellationToken))!.PointGoal = 0;
            await db.SaveChangesAsync(TestContext.Current.CancellationToken);
        }

        var person = play.Players.Single().Person.Identifier;
        var statistics = (await _statistics.GetPeopleStatistics()).Stats.Single(x => x.LinkedIdentifier == person);
        Assert.Equal(1, statistics.Wins);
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
        var statistics = (await _statistics.GetPeopleStatistics()).Stats.Single(x => x.LinkedIdentifier == person);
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

        var statistics = await _statistics.GetFactionPeopleStatistics(hidden.FactionIdentifier);

        Assert.Equal(visible.PersonIdentifier, Assert.Single(statistics.Stats).LinkedIdentifier);
        Assert.Equal(2, statistics.Overall.Plays);
        Assert.Equal(1, statistics.Overall.Wins);
        Assert.Equal(75, statistics.Overall.PointPercentage);
    }

    [Fact]
    public async Task A_missing_game_is_not_found()
    {
        var exception = await Assert.ThrowsAsync<ApiException>(() => _plays.GetAsync(Guid.NewGuid()));

        Assert.Equal(HttpStatusCode.NotFound, exception.StatusCode);
    }

    private static async Task AssertConflict(string message, Func<Task> action)
    {
        var exception = await Assert.ThrowsAsync<ApiException>(action);
        Assert.Equal(HttpStatusCode.Conflict, exception.StatusCode);
        Assert.Equal(message, exception.Message);
    }

    private Task<Colour> CreateColour()
    {
        return _colours.CreateAsync(new Post.Colour { Name = "Red", Hex = "#ff0000" });
    }

    private async Task<Post.Player> CreatePlayer(uint points = 0, bool winner = false, bool eliminated = false,
        bool hidePerson = false)
    {
        var person = await _people.CreateAsync(new Post.Person { Name = "Player", HideFromStatistics = hidePerson });
        var faction = await _factions.CreateAsync(new Post.Faction { Name = "Faction" });
        var colour = await CreateColour();

        return new Post.Player
        {
            PersonIdentifier = person.Identifier,
            FactionIdentifier = faction.Identifier,
            ColourIdentifier = colour.Identifier,
            Points = points,
            Winner = winner,
            Eliminated = eliminated
        };
    }

    private Task<Play> CreatePlay(Post.Player[] players, Variant? variant = null, Expansion? expansion = null)
    {
        return _plays.CreateAsync(new Post.Play
        {
            Players = players,
            VariantIdentifiers = variant == null ? [] : [variant.Identifier],
            ExpansionIdentifiers = expansion == null ? [] : [expansion.Identifier]
        });
    }

    private sealed class AdminHeaderProvider : IAuthHeaderProvider
    {
        public Task<AuthenticationHeaderValue> GetHeaderAsync()
        {
            return Task.FromResult(new AuthenticationHeaderValue("Bearer",
                ApiFactory.CreateToken([AuthPolicies.AdminRole])));
        }
    }
}
