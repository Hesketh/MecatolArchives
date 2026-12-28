using Hesketh.MecatolArchives.API.Data;
using Xunit;

namespace Hesketh.MecatolArchives.API.Tests;

/// <summary>
/// Covers what time is counted for, without the API
/// </summary>
public sealed class CompanionTimesTests
{
    private static readonly DateTime Start = new(2026, 12, 26, 12, 0, 0, DateTimeKind.Utc);

    /// <summary>
    /// A game between A, B and C, in which everything happens at a given minute
    /// </summary>
    private sealed class Game
    {
        private readonly List<CompanionEvent> _events = [];
        private readonly Companion _companion;

        public Game()
        {
            _companion = new Companion
            {
                Status = PlayStatus.InProgress,
                PointGoal = 10,
                Events = _events,
                Players = "ABC".Select((x, i) => new CompanionPlayer(new Person { Identifier = Id(x), Name = $"{x}" }, null, null, i + 1)).ToList()
            };
        }

        public CompanionState State => _companion.Replay();
        public CompanionTimes Times => _companion.MeasureTimes();

        public static Guid Id(char player) => new(player, 0, 0, new byte[8]);

        /// <param name="check">False for games from before there was an event for starting them</param>
        public Game At(double minute, CompanionEventKind kind, char? player = null, int value = 0, string? text = null,
            PointSource? source = null, bool check = true)
        {
            var next = new CompanionEvent(_events.Count + 1, kind, player is { } x ? Id(x) : null, value, text, source,
                kind == CompanionEventKind.RevealObjective ? Guid.NewGuid() : null, Start.AddMinutes(minute));
            if (check) Assert.Null(_companion.FindProblem(next));
            _events.Add(next);
            return this;
        }

        public string? Try(CompanionEventKind kind, char? player = null, int value = 0)
        {
            return _companion.FindProblem(new CompanionEvent(_events.Count + 1, kind, player is { } x ? Id(x) : null, value));
        }

        /// <summary>A to C pick 1 to 6 in that order and confirm them, all at once</summary>
        public Game Pick(double minute)
        {
            for (var card = 1; card <= 6; card++) At(minute, CompanionEventKind.PickCard, "ABC"[(card - 1) % 3], card);
            return At(minute, CompanionEventKind.ConfirmCards);
        }

        public Game Undo()
        {
            _events.RemoveAt(_events.Count - 1);
            return this;
        }

        public Game Finish()
        {
            _companion.Status = PlayStatus.Finished;
            return this;
        }

        public double Minutes(CompanionTimer timer, double at) => Times.Of(timer, Start.AddMinutes(at)).TotalMinutes;
        public double Player(char player, double at) => Minutes(CompanionTimer.ForPlayer(Id(player)), at);
        public double Card(int card, double at) => Minutes(CompanionTimer.ForCard(card), at);
        public double LatestUse(int card, double at) => Times.OfLatestUse(card, Start.AddMinutes(at)).TotalMinutes;
        public double Whole(double at) => Minutes(CompanionTimer.Game, at);

        /// <summary>Everything other than the whole game, which must add up to it</summary>
        public void AssertAddsUp(double at)
        {
            var parts = "ABC".Sum(x => Player(x, at)) + StrategyCard.All.Sum(x => Card(x, at)) +
                        Minutes(CompanionTimer.StatusPhase, at) + Minutes(CompanionTimer.AgendaPhase, at);
            Assert.Equal(Whole(at), parts, 6);
        }
    }

    [Fact]
    public void Nothing_counts_until_the_game_is_started()
    {
        var game = new Game().At(0, CompanionEventKind.RevealObjective, value: 1, text: "Expand Borders");
        Assert.Equal("The game has not started", game.Try(CompanionEventKind.PickCard, 'A', 1));
        Assert.Equal("The game has not started", game.Try(CompanionEventKind.PauseGame));
        Assert.Equal((0, null), (game.Whole(30), game.Times.Running));

        game.At(30, CompanionEventKind.StartGame);

        Assert.Equal("The game has already started", game.Try(CompanionEventKind.StartGame));
        Assert.Equal((2, 2, 0), (game.Whole(32), game.Player('A', 32), game.Player('B', 32)));
    }

    [Fact]
    public void Players_are_timed_until_they_use_a_strategy_card()
    {
        var game = new Game().At(0, CompanionEventKind.StartGame)
            .At(1, CompanionEventKind.PickCard, 'A', 3).At(3, CompanionEventKind.PickCard, 'B', 2).At(6, CompanionEventKind.PickCard, 'C', 1)
            .At(6, CompanionEventKind.PickCard, 'A', 4).At(6, CompanionEventKind.PickCard, 'B', 5).At(6, CompanionEventKind.PickCard, 'C', 6)
            .At(6, CompanionEventKind.ConfirmCards);
        Assert.Equal((1, 2, 3), (game.Player('A', 6), game.Player('B', 6), game.Player('C', 6)));

        // C takes a while to decide, and a strategy card counts until they end their turn
        game.At(10, CompanionEventKind.StrategicAction, 'C', 1);
        Assert.Equal((7, 5, 1), (game.Player('C', 15), game.Card(1, 15), game.Times.UsesOf(1)));
        game.At(16, CompanionEventKind.EndTurn, 'C').At(17, CompanionEventKind.TacticalAction, 'B').At(19, CompanionEventKind.EndTurn, 'B');
        Assert.Equal((7, 5, 6), (game.Player('C', 19), game.Player('B', 19), game.Card(1, 19)));

        // Choosing a speaker and scoring are part of the card, but another action is not
        game.At(20, CompanionEventKind.StrategicAction, 'A', 3).At(21, CompanionEventKind.BecomeSpeaker, 'B')
            .At(22, CompanionEventKind.Score, 'A', 1, source: PointSource.Imperial).At(24, CompanionEventKind.TacticalAction, 'A');
        Assert.Equal((4, 1 + 1 + 5), (game.Card(3, 29), game.Player('A', 29)));
        game.AssertAddsUp(29);
    }

    [Fact]
    public void Each_use_of_a_strategy_card_is_also_timed_by_itself()
    {
        var game = new Game().At(0, CompanionEventKind.StartGame).Pick(0)
            .At(1, CompanionEventKind.StrategicAction, 'A', 1).At(6, CompanionEventKind.EndTurn, 'A');
        Assert.Equal((5, 5), (game.LatestUse(1, 8), game.Card(1, 8)));

        // As if it was a later round, with a pause that does not count
        game.At(10, CompanionEventKind.StrategicAction, 'A', 1, check: false);
        Assert.Equal((0, 5), (game.LatestUse(1, 10), game.Card(1, 10)));
        game.At(12, CompanionEventKind.PauseGame, check: false).At(20, CompanionEventKind.ResumeGame, check: false);
        Assert.Equal((3, 8, 2), (game.LatestUse(1, 21), game.Card(1, 21), game.Times.UsesOf(1)));
        Assert.Equal(0, game.LatestUse(2, 21));
    }

    [Fact]
    public void Checking_the_strategy_cards_does_not_count_against_players()
    {
        var game = new Game().At(0, CompanionEventKind.StartGame);
        for (var card = 1; card <= 6; card++) game.At(0, CompanionEventKind.PickCard, "ABC"[(card - 1) % 3], card);
        Assert.Equal(2, game.Minutes(CompanionTimer.StrategyPhase, 2));

        // Games from before then counted that time for whoever went first
        game.At(3, CompanionEventKind.TacticalAction, 'A', check: false);
        Assert.Equal((0, 4), (game.Minutes(CompanionTimer.StrategyPhase, 4), game.Player('A', 4)));
        game.Undo().At(3, CompanionEventKind.ConfirmCards).At(4, CompanionEventKind.TacticalAction, 'A');
        Assert.Equal((3, 2), (game.Minutes(CompanionTimer.StrategyPhase, 5), game.Player('A', 5)));
    }

    /// <summary>A game in which A has just used Imperial, 10 minutes after it started</summary>
    private static Game UseImperial()
    {
        var game = new Game().At(0, CompanionEventKind.StartGame);
        foreach (var (player, card) in "ABCABC".Zip([1, 2, 3, 8, 4, 5])) game.At(0, CompanionEventKind.PickCard, player, card);
        return game.At(0, CompanionEventKind.ConfirmCards).At(10, CompanionEventKind.StrategicAction, 'A', 8);
    }

    [Fact]
    public void The_primary_of_imperial_counts_for_the_player()
    {
        var game = UseImperial();
        Assert.Equal((12, 0, 1), (game.Player('A', 12), game.Card(8, 12), game.Times.UsesOf(8)));

        game.At(13, CompanionEventKind.Score, 'A', 1, source: PointSource.Imperial).At(15, CompanionEventKind.CompletePrimary, 'A')
            .At(19, CompanionEventKind.EndTurn, 'A');
        Assert.Equal((15, 4), (game.Player('A', 19), game.Card(8, 19)));
        game.AssertAddsUp(19);
    }

    [Fact]
    public void Imperial_counts_for_the_card_in_games_from_before_its_primary_was_finished()
    {
        var game = UseImperial().At(12, CompanionEventKind.PauseGame).At(15, CompanionEventKind.ResumeGame)
            .At(16, CompanionEventKind.Score, 'A', 1, source: PointSource.Imperial).At(19, CompanionEventKind.EndTurn, 'A', check: false);
        Assert.Equal((10, 6), (game.Player('A', 19), game.Card(8, 19)));
        Assert.False(game.State.IsDoingPrimary);
        game.AssertAddsUp(19);
    }

    [Fact]
    public void Agendas_do_not_count_against_players()
    {
        var game = new Game().At(0, CompanionEventKind.StartGame).Pick(0).At(0, CompanionEventKind.Score, 'A', 1, source: PointSource.Custodians);
        while (game.State is { Phase: CompanionPhase.Action, Current: { } current } state)
        {
            if (state.IsChoosingSpeaker)
            {
                // Given back to A, who is the speaker
                game.At(0, CompanionEventKind.BecomeSpeaker, 'B').At(0, CompanionEventKind.BecomeSpeaker, 'A');
                continue;
            }

            var card = current.Cards.Except(current.UsedCards).FirstOrDefault();
            var kind = state.HasActed ? CompanionEventKind.EndTurn : card == 0 ? CompanionEventKind.Pass : CompanionEventKind.StrategicAction;
            game.At(0, kind, current.Person.Name[0], state.HasActed ? 0 : card);
        }

        // Scoring is done by one player at a time, unlike the rest of the status phase
        game.At(1, CompanionEventKind.EndScoring, 'A').At(3, CompanionEventKind.EndScoring, 'B').At(6, CompanionEventKind.EndScoring, 'C');
        for (var step = StatusStep.RevealObjective; step <= StatusStep.Last; step = StatusStep.EndOf(step) + 1) game.At(10, CompanionEventKind.CompleteStep, value: StatusStep.EndOf(step));
        Assert.Equal(CompanionPhase.Agenda, game.State.Phase);
        Assert.Equal(4, game.Minutes(CompanionTimer.StatusPhase, 10));

        for (var agenda = 0; agenda < 2; agenda++)
        {
            var minute = 10 + agenda * 10;
            game.At(minute + 2, CompanionEventKind.RevealAgenda, value: (int)AgendaChoice.ForOrAgainst);
            foreach (var player in "BCA") game.At(minute + 5, CompanionEventKind.Vote, player, 1, "For");
            game.At(minute + 10, CompanionEventKind.ResolveAgenda, text: "For");
        }

        Assert.Equal((CompanionPhase.Strategy, 2), (game.State.Phase, game.State.Round));
        Assert.Equal(20, game.Minutes(CompanionTimer.AgendaPhase, 35));
        // A is the speaker, so they are the one being waited for since
        Assert.Equal((1 + 5, 2, 3), (game.Player('A', 35), game.Player('B', 35), game.Player('C', 35)));
        game.AssertAddsUp(35);
    }

    [Fact]
    public void Nothing_counts_or_happens_while_paused()
    {
        var game = new Game().At(0, CompanionEventKind.StartGame);
        Assert.Equal("The game is not paused", game.Try(CompanionEventKind.ResumeGame));
        game.At(2, CompanionEventKind.PauseGame);
        Assert.Equal((2, 2, null), (game.Whole(60), game.Player('A', 60), game.Times.Running));
        Assert.Equal("The game is paused", game.Try(CompanionEventKind.PickCard, 'A', 1));
        Assert.Equal("The game is paused", game.Try(CompanionEventKind.RevealObjective));
        Assert.Equal("The game is already paused", game.Try(CompanionEventKind.PauseGame));

        game.At(60, CompanionEventKind.ResumeGame);

        Assert.Equal((5, 5), (game.Whole(63), game.Player('A', 63)));
    }

    [Fact]
    public void Taking_something_back_gives_its_time_to_what_was_happening_before()
    {
        var game = new Game().At(0, CompanionEventKind.StartGame).Pick(0).At(1, CompanionEventKind.StrategicAction, 'A', 1);
        Assert.Equal((1, 4), (game.Player('A', 5), game.Card(1, 5)));

        game.Undo();

        Assert.Equal((5, 0, 0), (game.Player('A', 5), game.Card(1, 5), game.Times.UsesOf(1)));
    }

    [Fact]
    public void Finished_games_stop_at_the_last_thing_that_happened()
    {
        var game = new Game().At(0, CompanionEventKind.StartGame).At(5, CompanionEventKind.PickCard, 'A', 1);
        Assert.Equal(60, game.Whole(60));
        Assert.Equal(5, game.Finish().Whole(60));
        Assert.Equal(0, new Game().Finish().Whole(60));
    }

    [Fact]
    public void Games_from_before_they_could_be_started_count_from_the_first_strategy_card()
    {
        var game = new Game().At(0, CompanionEventKind.RevealObjective, value: 1, text: "Expand Borders")
            .At(10, CompanionEventKind.PickCard, 'A', 1, check: false).At(12, CompanionEventKind.PickCard, 'B', 2);

        Assert.True(game.State.Started);
        Assert.Equal((5, 2), (game.Whole(15), game.Player('B', 12)));
    }

    [Fact]
    public void Times_can_be_measured_up_to_a_moment()
    {
        var companion = new Companion
        {
            Status = PlayStatus.InProgress,
            Players = [new CompanionPlayer(new Person { Identifier = Game.Id('A') }, null, null, 1)],
            Events = [new CompanionEvent(1, CompanionEventKind.StartGame, UtcTime: Start)]
        };

        var times = companion.MeasureTimes(Start.AddMinutes(3));

        Assert.Null(times.Running);
        Assert.Equal(TimeSpan.FromMinutes(3), times.Of(CompanionTimer.Game, Start.AddHours(1)));
        // A clock that is behind does not take any time away
        Assert.Equal(TimeSpan.Zero, companion.MeasureTimes().Of(CompanionTimer.Game, Start.AddMinutes(-1)));
    }
}
