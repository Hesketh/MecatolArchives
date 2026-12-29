using System.Net;
using Hesketh.MecatolArchives.API.Auth;
using Hesketh.MecatolArchives.API.Client.Clients;
using Hesketh.MecatolArchives.API.Data;
using Microsoft.Extensions.DependencyInjection;
using Xunit;
using Post = Hesketh.MecatolArchives.API.Data.Post;

namespace Hesketh.MecatolArchives.API.Tests;

public sealed class CompanionTests(SqliteApiFactory factory) : ApiTest(factory)
{
    private IServiceProvider AdminClients => CreateClients(ApiFactory.CreateToken([AuthPolicies.AdminRole]));
    private DraftClient Drafts => AdminClients.GetRequiredService<DraftClient>();
    private CompanionClient Companions => AdminClients.GetRequiredService<CompanionClient>();

    // Not even logged in as far as the API is concerned
    private CompanionClient Player => CreateClients("nonsense").GetRequiredService<CompanionClient>();

    /// <summary>
    /// A game in progress, where seats and the speaker order were picked in opposite orders
    /// </summary>
    /// <returns>The draft, and the link that lets anything be changed</returns>
    private async Task<(Draft Draft, Guid Link)> StartGame(int players = 3)
    {
        var setup = new Post.Draft { Name = "Draft", Kind = DraftKind.Premade };
        for (var i = 0; i < players; i++)
        {
            setup.PersonIdentifiers.Add((await People.CreateAsync(new Post.Person { Name = $"Player {i}" })).Identifier);
            setup.FactionIdentifiers.Add((await Factions.CreateAsync(new Post.Faction { Name = $"Faction {i}" })).Identifier);
        }

        setup.MapIdentifier = (await AdminClients.GetRequiredService<MapClient>().CreateAsync(
            new Post.Map { Name = "Map", PlayerCount = players, Tiles = "{18} 1000 1001 1002" })).Identifier;
        var draft = await Drafts.CreateAsync(setup);
        while (!draft.IsFinished)
        {
            var player = draft.CurrentPlayer!.Identifier;
            var number = draft.Picks.Count + 1;
            var seat = draft.Players.ToList().FindIndex(x => x.Identifier == player);
            draft = await Drafts.PickAsync(draft.Identifier, draft.PickOf(player, DraftCategory.Position) == null
                ? new DraftPick(number, player, DraftCategory.Position, seat + 1, null)
                : draft.PickOf(player, DraftCategory.SpeakerOrder) == null
                    ? new DraftPick(number, player, DraftCategory.SpeakerOrder, players - seat, null)
                    : new DraftPick(number, player, DraftCategory.Faction, 0, draft.Factions.First(x => draft.TakenBy(x) == null).Identifier));
        }

        await Drafts.StartAsync(draft.Identifier);
        draft = await Drafts.GetAsync(draft.Identifier);
        var link = (await Companions.GetAccessAsync(draft.PlayIdentifier!.Value)).ControlLink;
        await Do(link, CompanionEventKind.StartGame, null);
        return (draft, link);
    }

    private async Task<Companion> Do(Guid link, CompanionEventKind kind, Guid? person, int value = 0, string? text = null)
    {
        var number = (await Player.GetAsync(link)).Events.Count + 1;
        return await Player.AddAsync(link, new CompanionEvent(number, kind, person, value, text));
    }

    private async Task<Guid> FindControlLink(Companion companion)
    {
        return (await Companions.GetAccessAsync(companion.PlayIdentifier)).ControlLink;
    }

    private async Task<Companion> PickCards(Guid link)
    {
        var companion = await Player.GetAsync(link);
        for (var card = 1; companion.Replay() is { Phase: CompanionPhase.Strategy, Current: { } current }; card++)
            companion = await Do(link, CompanionEventKind.PickCard, current.Identifier, card);
        // Only whoever controls the game can confirm them
        if (!companion.Replay().IsCheckingCards) return companion;
        await Do(await FindControlLink(companion), CompanionEventKind.ConfirmCards, null);
        return await Player.GetAsync(link);
    }

    [Fact]
    public async Task Games_start_with_the_seats_and_speaker_of_the_draft()
    {
        var (draft, link) = await StartGame();

        var companion = await Player.GetAsync(link);

        Assert.Equal(draft.PlayIdentifier, companion.PlayIdentifier);
        Assert.Equal((PlayStatus.InProgress, 10u), (companion.Status, companion.PointGoal));
        Assert.Equal(draft.Players.Select(x => x.Identifier), companion.Players.Select(x => x.Person.Identifier));
        Assert.All(companion.Players, x => Assert.Equal(draft.FactionOf(x.Person.Identifier)!.Identifier, x.Faction!.Identifier));
        Assert.Equal(draft.Players[2].Identifier, companion.Replay().Speaker.Identifier);

        // The game goes on without the draft
        await Drafts.DeleteAsync(draft.Identifier);
        Assert.Equivalent(companion, await Player.GetAsync(link), strict: true);
    }

    [Fact]
    public async Task Players_record_what_happens_and_can_take_it_back()
    {
        var (_, link) = await StartGame();
        var companion = await PickCards(link);
        Assert.Equal(CompanionPhase.Action, companion.Replay().Phase);
        Assert.Equal(companion.Events.Count, companion.Revision);
        Assert.Equivalent(companion, await Player.GetAsync(link), strict: true);
        Assert.All(companion.Events, x => Assert.Equal(DateTime.UtcNow, x.UtcTime, TimeSpan.FromMinutes(1)));

        await AssertFails(HttpStatusCode.Conflict, "The game has moved on since then",
            () => Player.UndoAsync(link, companion.Events.Count - 1));
        await Player.UndoAsync(link, companion.Events.Count);

        Assert.Equal(CompanionPhase.Strategy, (await Player.GetAsync(link)).Replay().Phase);
        Assert.Equal(companion.Revision + 1, await Player.GetRevisionAsync(link));
        await AssertFails(HttpStatusCode.Conflict, "It is not the action phase",
            () => Do(link, CompanionEventKind.Pass, companion.Players[0].Person.Identifier));
        await AssertFails(HttpStatusCode.Conflict, "The game has moved on since then", () =>
            Player.AddAsync(link, new CompanionEvent(1, CompanionEventKind.PickCard, companion.Players[0].Person.Identifier, 8)));
    }

    [Fact]
    public async Task Only_one_of_two_events_at_the_same_time_is_recorded()
    {
        var (_, link) = await StartGame();
        var player = (await Player.GetAsync(link)).Replay().Current!.Identifier;

        var results = await Task.WhenAll(Enumerable.Range(1, 3).Select(async card =>
        {
            try
            {
                await Player.AddAsync(link, new CompanionEvent(2, CompanionEventKind.PickCard, player, card));
                return HttpStatusCode.OK;
            }
            catch (ApiException exception)
            {
                return exception.StatusCode!.Value;
            }
        }));

        Assert.Single(results, HttpStatusCode.OK);
        Assert.Equal(2, results.Count(x => x == HttpStatusCode.Conflict));
        Assert.Equal(2, (await Player.GetAsync(link)).Events.Count);
    }

    [Fact]
    public async Task The_link_is_only_given_to_those_who_should_have_it()
    {
        var (draft, link) = await StartGame();
        var play = draft.PlayIdentifier!.Value;
        var cancel = TestContext.Current.CancellationToken;

        // What anybody can see
        Assert.Equal(play, (await Player.GetByPlayAsync(play)).PlayIdentifier);
        foreach (var address in new[] { "plays", $"plays/{play}", $"plays/{play}/companion", $"plays/person={draft.Players[0].Identifier}" })
        {
            var text = await Http.GetStringAsync(address, cancel);
            Assert.DoesNotContain(link.ToString(), text, StringComparison.OrdinalIgnoreCase);
            Assert.DoesNotContain(draft.Identifier.ToString(), text, StringComparison.OrdinalIgnoreCase);
        }

        // Only those that control the game can see the link for the others
        var shared = (await Drafts.GetAsync(draft.Identifier)).CompanionLink!.Value;
        Assert.NotEqual(link, shared);
        Assert.Equal(shared, (await Player.GetAsync(link)).PlayerLink);
        Assert.Null((await Player.GetAsync(shared)).PlayerLink);
        foreach (var address in new[] { "plays", $"plays/{play}", $"plays/{play}/companion" })
            Assert.DoesNotContain(shared.ToString(), await Http.GetStringAsync(address, cancel), StringComparison.OrdinalIgnoreCase);
        Assert.DoesNotContain(link.ToString(), await Http.GetStringAsync($"companions/{shared}", cancel), StringComparison.OrdinalIgnoreCase);
        Assert.DoesNotContain(link.ToString(), await Http.GetStringAsync($"drafts/{draft.Identifier}", cancel), StringComparison.OrdinalIgnoreCase);

        // The identifier of the game is not a way in
        await AssertFails(HttpStatusCode.NotFound, null, () => Player.GetAsync(play));
        await AssertFails(HttpStatusCode.Unauthorized, null, () => Player.GetAccessAsync(play));
        await AssertFails(HttpStatusCode.Unauthorized, null, () => Player.ResetLinkAsync(play));
        await AssertFails(HttpStatusCode.Unauthorized, null, () => Player.SetShownOnDraftAsync(play, false));
        Assert.Equal(new CompanionAccess(shared, link, true), await Companions.GetAccessAsync(play));
    }

    [Fact]
    public async Task Anybody_can_find_and_follow_the_games_in_progress()
    {
        var (draft, link) = await StartGame();
        var play = draft.PlayIdentifier!.Value;
        var finished = await CreatePlay([await CreatePlayer(winner: true)]);

        var listed = (await Plays.GetAsync(new PlayFilter { Status = PlayStatus.InProgress })).ToList();
        Assert.Contains(listed, x => x.Identifier == play);
        Assert.All(listed, x => Assert.Equal(PlayStatus.InProgress, x.Status));
        var others = (await Plays.GetAsync(new PlayFilter { Status = PlayStatus.Finished })).ToList();
        Assert.Contains(others, x => x.Identifier == finished.Identifier);
        Assert.DoesNotContain(others, x => x.Identifier == play);

        var revision = await Player.GetRevisionByPlayAsync(play);
        Assert.Equal((await Player.GetByPlayAsync(play)).Revision, revision);
        await PickCards(link);
        Assert.Equal(await Player.GetRevisionAsync(link), await Player.GetRevisionByPlayAsync(play));
        Assert.True(await Player.GetRevisionByPlayAsync(play) > revision);

        // Those that were added by hand have nothing to follow
        await AssertFails(HttpStatusCode.NotFound, null, () => Player.GetRevisionByPlayAsync(finished.Identifier));
    }

    [Fact]
    public async Task Links_can_be_replaced_and_hidden_from_the_draft()
    {
        var (draft, link) = await StartGame();
        var play = draft.PlayIdentifier!.Value;

        await Companions.ResetLinkAsync(play);

        await AssertFails(HttpStatusCode.NotFound, null, () => Player.GetAsync(link));
        await AssertFails(HttpStatusCode.NotFound, null, () => Player.GetAsync(draft.CompanionLink!.Value));
        await AssertFails(HttpStatusCode.NotFound, null, () => Player.GetRevisionAsync(link));
        var replaced = (await Drafts.GetAsync(draft.Identifier)).CompanionLink!.Value;
        Assert.NotEqual(link, replaced);
        await PickCards(replaced);
        Assert.Equal(replaced, (await Player.GetAsync((await Companions.GetAccessAsync(play)).ControlLink)).PlayerLink);

        await Companions.SetShownOnDraftAsync(play, false);
        Assert.Null((await Drafts.GetAsync(draft.Identifier)).CompanionLink);
        await Player.GetAsync(replaced);
    }

    [Fact]
    public async Task Players_can_only_do_what_belongs_to_their_own_turn()
    {
        const string onlyControl = "Only whoever controls the game can do that";
        var (draft, control) = await StartGame();
        var link = draft.CompanionLink!.Value;
        var companion = await PickCards(link);
        var state = companion.Replay();
        var (current, other) = (state.Current!.Identifier, state.Players.First(x => x != state.Current).Identifier);

        foreach (var kind in new[] { CompanionEventKind.PauseGame, CompanionEventKind.Eliminate, CompanionEventKind.BecomeSpeaker })
            await AssertFails(HttpStatusCode.Conflict, onlyControl, () => Do(link, kind, state.Players.First(x => x != state.Speaker).Identifier));
        await AssertFails(HttpStatusCode.Conflict, onlyControl, () => Score(current, 1, PointSource.Imperial));
        await AssertFails(HttpStatusCode.Conflict, onlyControl, () => Score(current, 3, PointSource.Other));
        await AssertFails(HttpStatusCode.Conflict, onlyControl, () => Score(other, 1, PointSource.Custodians));
        await AssertFails(HttpStatusCode.Conflict, null, () => Do(link, CompanionEventKind.TacticalAction, other));

        await Score(current, 1, PointSource.Custodians);
        await Do(link, CompanionEventKind.TacticalAction, current);
        await Do(link, CompanionEventKind.EndTurn, current);

        // Whoever ended their turn can take that back, until something else happens
        companion = await Player.GetAsync(link);
        Assert.Equal(current, companion.FindWhoCanUndo());
        await Player.UndoAsync(link, companion.Events.Count);
        await Do(control, CompanionEventKind.PauseGame, null);
        await AssertFails(HttpStatusCode.Conflict, "Only whoever controls the game can undo that",
            () => Player.UndoAsync(link, companion.Events.Count - 1));
        await Player.UndoAsync(control, companion.Events.Count - 1);

        async Task<Companion> Score(Guid person, int points, PointSource source) => await Player.AddAsync(link,
            new CompanionEvent((await Player.GetAsync(link)).Events.Count + 1, CompanionEventKind.Score, person, points, Source: source));
    }

    [Fact]
    public async Task Players_can_be_done_with_a_strategy_card_at_the_same_time()
    {
        var (draft, control) = await StartGame(6);
        var link = draft.CompanionLink!.Value;
        var before = await PickCards(link);
        var (current, card) = (before.Replay().Current!, before.Replay().Current!.Cards.Min);
        before = await Do(link, CompanionEventKind.StrategicAction, current.Identifier, card);
        var players = before.Players.Select(x => x.Person.Identifier).ToList();
        // Nobody has seen that the others are done
        var number = before.Events.Count + 1;

        await Task.WhenAll(players.Take(4).Select(x => Player.AddAsync(link, Finish(x))));
        await AssertFails(HttpStatusCode.Conflict, null, () => Player.AddAsync(link, Finish(players[0])));
        var companion = await Player.AddAsync(control, new CompanionEvent(number, CompanionEventKind.Score, players[0], 1, Source: PointSource.Other));
        Assert.Equal(players.Skip(4), companion.Replay().Following.Select(x => x.Identifier));

        // Something other than that has happened since then
        await AssertFails(HttpStatusCode.Conflict, "The game has moved on since then",
            () => Player.AddAsync(control, new CompanionEvent(number, CompanionEventKind.EndTurn, current.Identifier)));

        companion = await Player.AddAsync(link, Finish(players[4]));
        Assert.Equal(players[4], companion.FindWhoCanUndo());
        await Player.UndoAsync(link, companion.Events.Count);
        await Task.WhenAll(players.Skip(4).Select(x => Player.AddAsync(link, Finish(x))));
        var state = (await Player.GetAsync(link)).Replay();
        Assert.Equal((null, true), (state.ResolvingCard, state.Current!.Identifier != current.Identifier));

        // The turn ended by itself, so it must not end the next one
        await AssertFails(HttpStatusCode.Conflict, "The game has moved on since then",
            () => Player.AddAsync(control, new CompanionEvent(number + 5, CompanionEventKind.EndTurn, state.Current.Identifier)));

        CompanionEvent Finish(Guid player) => new(number, CompanionEventKind.FinishFollowing, player, card);
    }

    [Fact]
    public async Task Players_can_give_away_the_strategy_card_that_they_picked()
    {
        var (draft, control) = await StartGame();
        var link = draft.CompanionLink!.Value;
        await Player.AddAsync(control, new CompanionEvent(2, CompanionEventKind.EnactLaw, Text: "Checks and Balances", AgendaType: AgendaType.Law));
        var state = (await Player.GetAsync(link)).Replay();
        var (current, other) = (state.Current!.Identifier, state.CardRecipients.First().Identifier);

        await Do(link, CompanionEventKind.PickCard, current, 1);
        var companion = await Do(link, CompanionEventKind.GiveCard, other, 1);

        Assert.Equal([1], companion.Replay().Find(other).Cards);
        Assert.Equal(current, companion.FindWhoCanUndo());
        await AssertFails(HttpStatusCode.Conflict, null, () => Do(link, CompanionEventKind.GiveCard, current, 1));
    }

    [Fact]
    public async Task Players_can_finish_what_a_strategy_card_asks_of_them()
    {
        var (draft, control) = await StartGame();
        var link = draft.CompanionLink!.Value;
        var objective = await AdminClients.GetRequiredService<PublicObjectiveClient>()
            .CreateAsync(new Post.PublicObjective { Name = "Expand Borders", Points = 1 });
        await AssertFails(HttpStatusCode.Conflict, null, () => Add(new CompanionEvent(0, CompanionEventKind.RevealObjective, ObjectiveIdentifier: objective.Identifier)));
        await Player.AddAsync(control, new CompanionEvent(2, CompanionEventKind.RevealObjective, ObjectiveIdentifier: objective.Identifier));

        // Imperial and Politics for whoever goes first and last
        var state = (await Player.GetAsync(link)).Replay();
        for (var i = 0; state.Current != null && state.Phase == CompanionPhase.Strategy; i++)
            state = (await Do(link, CompanionEventKind.PickCard, state.Current!.Identifier, new[] { 3, 8, 1, 2, 4, 5 }[i])).Replay();
        await AssertFails(HttpStatusCode.Conflict, "Only whoever controls the game can do that", () => Do(link, CompanionEventKind.ConfirmCards, null));
        state = (await Do(control, CompanionEventKind.ConfirmCards, null)).Replay();
        while (state.Phase == CompanionPhase.Action && state.Players.Any(x => x.UsedCards.Count < x.Cards.Count))
        {
            var current = state.Current!;
            var card = current.Cards.Except(current.UsedCards).First();
            state = (await Do(link, CompanionEventKind.StrategicAction, current.Identifier, card)).Replay();
            if (state.IsChoosingSpeaker)
            {
                await Do(link, CompanionEventKind.BecomeSpeaker, state.Players.First(x => x != state.Speaker).Identifier);
            }
            else if (state.IsDoingPrimary)
            {
                await Add(new CompanionEvent(0, CompanionEventKind.Score, current.Identifier, 1, Source: PointSource.PublicObjective, ObjectiveIdentifier: objective.Identifier));
                await Add(new CompanionEvent(0, CompanionEventKind.Score, current.Identifier, 1, Source: PointSource.Imperial));
                await AssertFails(HttpStatusCode.Conflict, null, () =>
                    Add(new CompanionEvent(0, CompanionEventKind.Score, current.Identifier, 1, Source: PointSource.Imperial)));
                await Do(link, CompanionEventKind.CompletePrimary, current.Identifier);
            }

            await AssertFails(HttpStatusCode.Conflict, "Only whoever controls the game can do that",
                () => Do(link, CompanionEventKind.EndTurn, current.Identifier));
            foreach (var player in state.Players)
                state = (await Do(link, CompanionEventKind.FinishFollowing, player.Identifier, card)).Replay();
            Assert.Null(state.ResolvingCard);
        }

        Assert.Equal(2, state.Players.Max(x => x.Points));

        async Task<Companion> Add(CompanionEvent next) =>
            await Player.AddAsync(link, next with { Number = (await Player.GetAsync(link)).Events.Count + 1 });
    }

    [Fact]
    public async Task Nothing_can_be_recorded_once_the_game_is_over()
    {
        var (draft, link) = await StartGame();
        var play = draft.PlayIdentifier!.Value;
        var companion = await PickCards(link);
        var winner = draft.Players[0].Identifier;

        await Plays.FinishAsync(play, [winner]);

        Assert.True(await Player.GetRevisionAsync(link) > companion.Revision);
        await AssertFails(HttpStatusCode.Conflict, "The game is not in progress",
            () => Do(link, CompanionEventKind.Pass, winner));
        await AssertFails(HttpStatusCode.Conflict, "The game is not in progress",
            () => Player.UndoAsync(link, companion.Events.Count));

        await Plays.ReopenAsync(play);
        Assert.DoesNotContain((await Plays.GetAsync(play)).Players, x => x.Winner);
        await Player.UndoAsync(link, companion.Events.Count);

        await Plays.DeleteAsync(play);
        await AssertFails(HttpStatusCode.NotFound, null, () => Player.GetAsync(link));
    }

    [Fact]
    public async Task Pauses_are_kept_when_something_before_them_is_taken_back()
    {
        var (_, link) = await StartGame();
        var before = await PickCards(link);
        var number = before.Events.Count;
        await Do(link, CompanionEventKind.PauseGame, null);
        await AssertFails(HttpStatusCode.Conflict, "The game is paused",
            () => Do(link, CompanionEventKind.Pass, before.Players[0].Person.Identifier));
        var paused = await Do(link, CompanionEventKind.ResumeGame, null);

        await AssertFails(HttpStatusCode.Conflict, "The game has moved on since then", () => Player.UndoAsync(link, number + 2));
        await Player.UndoAsync(link, number);

        var after = await Player.GetAsync(link);
        Assert.Equal(CompanionPhase.Strategy, after.Replay().Phase);
        Assert.Equal(before.Events.Take(number - 1), after.Events.Take(number - 1));
        Assert.Equal(paused.Events.Skip(number).Select(x => x with { Number = x.Number - 1 }), after.Events.Skip(number - 1));

        // The start takes any pauses along with it
        for (var last = number - 1; last >= 1; last--) await Player.UndoAsync(link, last);
        Assert.Empty((await Player.GetAsync(link)).Events);
    }

    [Fact]
    public async Task Reopened_games_are_paused_since_the_last_thing_that_happened()
    {
        var (draft, link) = await StartGame();
        var play = draft.PlayIdentifier!.Value;
        var companion = await PickCards(link);

        await Plays.AbandonAsync(play);
        var over = await Player.GetAsync(link);
        Assert.Null(over.MeasureTimes().Running);
        await Plays.ReopenAsync(play);

        var reopened = await Player.GetAsync(link);
        Assert.True(reopened.Replay().Paused);
        Assert.Equal(companion.Events[^1].UtcTime, reopened.Events[^1].UtcTime);
        Assert.Equal(over.MeasureTimes().Of(CompanionTimer.Game, DateTime.UtcNow),
            reopened.MeasureTimes().Of(CompanionTimer.Game, DateTime.UtcNow));

        // It is not paused twice
        await Plays.AbandonAsync(play);
        await Plays.ReopenAsync(play);
        Assert.Equal(reopened.Events.Count, (await Player.GetAsync(link)).Events.Count);
        await Do(link, CompanionEventKind.ResumeGame, null);
        await PickCards(link);
    }

    [Fact]
    public async Task Laws_are_known_from_the_agendas_that_were_revealed()
    {
        var (draft, link) = await StartGame();
        var agendas = AdminClients.GetRequiredService<AgendaClient>();
        var agenda = await agendas.CreateAsync(new Post.Agenda
            { Name = "Minister of War", Type = AgendaType.Law, Choice = AgendaChoice.Player });
        await ReachAgendaPhase(link);

        await AssertFails(HttpStatusCode.Conflict, "There is no such agenda", () => Reveal(Guid.NewGuid()));
        // What was sent about it is not trusted
        var revealed = (await Reveal(agenda.Identifier)).Events[^1];
        Assert.Equal(("Minister of War", (int)AgendaChoice.Player, AgendaType.Law, agenda.Identifier),
            (revealed.Text, revealed.Value, revealed.AgendaType, revealed.AgendaIdentifier));

        await agendas.DeleteAsync(agenda.Identifier);
        var companion = await Player.GetAsync(link);
        while (companion.Replay().Current is { } voter) companion = await Do(link, CompanionEventKind.Vote, voter.Identifier);
        companion = await Do(link, CompanionEventKind.ResolveAgenda, null, text: draft.Players[1].Name);
        var law = Assert.Single(companion.Replay().Laws);
        Assert.Equal((revealed.Number, "Minister of War", draft.Players[1].Identifier), (law.Number, law.Name, law.Owner!.Identifier));

        await AssertFails(HttpStatusCode.Conflict, "That law is not in play", () => Do(link, CompanionEventKind.DiscardLaw, null, 1));
        companion = await Do(link, CompanionEventKind.DiscardLaw, null, law.Number, "Something else");
        Assert.Equal("Minister of War", companion.Events[^1].Text);
        Assert.Empty(companion.Replay().Laws);
        await Player.UndoAsync(link, companion.Events.Count);
        Assert.Single((await Player.GetAsync(link)).Replay().Laws);

        async Task<Companion> Reveal(Guid identifier) => await Player.AddAsync(link,
            new CompanionEvent((await Player.GetAsync(link)).Events.Count + 1, CompanionEventKind.RevealAgenda, Value: 2,
                Text: "Made up", AgendaIdentifier: identifier, AgendaType: AgendaType.Directive));
    }

    [Fact]
    public async Task Laws_can_be_corrected_by_hand()
    {
        var (draft, link) = await StartGame();
        var agendas = AdminClients.GetRequiredService<AgendaClient>();
        var law = await agendas.CreateAsync(new Post.Agenda { Name = "Shard of the Throne", Choice = AgendaChoice.Player });
        var directive = await agendas.CreateAsync(new Post.Agenda { Name = "Mutiny", Type = AgendaType.Directive });

        await AssertFails(HttpStatusCode.Conflict, "There is no such agenda", () => Enact(Guid.NewGuid(), "Player 0"));
        await AssertFails(HttpStatusCode.Conflict, "That is not a law", () => Enact(directive.Identifier, null));
        await AssertFails(HttpStatusCode.Conflict, "Somebody or something must be elected", () => Enact(law.Identifier, " "));
        var enacted = (await Enact(law.Identifier, " Player 0 ")).Events[^1];
        Assert.Equal(("Shard of the Throne", (int)AgendaChoice.Player, "Player 0"), (enacted.Text, enacted.Value, enacted.Elected));
        await AssertFails(HttpStatusCode.Conflict, "That law is already in play", () => Enact(law.Identifier, "Player 1"));

        var changed = await Add(new CompanionEvent(0, CompanionEventKind.ChangeLaw, Value: enacted.Number, Elected: "Player 1"));
        Assert.Equal("Shard of the Throne", changed.Events[^1].Text);
        Assert.Equal("Player 1", Owner(changed));
        await Player.UndoAsync(link, changed.Events.Count);
        Assert.Equal("Player 0", Owner(await Player.GetAsync(link)));

        string Owner(Companion companion) => Assert.Single(companion.Replay().Laws).Owner!.Person.Name;

        async Task<Companion> Add(CompanionEvent next) =>
            await Player.AddAsync(link, next with { Number = (await Player.GetAsync(link)).Events.Count + 1 });

        Task<Companion> Enact(Guid identifier, string? elected) => Add(new CompanionEvent(0, CompanionEventKind.EnactLaw,
            Text: "Made up", AgendaIdentifier: identifier, AgendaType: AgendaType.Law, Elected: elected));
    }

    [Fact]
    public async Task Points_from_agendas_are_kept_with_what_gave_them()
    {
        var (draft, link) = await StartGame();
        var agendas = AdminClients.GetRequiredService<AgendaClient>();
        var law = await agendas.CreateAsync(new Post.Agenda { Name = "Shard of the Throne", Choice = AgendaChoice.Player });
        var (first, second) = (draft.Players[0].Identifier, draft.Players[1].Identifier);

        var enacted = await Add(new CompanionEvent(0, CompanionEventKind.EnactLaw, AgendaIdentifier: law.Identifier,
            AgendaType: AgendaType.Law, Elected: draft.Players[0].Name, Awards: [new PointAward(first, 1)]));
        Assert.Equal((1u, 0u), await Results());
        Assert.Equal("Shard of the Throne", Assert.Single(enacted.Replay().Find(first).Scores).Text);

        await Add(new CompanionEvent(0, CompanionEventKind.ChangeLaw, Value: enacted.Events[^1].Number, Elected: draft.Players[1].Name,
            Awards: [new PointAward(first, -1), new PointAward(second, 1)]));
        Assert.Equal((0u, 1u), await Results());

        // The pauses take its place, without its points
        var number = (await Player.GetAsync(link)).Events.Count;
        await Do(link, CompanionEventKind.PauseGame, null);
        await Do(link, CompanionEventKind.ResumeGame, null);
        await Player.UndoAsync(link, number);
        Assert.Equal((1u, 0u), await Results());
        Assert.All((await Player.GetAsync(link)).Events.Skip(number - 1), x => Assert.Null(x.Awards));

        // By itself, as in the list of points, where only its name is looked up
        await AssertFails(HttpStatusCode.Conflict, "There is no such agenda", () => Score(Guid.NewGuid()));
        var scored = (await Score(law.Identifier)).Events[^1];
        Assert.Equal(("Shard of the Throne", 2, null), (scored.Text, scored.Value, scored.AgendaType));
        await agendas.DeleteAsync(law.Identifier);

        async Task<Companion> Add(CompanionEvent next) =>
            await Player.AddAsync(link, next with { Number = (await Player.GetAsync(link)).Events.Count + 1 });

        Task<Companion> Score(Guid agenda) => Add(new CompanionEvent(0, CompanionEventKind.Score, second, 2,
            Source: PointSource.Agenda, AgendaIdentifier: agenda));

        async Task<(uint, uint)> Results()
        {
            var players = (await Plays.GetAsync(draft.PlayIdentifier!.Value)).Players;
            return (players.Single(x => x.Person.Identifier == first).Points, players.Single(x => x.Person.Identifier == second).Points);
        }
    }

    private async Task ReachAgendaPhase(Guid link)
    {
        var companion = await PickCards(link);
        companion = await Player.AddAsync(link, new CompanionEvent(companion.Events.Count + 1, CompanionEventKind.Score,
            companion.Players[0].Person.Identifier, 1, Source: PointSource.Custodians));
        while (companion.Replay() is var state && state.Phase != CompanionPhase.Agenda)
        {
            var current = state.Current;
            companion = await (state switch
            {
                { IsScoring: true } => Do(link, CompanionEventKind.EndScoring, current!.Identifier),
                { Phase: CompanionPhase.Status } => Do(link, CompanionEventKind.CompleteStep, null, StatusStep.EndOf(state.Step)),
                { IsChoosingSpeaker: true } => Do(link, CompanionEventKind.BecomeSpeaker, state.Players.First(x => x != state.Speaker).Identifier),
                { IsDoingPrimary: true } => Do(link, CompanionEventKind.CompletePrimary, current!.Identifier),
                { HasActed: true } => Do(link, CompanionEventKind.EndTurn, current!.Identifier),
                _ when current!.Cards.Except(current.UsedCards).ToList() is [var card, ..] =>
                    Do(link, CompanionEventKind.StrategicAction, current.Identifier, card),
                _ => Do(link, CompanionEventKind.Pass, current.Identifier)
            });
        }
    }

    [Fact]
    public async Task Points_are_copied_to_the_game()
    {
        var (draft, link) = await StartGame();
        var play = draft.PlayIdentifier!.Value;
        var companion = await PickCards(link);
        var (first, second) = (draft.Players[0].Identifier, draft.Players[1].Identifier);
        async Task<(uint, bool)> Result(Guid person)
        {
            var player = (await Plays.GetAsync(play)).Players.Single(x => x.Person.Identifier == person);
            return (player.Points, player.Eliminated);
        }

        var number = companion.Events.Count + 1;
        companion = await Player.AddAsync(link, new CompanionEvent(number, CompanionEventKind.Score, first, 2, " Expand Borders ",
            PointSource.PublicObjective));
        Assert.Equal(("Expand Borders", PointSource.PublicObjective), (companion.Events[^1].Text, companion.Events[^1].Source));
        await Do(link, CompanionEventKind.Eliminate, second);
        Assert.Equal(((2u, false), (0u, true)), (await Result(first), await Result(second)));

        await Player.UndoAsync(link, number + 1);
        Assert.Equal((0u, false), await Result(second));

        // What was changed by hand is put back if the game goes on
        await Plays.FinishAsync(play, [first]);
        Assert.Equal((2u, false), await Result(first));
        var change = new Hesketh.MecatolArchives.API.Data.Put.Play(await Plays.GetAsync(play));
        change.Players.First().Points = 9;
        await Plays.UpdateAsync(change);
        await Plays.ReopenAsync(play);
        Assert.Equal((2u, false), await Result(first));
    }

    [Fact]
    public async Task Whose_support_it_is_is_kept_with_the_game()
    {
        var (draft, link) = await StartGame();
        var (player, supporter) = (draft.Players[0].Identifier, draft.Players[1].Identifier);
        var number = (await Player.GetAsync(link)).Events.Count + 1;
        var support = new CompanionEvent(number, CompanionEventKind.Score, player, 1, Source: PointSource.SupportForTheThrone,
            SupporterIdentifier: supporter);
        await Player.AddAsync(link, support);
        Assert.Equal(player, (await Player.GetAsync(link)).Replay().Find(supporter).Supports?.Identifier);
        await AssertFails(HttpStatusCode.Conflict, $"{draft.Players[1].Name} already supports {draft.Players[0].Name}",
            () => Player.AddAsync(link, support with { Number = number + 1 }));

        // The pause moves into its place, and must not keep any of it
        await Do(link, CompanionEventKind.PauseGame, null);
        await Player.UndoAsync(link, number);
        var companion = await Player.GetAsync(link);
        Assert.Equal((CompanionEventKind.PauseGame, null), (companion.Events[^1].Kind, companion.Events[^1].SupporterIdentifier));
        Assert.Null(companion.Replay().Find(supporter).Supports);
    }

    [Fact]
    public async Task Objectives_are_kept_with_the_game()
    {
        var (_, link) = await StartGame();
        var publics = AdminClients.GetRequiredService<PublicObjectiveClient>();
        var secrets = AdminClients.GetRequiredService<SecretObjectiveClient>();
        var name = new string('a', CompanionEvent.MaxTextLength + 1);
        var revealed = await publics.CreateAsync(new Post.PublicObjective { Name = name, Points = 2 });
        var secret = await secrets.CreateAsync(new Post.SecretObjective { Name = "Secret" });
        var player = (await Player.GetAsync(link)).Players[0].Person.Identifier;
        async Task<Companion> Add(CompanionEvent next) =>
            await Player.AddAsync(link, next with { Number = (await Player.GetAsync(link)).Events.Count + 1 });

        await AssertFails(HttpStatusCode.Conflict, "There is no such objective", () => Add(
            new CompanionEvent(0, CompanionEventKind.RevealObjective, Value: 1, Text: "Made up", ObjectiveIdentifier: Guid.NewGuid())));
        await AssertFails(HttpStatusCode.Conflict, "There is no such objective", () => Add(
            new CompanionEvent(0, CompanionEventKind.Score, player, 1, "Made up", PointSource.SecretObjective, Guid.NewGuid())));

        // The name and points are not up to whoever sends it
        var companion = await Add(new CompanionEvent(0, CompanionEventKind.RevealObjective, Value: 9, Text: "Wrong",
            ObjectiveIdentifier: revealed.Identifier));
        var objective = Assert.Single(companion.Replay().Objectives);
        Assert.Equal((revealed.Identifier, name[..^1], 2), (objective.Identifier, objective.Name, objective.Points));

        await publics.DeleteAsync(revealed.Identifier);
        await Add(new CompanionEvent(0, CompanionEventKind.Score, player, 2, null, PointSource.PublicObjective, revealed.Identifier));
        companion = await Add(new CompanionEvent(0, CompanionEventKind.Score, player, 1, null, PointSource.SecretObjective, secret.Identifier));

        Assert.Equal("Secret", companion.Events[^1].Text);
        Assert.Equal(player, Assert.Single(companion.Replay().Objectives[0].ScoredBy).Identifier);
        Assert.Equal(3, companion.Replay().Find(player).Points);
        Assert.Equivalent(companion, await Player.GetAsync(link), strict: true);
    }

    [Fact]
    public async Task Only_games_from_a_draft_with_the_same_players_can_be_reopened()
    {
        var recorded = await CreatePlay([await CreatePlayer(winner: true)]);
        await AssertFails(HttpStatusCode.Conflict, "Only games that came from a draft can be in progress",
            () => Plays.ReopenAsync(recorded.Identifier));
        await AssertFails(HttpStatusCode.NotFound, null, () => Player.GetByPlayAsync(recorded.Identifier));

        var (draft, link) = await StartGame();
        var identifier = draft.PlayIdentifier!.Value;
        await AssertFails(HttpStatusCode.Conflict, "The game is already in progress", () => Plays.ReopenAsync(identifier));
        await Plays.AbandonAsync(identifier);
        var change = new Hesketh.MecatolArchives.API.Data.Put.Play(await Plays.GetAsync(identifier));
        change.Players.First().PersonIdentifier = (await CreatePlayer()).PersonIdentifier;
        await Plays.UpdateAsync(change);

        await AssertFails(HttpStatusCode.Conflict, "The players have been changed since the game was in progress",
            () => Plays.ReopenAsync(identifier));
        // What happened can still be seen
        Assert.Contains((await Player.GetAsync(link)).Players, x => x.Faction == null);
    }
}
