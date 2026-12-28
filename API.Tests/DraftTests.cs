using System.Net;
using Hesketh.MecatolArchives.API.Auth;
using Hesketh.MecatolArchives.API.Client.Clients;
using Hesketh.MecatolArchives.API.Data;
using Hesketh.MecatolArchives.DB;
using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.DependencyInjection;
using Xunit;
using Post = Hesketh.MecatolArchives.API.Data.Post;
using Tile = Hesketh.MecatolArchives.DB.Models.Tile;
using TilePlanet = Hesketh.MecatolArchives.DB.Models.TilePlanet;

namespace Hesketh.MecatolArchives.API.Tests;

public sealed class DraftTests(SqliteApiFactory factory) : ApiTest(factory)
{
    private const string BaseMap = "{18} 1000 1001 1002";

    private IServiceProvider AdminClients => CreateClients(ApiFactory.CreateToken([AuthPolicies.AdminRole]));
    private DraftClient Drafts => AdminClients.GetRequiredService<DraftClient>();
    private MapClient Maps => AdminClients.GetRequiredService<MapClient>();

    // Not even logged in as far as the API is concerned
    private DraftClient Player => CreateClients("nonsense").GetRequiredService<DraftClient>();

    /// <summary>
    /// The base game is one blue tile short of a Milty draft for three, which the expansion makes up for
    /// </summary>
    private async Task<(Expansion Expansion, Dictionary<string, TileDetails> Tiles)> AddTiles()
    {
        var tiles = SliceGeneratorTests.CreateTiles(blue: 18, red: 10);
        using var scope = Factory.Services.CreateScope();
        var db = scope.ServiceProvider.GetRequiredService<MecatolArchivesDbContext>();
        var name = "Has tiles";
        var existing = await db.Expansions.FirstOrDefaultAsync(x => x.Name == name);
        if (existing != null) return (new Expansion { Identifier = existing.Identifier, Name = name }, tiles);

        var expansion = new DB.Models.Expansion { Name = name };
        db.Expansions.Add(expansion);
        foreach (var (number, details) in tiles)
            db.Tiles.Add(new Tile
            {
                Number = number, Content = [1], ContentType = "image/png", HasDetails = true,
                Anomalies = (int)details.Anomalies, Wormholes = (int)details.Wormholes,
                Expansions = number is "1014" or "1015" or "1016" or "1017" ? [expansion] : [],
                Planets = details.Planets.Select((x, i) => new TilePlanet
                {
                    Position = i, Name = x.Name, Resources = x.Resources, Influence = x.Influence,
                    Legendary = x.Legendary
                }).ToList()
            });
        await db.SaveChangesAsync();
        return (new Expansion { Identifier = expansion.Identifier, Name = name }, tiles);
    }

    private async Task<Post.Draft> NewDraft(int players = 3)
    {
        var draft = new Post.Draft { Name = "Draft", Kind = DraftKind.Premade };
        for (var i = 0; i < players; i++)
        {
            draft.PersonIdentifiers.Add((await People.CreateAsync(new Post.Person { Name = $"Player {i}" })).Identifier);
            draft.FactionIdentifiers.Add((await Factions.CreateAsync(
                new Post.Faction { Name = $"Faction {i}", HomeTile = $"{i + 1}" })).Identifier);
        }

        draft.MapIdentifier = (await Maps.CreateAsync(
            new Post.Map { Name = "Map", PlayerCount = players, Tiles = BaseMap })).Identifier;
        return draft;
    }

    private async Task<Post.Draft> NewMiltyDraft()
    {
        var (expansion, tiles) = await AddTiles();
        var draft = await NewDraft();
        draft.Kind = DraftKind.Milty;
        draft.MapIdentifier = null;
        draft.ExpansionIdentifiers = [expansion.Identifier];
        draft.Slices = SliceGenerator.Generate(3, tiles, new Random(1))
            .Select(ICollection<string> (x) => x.ToList()).ToList();
        return draft;
    }

    /// <summary>
    /// The first thing that is left, of the first kind that the player whose turn it is does not have
    /// </summary>
    private static DraftPick NextPick(Draft draft)
    {
        var player = draft.CurrentPlayer!.Identifier;
        var category = draft.Categories.First(x => draft.PickOf(player, x) == null);
        return category == DraftCategory.Faction
            ? new DraftPick(draft.Picks.Count + 1, player, category, 0,
                draft.Factions.First(x => draft.TakenBy(x) == null).Identifier)
            : new DraftPick(draft.Picks.Count + 1, player, category,
                Enumerable.Range(1, draft.CountOf(category)).First(x => draft.TakenBy(category, x) == null), null);
    }

    private async Task<Draft> PickEverything(Draft draft)
    {
        while (!draft.IsFinished)
            draft = await Player.PickAsync(draft.Identifier, NextPick(draft));
        return draft;
    }

    [Fact]
    public async Task The_order_turns_around_after_each_round()
    {
        var setup = await NewDraft();
        var draft = await Drafts.CreateAsync(setup);
        Assert.Equivalent(setup.PersonIdentifiers, draft.Players.Select(x => x.Identifier));
        var (a, b, c) = (draft.Players[0].Identifier, draft.Players[1].Identifier, draft.Players[2].Identifier);

        draft = await PickEverything(draft);

        Assert.Equal([a, b, c, c, b, a, a, b, c], draft.Picks.Select(x => x.PersonIdentifier));
        Assert.Null(draft.CurrentPlayer);
        Assert.Equivalent(draft, await Player.GetAsync(draft.Identifier), strict: true);
    }

    [Fact]
    public async Task The_order_is_random()
    {
        var setup = await NewDraft(8);
        var orders = new HashSet<string>();
        for (var i = 0; i < 5; i++)
            orders.Add(string.Join(' ', (await Drafts.CreateAsync(setup)).Players.Select(x => x.Identifier)));

        Assert.True(orders.Count > 1);
    }

    [Fact]
    public async Task Picks_that_are_not_allowed_are_refused()
    {
        var draft = await Drafts.CreateAsync(await NewDraft());
        var (first, second) = (draft.Players[0], draft.Players[1]);
        Task Refused(string message, DraftPick pick) => AssertFails(HttpStatusCode.Conflict, message,
            () => Player.PickAsync(draft.Identifier, pick));

        await Refused($"It is the turn of {first.Name}", new DraftPick(1, second.Identifier, DraftCategory.Position, 1, null));
        await Refused("That is not part of this draft", new DraftPick(1, first.Identifier, DraftCategory.Slice, 1, null));
        await Refused("There is no such choice", new DraftPick(1, first.Identifier, DraftCategory.Position, 4, null));
        await Refused("There is no such choice", new DraftPick(1, first.Identifier, DraftCategory.SpeakerOrder, 0, null));
        await Refused("That faction is not part of this draft",
            new DraftPick(1, first.Identifier, DraftCategory.Faction, 0, Faction.UnknownIdentifier));

        await Player.PickAsync(draft.Identifier, new DraftPick(1, first.Identifier, DraftCategory.Position, 1, null));
        await Refused("The draft has moved on since then", new DraftPick(1, first.Identifier, DraftCategory.Position, 2, null));
        await Refused("That has already been picked", new DraftPick(2, second.Identifier, DraftCategory.Position, 1, null));
    }

    [Fact]
    public async Task Nobody_gets_two_of_the_same_kind()
    {
        var draft = await Drafts.CreateAsync(await NewDraft());
        for (var i = 0; i < 3; i++)
            draft = await Player.PickAsync(draft.Identifier, NextPick(draft));

        // The last player goes again, having already picked a position
        var last = draft.CurrentPlayer!;
        await AssertFails(HttpStatusCode.Conflict, $"{last.Name} has already picked one of those", () =>
            Player.PickAsync(draft.Identifier, new DraftPick(4, last.Identifier, DraftCategory.Position, 1, null)));
    }

    [Fact]
    public async Task Admins_can_take_back_the_latest_pick()
    {
        var draft = await Drafts.CreateAsync(await NewDraft());
        var revision = await Player.GetRevisionAsync(draft.Identifier);
        draft = await Player.PickAsync(draft.Identifier, NextPick(draft));
        draft = await Player.PickAsync(draft.Identifier, NextPick(draft));

        await AssertFails(HttpStatusCode.Conflict, "The draft has moved on since then",
            () => Drafts.UndoAsync(draft.Identifier, 1));
        await AssertFails(HttpStatusCode.Unauthorized, null, () => Player.UndoAsync(draft.Identifier, 2));

        await Drafts.UndoAsync(draft.Identifier, 2);
        draft = await Player.GetAsync(draft.Identifier);
        Assert.Single(draft.Picks);
        Assert.Equal(draft.Players[1].Identifier, draft.CurrentPlayer!.Identifier);
        Assert.Equal(revision + 3, await Player.GetRevisionAsync(draft.Identifier));

        // What was taken back can be picked again
        await Player.PickAsync(draft.Identifier, NextPick(draft));
    }

    [Fact]
    public async Task Picks_without_a_choice_are_made_by_themselves()
    {
        var draft = await Drafts.CreateAsync(await NewDraft());
        while (draft.Picks.Count < 7)
            draft = await Player.PickAsync(draft.Identifier, NextPick(draft));
        var revision = draft.Revision;

        // The second to last player has two places in the speaker order to pick from, which leaves one for the last
        draft = await Player.PickAsync(draft.Identifier, new DraftPick(8, draft.CurrentPlayer!.Identifier, DraftCategory.SpeakerOrder, 3, null));

        Assert.True(draft.IsFinished);
        Assert.Equal(new DraftPick(9, draft.Players[2].Identifier, DraftCategory.SpeakerOrder, 2, null), draft.Picks[^1]);
        Assert.Equal(revision + 1, draft.Revision);
        Assert.Equivalent(draft, await Player.GetAsync(draft.Identifier), strict: true);

        // Only taking back the last would leave it waiting to be picked again
        await AssertFails(HttpStatusCode.Conflict, "The draft has moved on since then", () => Drafts.UndoAsync(draft.Identifier, 8));
        await Drafts.UndoAsync(draft.Identifier, 9);
        draft = await Player.GetAsync(draft.Identifier);
        Assert.Equal(7, draft.Picks.Count);
        Assert.Equal(draft.Players[1].Identifier, draft.CurrentPlayer!.Identifier);

        // The one before that was a choice
        await Drafts.UndoAsync(draft.Identifier, 7);
        Assert.Equal(6, (await Player.GetAsync(draft.Identifier)).Picks.Count);
    }

    [Fact]
    public async Task Picks_with_a_choice_of_faction_are_left_to_the_player()
    {
        var setup = await NewDraft();
        setup.FactionIdentifiers.Add((await Factions.CreateAsync(new Post.Faction { Name = "Spare" })).Identifier);
        var draft = await Drafts.CreateAsync(setup);

        while (draft.Picks.Count < 8)
        {
            var next = NextPick(draft);
            // Factions last, of which there is one more than there are players
            if (next.Category == DraftCategory.Faction)
                next = draft.PickOf(next.PersonIdentifier, DraftCategory.SpeakerOrder) != null ? next : next with
                {
                    Category = DraftCategory.SpeakerOrder, FactionIdentifier = null,
                    Value = Enumerable.Range(1, 3).First(x => draft.TakenBy(DraftCategory.SpeakerOrder, x) == null)
                };
            draft = await Player.PickAsync(draft.Identifier, next);
        }

        Assert.Equal(8, draft.Picks.Count);
        Assert.Null(draft.FindOnlyPick());
        Assert.True((await Player.PickAsync(draft.Identifier, NextPick(draft))).IsFinished);
    }

    [Fact]
    public async Task Only_one_of_two_picks_at_the_same_time_is_made()
    {
        var draft = await Drafts.CreateAsync(await NewDraft());
        var player = draft.CurrentPlayer!.Identifier;

        var results = await Task.WhenAll(Enumerable.Range(1, 3).Select(async value =>
        {
            try
            {
                await Player.PickAsync(draft.Identifier, new DraftPick(1, player, DraftCategory.Position, value, null));
                return HttpStatusCode.OK;
            }
            catch (ApiException exception)
            {
                return exception.StatusCode!.Value;
            }
        }));

        Assert.Single(results, HttpStatusCode.OK);
        Assert.Equal(2, results.Count(x => x == HttpStatusCode.Conflict));
        Assert.Single((await Player.GetAsync(draft.Identifier)).Picks);
    }

    [Fact]
    public async Task Starting_a_premade_draft_makes_a_game()
    {
        var setup = await NewDraft();
        var draft = await Drafts.CreateAsync(setup);
        await AssertFails(HttpStatusCode.Conflict, "Not everything has been picked",
            () => Drafts.StartAsync(draft.Identifier));
        // The draft has its own copy of the map
        await Maps.DeleteAsync(setup.MapIdentifier!.Value);
        draft = await PickEverything(draft);
        await AssertFails(HttpStatusCode.Unauthorized, null, () => Player.StartAsync(draft.Identifier));

        var play = await Plays.GetAsync((await Drafts.StartAsync(draft.Identifier)).Identifier);

        Assert.Equal("Prebuilt", play.DraftPlan!.Name);
        Assert.Equal(PlayStatus.InProgress, play.Status);
        Assert.Equal(3, play.Players.Count);
        Assert.All(play.Players, x =>
        {
            Assert.Equal(draft.FactionOf(x.Person.Identifier)!.Identifier, x.Faction.Identifier);
            Assert.Equal(draft.Players[(int)x.DraftOrder - 1].Identifier, x.Person.Identifier);
        });
        var tiles = MapLayout.For(3).ReadTiles(play.Map);
        Assert.Equal(["1000", "1001", "1002"], [tiles[1], tiles[2], tiles[3]]);
        foreach (var player in draft.Players)
            Assert.Equal(draft.FactionOf(player.Identifier)!.HomeTile,
                tiles[draft.Homes[draft.PickOf(player.Identifier, DraftCategory.Position)!.Value - 1]]);

        Assert.Equal(play.Identifier, (await Player.GetAsync(draft.Identifier)).PlayIdentifier);
        await AssertFails(HttpStatusCode.Conflict, "The game has already been started",
            () => Drafts.StartAsync(draft.Identifier));
        await AssertFails(HttpStatusCode.Conflict, "The game has already been started",
            () => Drafts.UndoAsync(draft.Identifier, 9));

        // Without the game, the draft can be started again
        await Plays.DeleteAsync(play.Identifier);
        Assert.Null((await Player.GetAsync(draft.Identifier)).PlayIdentifier);
        await Drafts.StartAsync(draft.Identifier);
    }

    [Fact]
    public async Task The_settings_of_a_draft_are_used_for_its_game()
    {
        var setup = await NewDraft();
        var expansion = await Expansions.CreateAsync(new Post.Expansion { Name = "Events" });
        var galacticEvent = await AdminClients.GetRequiredService<GalacticEventClient>().CreateAsync(
            new Post.GalacticEvent { Name = "Event", ExpansionIdentifiers = [expansion.Identifier] });
        var variant = await Variants.CreateAsync(new Post.Variant { Name = "Variant" });
        var houseRule = await HouseRules.CreateAsync(new Post.HouseRule { Name = "House rule" });
        (setup.PointGoal, setup.RulesVersion) = (14, 2.1);
        setup.VariantIdentifiers = [variant.Identifier];
        setup.HouseRuleIdentifiers = [houseRule.Identifier];
        setup.GalacticEventIdentifiers = [galacticEvent.Identifier];
        await AssertFails(HttpStatusCode.BadRequest, "Some of the galactic events cannot be used with the chosen expansions",
            () => Drafts.CreateAsync(setup));
        setup.ExpansionIdentifiers = [expansion.Identifier];

        var draft = await PickEverything(await Drafts.CreateAsync(setup));

        // They would otherwise go missing from the game without anybody noticing
        await AssertFails(HttpStatusCode.Conflict, "It is used in 1 draft", () => Variants.DeleteAsync(variant.Identifier));
        await AssertFails(HttpStatusCode.Conflict, "It is used in 1 draft", () => HouseRules.DeleteAsync(houseRule.Identifier));
        await AssertFails(HttpStatusCode.Conflict, "It is used in 1 draft",
            () => AdminClients.GetRequiredService<GalacticEventClient>().DeleteAsync(galacticEvent.Identifier));

        var play = await Plays.GetAsync((await Drafts.StartAsync(draft.Identifier)).Identifier);
        Assert.Equal((14u, 2.1), (draft.PointGoal, draft.RulesVersion));
        Assert.Equal((14u, 2.1), (play.PointGoal, play.RulesVersion));
        Assert.Equal((variant.Identifier, variant.Identifier), (Assert.Single(draft.Variants).Identifier, Assert.Single(play.Variants).Identifier));
        Assert.Equal((houseRule.Identifier, houseRule.Identifier), (Assert.Single(draft.HouseRules).Identifier, Assert.Single(play.HouseRules).Identifier));
        Assert.Equal((galacticEvent.Identifier, galacticEvent.Identifier),
            (Assert.Single(draft.GalacticEvents).Identifier, Assert.Single(play.GalacticEvents).Identifier));

        setup.PointGoal = 0;
        await AssertFails(HttpStatusCode.BadRequest, null, () => Drafts.CreateAsync(setup));
    }

    [Fact]
    public async Task Games_in_progress_only_count_once_they_are_finished()
    {
        var draft = await PickEverything(await Drafts.CreateAsync(await NewDraft()));
        var play = await Drafts.StartAsync(draft.Identifier);
        var players = play.Players.Select(x => x.Person.Identifier).ToList();
        async Task<int> Played() => (await Statistics.GetPersonFactionStatistics(players[0])).Overall.Plays;

        await AssertFails(HttpStatusCode.BadRequest, "Somebody must have won", () => Plays.FinishAsync(play.Identifier, []));
        await AssertFails(HttpStatusCode.BadRequest, "The winner must be one of the players",
            () => Plays.FinishAsync(play.Identifier, [Guid.NewGuid()]));
        await AssertFails(HttpStatusCode.Unauthorized, null,
            () => CreateClients("nonsense").GetRequiredService<PlayClient>().FinishAsync(play.Identifier, players));
        Assert.Equal(0, await Played());

        await Plays.FinishAsync(play.Identifier, [players[0]]);

        Assert.Equal(1, await Played());
        play = await Plays.GetAsync(play.Identifier);
        Assert.Equal(PlayStatus.Finished, play.Status);
        Assert.Equal(players[0], Assert.Single(play.Players, x => x.Winner).Person.Identifier);
        await AssertFails(HttpStatusCode.Conflict, "The game is not in progress", () => Plays.AbandonAsync(play.Identifier));
    }

    [Fact]
    public async Task Abandoned_games_are_kept_without_a_result()
    {
        var draft = await PickEverything(await Drafts.CreateAsync(await NewDraft()));
        var play = await Drafts.StartAsync(draft.Identifier);

        await Plays.AbandonAsync(play.Identifier);

        Assert.Equal(PlayStatus.Abandoned, (await Plays.GetAsync(play.Identifier)).Status);
        await AssertFails(HttpStatusCode.Conflict, "The game is not in progress",
            () => Plays.FinishAsync(play.Identifier, [play.Players.First().Person.Identifier]));
    }

    [Fact]
    public async Task Editing_a_game_in_progress_only_changes_the_colours_of_its_players()
    {
        var draft = await PickEverything(await Drafts.CreateAsync(await NewDraft()));
        var play = await Drafts.StartAsync(draft.Identifier);
        var colour = await CreateColour();
        var change = new Hesketh.MecatolArchives.API.Data.Put.Play(play) { PointGoal = 14 };
        foreach (var player in change.Players)
            (player.Points, player.Winner, player.ColourIdentifier) = (9, true, colour.Identifier);

        await Plays.UpdateAsync(change);

        play = await Plays.GetAsync(play.Identifier);
        Assert.Equal((14u, PlayStatus.InProgress), (play.PointGoal, play.Status));
        Assert.All(play.Players, x => Assert.Equal((0u, false, colour.Identifier), (x.Points, x.Winner, x.Colour.Identifier)));
    }

    [Fact]
    public async Task A_premade_map_can_have_homes_in_other_places()
    {
        var setup = await NewDraft();
        // Two of the homes have been filled in, one with the home system of a faction and one with the Creuss gate
        setup.MapIdentifier = (await Maps.CreateAsync(new Post.Map
            { Name = "Off centre", PlayerCount = 3, Tiles = "{1000} 18 1 1001 17 1002 0" })).Identifier;

        var draft = await Drafts.CreateAsync(setup);
        Assert.Equal([2, 4, 6], draft.Homes);

        draft = await PickEverything(draft);
        var play = await Drafts.StartAsync(draft.Identifier);

        var tokens = play.Map!.Split(' ');
        Assert.Equal(["{1000}", "18", "1001", "1002"], new[] { 0, 1, 3, 5 }.Select(x => tokens[x]));
        foreach (var player in draft.Players)
            Assert.Equal(draft.FactionOf(player.Identifier)!.HomeTile,
                tokens[draft.Homes[draft.PickOf(player.Identifier, DraftCategory.Position)!.Value - 1]]);
    }

    [Fact]
    public async Task Starting_a_milty_draft_puts_the_slices_on_the_map()
    {
        var setup = await NewMiltyDraft();
        var draft = await Drafts.CreateAsync(setup);
        Assert.Equal(5, draft.Slices.Count);
        Assert.Equal(12, draft.TotalPicks);

        draft = await PickEverything(draft);
        var play = await Drafts.StartAsync(draft.Identifier);

        Assert.Equal("Milty", play.DraftPlan!.Name);
        Assert.Equal(setup.ExpansionIdentifiers, play.Expansions.Select(x => x.Identifier));
        var tokens = play.Map!.Split(' ');
        foreach (var player in draft.Players)
        {
            var position = MiltyLayout.For(3).Positions[draft.PickOf(player.Identifier, DraftCategory.Position)!.Value - 1];
            var slice = draft.Slices[draft.PickOf(player.Identifier, DraftCategory.Slice)!.Value - 1];
            Assert.Equal(slice, position.Systems.Select(x => tokens[x]));
            Assert.Equal(draft.FactionOf(player.Identifier)!.HomeTile, tokens[position.Home]);
        }
    }

    [Fact]
    public async Task Milty_is_refused_without_enough_tiles()
    {
        var setup = await NewMiltyDraft();
        setup.ExpansionIdentifiers = [];

        await AssertFails(HttpStatusCode.BadRequest,
            "3 players need 5 slices, which take 15 blue and 10 red tiles, but the chosen expansions only have 14 blue and 10 red",
            () => Drafts.CreateAsync(setup));
    }

    [Fact]
    public async Task Drafts_that_do_not_add_up_are_refused()
    {
        var (expansion, _) = await AddTiles();
        async Task Refused(HttpStatusCode status, string message, Func<Post.Draft, Task> change)
        {
            var setup = await NewDraft();
            await change(setup);
            await AssertFails(status, message, () => Drafts.CreateAsync(setup));
        }

        await Refused(HttpStatusCode.BadRequest, "A draft needs 3 to 8 players", x =>
        {
            x.PersonIdentifiers.Remove(x.PersonIdentifiers.First());
            return Task.CompletedTask;
        });
        await Refused(HttpStatusCode.BadRequest, "There must be a faction for every player", x =>
        {
            x.FactionIdentifiers.Remove(x.FactionIdentifiers.First());
            return Task.CompletedTask;
        });
        await Refused(HttpStatusCode.BadRequest, "Some of the factions cannot be used with the chosen expansions", async x =>
            x.FactionIdentifiers.Add((await Factions.CreateAsync(new Post.Faction
                { Name = "Expansion", ExpansionIdentifiers = [expansion.Identifier] })).Identifier));
        await Refused(HttpStatusCode.BadRequest, "That map is for 4 players", async x =>
            x.MapIdentifier = (await Maps.CreateAsync(
                new Post.Map { Name = "Four", PlayerCount = 4, Tiles = BaseMap })).Identifier);
        await Refused(HttpStatusCode.BadRequest, "That map has tiles from expansions that have not been chosen", async x =>
            x.MapIdentifier = (await Maps.CreateAsync(
                new Post.Map { Name = "Expansion", PlayerCount = 3, Tiles = "{18} 1015" })).Identifier);
    }

    [Fact]
    public async Task Only_admins_can_manage_drafts()
    {
        var setup = await NewDraft();
        var draft = await Drafts.CreateAsync(setup);

        await AssertFails(HttpStatusCode.Unauthorized, null, () => Player.CreateAsync(setup));
        await AssertFails(HttpStatusCode.Unauthorized, null, () => Player.DeleteAsync(draft.Identifier));
        // Would give away the links of other drafts
        await AssertFails(HttpStatusCode.Unauthorized, null, () => Player.GetAsync());

        Assert.Contains(await Drafts.GetAsync(), x => x.Identifier == draft.Identifier);
        await AssertFails(HttpStatusCode.Conflict, "It is used in 1 draft",
            () => People.DeleteAsync(draft.Players[0].Identifier));
        await AssertFails(HttpStatusCode.Conflict, "It is used in 1 draft",
            () => Factions.DeleteAsync(draft.Factions.First().Identifier));

        await Drafts.DeleteAsync(draft.Identifier);
        await AssertFails(HttpStatusCode.NotFound, null, () => Player.GetAsync(draft.Identifier));
        await People.DeleteAsync(draft.Players[0].Identifier);
    }
}
