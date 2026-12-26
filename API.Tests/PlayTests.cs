using System.Net;
using Hesketh.MecatolArchives.API.Data;
using Xunit;
using Post = Hesketh.MecatolArchives.API.Data.Post;
using Put = Hesketh.MecatolArchives.API.Data.Put;

namespace Hesketh.MecatolArchives.API.Tests;

public sealed class PlayTests(SqliteApiFactory factory) : ApiTest(factory)
{
    private static readonly DateTime Date = new(2024, 5, 6, 18, 30, 0, DateTimeKind.Utc);

    public static TheoryData<string, string> UnknownParts => new()
    {
        { "variant", "Variants could not be located" },
        { "house rule", "House rules could not be located" },
        { "draft plan", "Draft plan could not be located" },
        { "expansion", "Expansions could not be located" },
        { "person", "Player person could not be found" },
        { "faction", "Player faction could not be found" },
        { "colour", "Player colour could not be found" }
    };

    [Fact]
    public async Task Games_are_saved_with_all_of_their_details()
    {
        var variant = await Variants.CreateAsync(new Post.Variant { Name = "Variant" });
        var houseRule = await HouseRules.CreateAsync(new Post.HouseRule { Name = "House rule" });
        var draftPlan = await DraftPlans.CreateAsync(new Post.DraftPlan { Name = "Draft plan" });
        var expansion = await Expansions.CreateAsync(new Post.Expansion { Name = "Expansion" });
        var winner = await CreatePlayer(points: 14, winner: true);
        winner.DraftOrder = 2;
        var eliminated = await CreatePlayer(points: 3, eliminated: true);

        var created = await Plays.CreateAsync(new Post.Play
        {
            UtcDate = Date,
            RulesVersion = 1.5,
            PointGoal = 14,
            Map = "1 2 3",
            VariantIdentifiers = [variant.Identifier],
            HouseRuleIdentifiers = [houseRule.Identifier],
            DraftPlanIdentifier = draftPlan.Identifier,
            ExpansionIdentifiers = [expansion.Identifier],
            Players = [eliminated, winner]
        });

        var play = await Plays.GetAsync(created.Identifier);
        Assert.Equal(Date, play.UtcDate);
        Assert.Equal(1.5, play.RulesVersion);
        Assert.Equal(14u, play.PointGoal);
        Assert.Equal("1 2 3", play.Map);
        Assert.Equivalent(variant, Assert.Single(play.Variants), strict: true);
        Assert.Equivalent(houseRule, Assert.Single(play.HouseRules), strict: true);
        Assert.Equivalent(draftPlan, play.DraftPlan, strict: true);
        Assert.Equivalent(expansion, Assert.Single(play.Expansions), strict: true);
        Assert.Equivalent(new[] { winner, eliminated }, play.Players.Select(x => new Post.Player(x)), strict: true);
    }

    [Fact]
    public async Task Players_are_ordered_by_winner_then_points_with_eliminated_players_last()
    {
        var play = await CreatePlay([
            await CreatePlayer(points: 9, eliminated: true),
            await CreatePlayer(points: 4),
            await CreatePlayer(points: 10),
            await CreatePlayer(points: 8, winner: true)
        ]);

        Assert.Equal([8u, 10u, 4u, 9u], (await Plays.GetAsync(play.Identifier)).Players.Select(x => x.Points));
    }

    [Fact]
    public async Task The_winner_is_first_when_no_points_were_recorded()
    {
        var play = await CreatePlay([
            await CreatePlayer(),
            await CreatePlayer(),
            await CreatePlayer(winner: true)
        ]);

        // Only those that come from a draft start out in progress
        Assert.Equal(PlayStatus.Finished, play.Status);
        Assert.Equal([true, false, false], (await Plays.GetAsync(play.Identifier)).Players.Select(x => x.Winner));
    }

    [Fact]
    public async Task Games_can_be_changed()
    {
        var oldVariant = await Variants.CreateAsync(new Post.Variant { Name = "Old" });
        var newVariant = await Variants.CreateAsync(new Post.Variant { Name = "New" });
        var expansion = await Expansions.CreateAsync(new Post.Expansion { Name = "Expansion" });
        var kept = await CreatePlayer(points: 1);
        var play = await CreatePlay([kept, await CreatePlayer(points: 2)], oldVariant, expansion);
        kept.Points = 12;
        kept.Winner = true;
        var added = await CreatePlayer(points: 5);

        await Plays.UpdateAsync(new Put.Play
        {
            Identifier = play.Identifier,
            UtcDate = Date,
            RulesVersion = 2,
            PointGoal = 12,
            Map = "4 5 6",
            VariantIdentifiers = [newVariant.Identifier],
            Players = [kept, added]
        });

        var saved = await Plays.GetAsync(play.Identifier);
        Assert.Equal(Date, saved.UtcDate);
        Assert.Equal(2, saved.RulesVersion);
        Assert.Equal(12u, saved.PointGoal);
        Assert.Equal("4 5 6", saved.Map);
        Assert.Equal(newVariant.Identifier, Assert.Single(saved.Variants).Identifier);
        Assert.Empty(saved.Expansions);
        Assert.Equivalent(new[] { kept, added }, saved.Players.Select(x => new Post.Player(x)), strict: true);
    }

    [Fact]
    public async Task House_rules_and_the_draft_plan_can_be_changed_and_removed()
    {
        var houseRule = await HouseRules.CreateAsync(new Post.HouseRule { Name = "House rule" });
        var draftPlan = await DraftPlans.CreateAsync(new Post.DraftPlan { Name = "Draft plan" });
        var other = await DraftPlans.CreateAsync(new Post.DraftPlan { Name = "Other" });
        var play = await CreatePlay([await CreatePlayer()]);
        Assert.Null(play.DraftPlan);
        Assert.Empty(play.HouseRules);

        foreach (var plan in new[] { draftPlan, other })
        {
            await Plays.UpdateAsync(new Put.Play(play)
            {
                HouseRuleIdentifiers = [houseRule.Identifier],
                DraftPlanIdentifier = plan.Identifier
            });
            play = await Plays.GetAsync(play.Identifier);
            Assert.Equal(plan.Identifier, play.DraftPlan?.Identifier);
            Assert.Equal(houseRule.Identifier, Assert.Single(play.HouseRules).Identifier);
        }

        // Everything is kept when a game is sent back as it was
        await Plays.UpdateAsync(new Put.Play(play));
        Assert.Equivalent(play.DraftPlan, (await Plays.GetAsync(play.Identifier)).DraftPlan, strict: true);

        await Plays.UpdateAsync(new Put.Play(play) { HouseRuleIdentifiers = [], DraftPlanIdentifier = null });
        play = await Plays.GetAsync(play.Identifier);
        Assert.Null(play.DraftPlan);
        Assert.Empty(play.HouseRules);
    }

    [Theory]
    [MemberData(nameof(UnknownParts))]
    public async Task Games_with_unknown_parts_are_not_saved(string unknown, string message)
    {
        var existing = await CreatePlay([await CreatePlayer(points: 7)], date: Date);
        var count = (await Plays.GetAsync()).Count();
        var player = await CreatePlayer(points: 8);
        Guid[] missing = [Guid.NewGuid()];
        if (unknown == "person") player.PersonIdentifier = missing[0];
        if (unknown == "faction") player.FactionIdentifier = missing[0];
        if (unknown == "colour") player.ColourIdentifier = missing[0];

        await AssertFails(HttpStatusCode.NotFound, message, () => Plays.CreateAsync(new Post.Play
        {
            VariantIdentifiers = unknown == "variant" ? missing : [],
            HouseRuleIdentifiers = unknown == "house rule" ? missing : [],
            DraftPlanIdentifier = unknown == "draft plan" ? missing[0] : null,
            ExpansionIdentifiers = unknown == "expansion" ? missing : [],
            Players = [player]
        }));
        await AssertFails(HttpStatusCode.NotFound, message, () => Plays.UpdateAsync(new Put.Play
        {
            Identifier = existing.Identifier,
            VariantIdentifiers = unknown == "variant" ? missing : [],
            HouseRuleIdentifiers = unknown == "house rule" ? missing : [],
            DraftPlanIdentifier = unknown == "draft plan" ? missing[0] : null,
            ExpansionIdentifiers = unknown == "expansion" ? missing : [],
            Players = [player]
        }));

        Assert.Equal(count, (await Plays.GetAsync()).Count());
        var saved = await Plays.GetAsync(existing.Identifier);
        Assert.Equal(Date, saved.UtcDate);
        Assert.Equivalent(existing.Players, saved.Players, strict: true);
    }

    [Fact]
    public async Task Missing_games_are_not_found()
    {
        await AssertFails(HttpStatusCode.NotFound, "Play could not be located",
            () => Plays.UpdateAsync(new Put.Play { Identifier = Guid.NewGuid() }));
        await AssertFails(HttpStatusCode.NotFound, null, () => Plays.DeleteAsync(Guid.NewGuid()));
    }

    [Fact]
    public async Task Games_are_listed_newest_first_and_by_person_or_faction()
    {
        var ada = await CreatePlayer();
        var grace = await CreatePlayer();
        var old = await CreatePlay([ada, grace], date: Date);
        var newest = await CreatePlay([ada], date: Date.AddDays(2));
        var middle = await CreatePlay([grace], date: Date.AddDays(1));
        Guid[] all = [newest.Identifier, middle.Identifier, old.Identifier];

        Assert.Equal(all, (await Plays.GetAsync()).Select(x => x.Identifier).Where(x => all.Contains(x)));

        var person = await Plays.GetPersonsPlaysAsync(ada.PersonIdentifier);
        Assert.Equal([newest.Identifier, old.Identifier], person.Select(x => x.Identifier));
        var faction = await Plays.GetFactionsPlaysAsync(grace.FactionIdentifier);
        Assert.Equal([middle.Identifier, old.Identifier], faction.Select(x => x.Identifier));

        // Everybody in the game is included, not only the person or faction asked for
        Assert.Equal(2, person.Last().Players.Count);
        Assert.Equal(2, faction.Last().Players.Count);

        Assert.Empty(await Plays.GetPersonsPlaysAsync(Guid.NewGuid()));
        Assert.Empty(await Plays.GetFactionsPlaysAsync(Guid.NewGuid()));
    }

    [Fact]
    public async Task Games_can_be_filtered()
    {
        var expansion = await Expansions.CreateAsync(new Post.Expansion { Name = "Expansion" });
        var ada = await CreatePlayer();
        var grace = await CreatePlayer();
        // Games without a winner are still listed, unlike in statistics
        var alone = await CreatePlay([ada], date: Date);
        var together = await CreatePlay([ada, grace], expansion: expansion, date: Date.AddDays(1));
        var other = await CreatePlay([grace], date: Date.AddDays(2));

        await AssertFound([other, together, alone], new PlayFilter());
        await AssertFound([together, alone], new PlayFilter { WithPeople = [ada.PersonIdentifier] });
        await AssertFound([together], new PlayFilter { WithPeople = [ada.PersonIdentifier, grace.PersonIdentifier] });
        await AssertFound([other], new PlayFilter { WithoutPeople = [ada.PersonIdentifier] });
        await AssertFound([other, alone], new PlayFilter { PlayerCounts = [1] });
        await AssertFound([together, alone], new PlayFilter { WithFactions = [ada.FactionIdentifier] });
        await AssertFound([together],
            new PlayFilter { WithFactions = [ada.FactionIdentifier, grace.FactionIdentifier] });
        await AssertFound([other], new PlayFilter { WithoutFactions = [ada.FactionIdentifier] });
        await AssertFound([], new PlayFilter { WithoutFactions = [ada.FactionIdentifier, grace.FactionIdentifier] });
        await AssertFound([together], new PlayFilter { WithExpansions = [expansion.Identifier] });
        await AssertFound([other, alone], new PlayFilter { WithoutExpansions = [expansion.Identifier] });
        await AssertFound([alone], new PlayFilter { PlayerCounts = [1], WithPeople = [ada.PersonIdentifier] });

        async Task AssertFound(Play[] expected, PlayFilter filter)
        {
            Guid[] all = [alone.Identifier, together.Identifier, other.Identifier];
            var found = await Plays.GetAsync(filter);
            Assert.Equal(expected.Select(x => x.Identifier),
                found.Select(x => x.Identifier).Where(x => all.Contains(x)));
            // Everybody in the game is still included
            Assert.All(found.Where(x => x.Identifier == together.Identifier), x => Assert.Equal(2, x.Players.Count));
        }
    }

    [Fact]
    public async Task Deleting_a_game_keeps_everything_it_used()
    {
        var variant = await Variants.CreateAsync(new Post.Variant { Name = "Variant" });
        var player = await CreatePlayer();
        var play = await CreatePlay([player], variant);

        await Plays.DeleteAsync(play);

        await AssertFails(HttpStatusCode.NotFound, null, () => Plays.GetAsync(play.Identifier));
        Assert.Empty(await Plays.GetPersonsPlaysAsync(player.PersonIdentifier));
        await People.GetAsync(player.PersonIdentifier);
        await Factions.GetAsync(player.FactionIdentifier);
        await Colours.GetAsync(player.ColourIdentifier);
        await Variants.GetAsync(variant.Identifier);
    }
}
