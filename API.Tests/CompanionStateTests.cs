using Hesketh.MecatolArchives.API.Data;
using Xunit;

namespace Hesketh.MecatolArchives.API.Tests;

/// <summary>
/// Covers the rules of the game, without the API
/// </summary>
public sealed class CompanionStateTests
{
    private static readonly Guid Naalu = Guid.Parse("2002e0b3-603f-4b66-8268-2ca8ab2bfce4");

    /// <summary>
    /// A game with players named A, B, C and so on, clockwise
    /// </summary>
    private sealed class Game
    {
        private readonly List<CompanionEvent> _events = [];
        private readonly Companion _companion;

        /// <param name="order">The players in the speaker order of the first round</param>
        /// <param name="started">Whether to start it straight away</param>
        public Game(string order, char? naalu = null, bool started = true)
        {
            _companion = new Companion
            {
                Status = PlayStatus.InProgress,
                PointGoal = 10,
                Events = _events,
                Players = order.Order().Select(x => new CompanionPlayer(
                    new Person { Identifier = Id(x), Name = $"{x}" },
                    new Faction { Identifier = x == naalu ? Naalu : Guid.NewGuid() }, null, order.IndexOf(x) + 1)).ToList()
            };
            if (started) Do(CompanionEventKind.StartGame);
        }

        public CompanionState State => _companion.Replay();
        public char? Current => State.Current?.Person.Name[0];

        public static Guid Id(char player) => new(player, 0, 0, new byte[8]);

        public string? Try(CompanionEventKind kind, char? player = null, int value = 0, string? text = null, PointSource? source = null)
        {
            return Add(new CompanionEvent(_events.Count + 1, kind, player is { } x ? Id(x) : null, value, text, source));
        }

        public Game Do(CompanionEventKind kind, char? player = null, int value = 0, string? text = null, PointSource? source = null)
        {
            Assert.Null(Try(kind, player, value, text, source));
            return this;
        }

        public string? TryReveal(string objective, int points = 1)
        {
            return Add(new CompanionEvent(_events.Count + 1, CompanionEventKind.RevealObjective, null, points, objective,
                ObjectiveIdentifier: ObjectiveId(objective)));
        }

        public Game Reveal(string objective, int points = 1)
        {
            Assert.Null(TryReveal(objective, points));
            return this;
        }

        public string? TryAgenda(string? name, AgendaType? type, AgendaChoice choice = AgendaChoice.ForOrAgainst,
            CompanionEventKind kind = CompanionEventKind.RevealAgenda)
        {
            return Add(new CompanionEvent(_events.Count + 1, kind, null, (int)choice, name, AgendaType: type));
        }

        public string? TryLaw(string? name, AgendaChoice choice = AgendaChoice.ForOrAgainst, string? elected = null,
            AgendaType type = AgendaType.Law)
        {
            return Add(new CompanionEvent(_events.Count + 1, CompanionEventKind.EnactLaw, null, (int)choice, name,
                AgendaType: type, Elected: elected));
        }

        public string? TryChange(CompanionEventKind kind, int law, string? elected)
        {
            return Add(new CompanionEvent(_events.Count + 1, kind, null, law, Elected: elected));
        }

        public string? TryObjective(char player, string objective, int points = 1, PointSource source = PointSource.PublicObjective)
        {
            return Add(new CompanionEvent(_events.Count + 1, CompanionEventKind.Score, Id(player), points, objective, source,
                ObjectiveId(objective)));
        }

        public static Guid ObjectiveId(string objective) => new(objective[0], 1, 0, new byte[8]);

        /// <returns>What is recorded, whatever its number says</returns>
        public string? TryEvent(CompanionEvent next) => Add(next with { Number = _events.Count + 1 });

        private string? Add(CompanionEvent next)
        {
            var problem = _companion.FindProblem(next);
            if (problem == null) _events.Add(next);
            return problem;
        }

        /// <summary>Adds something that is no longer allowed, but was when older games were played</summary>
        public Game Force(CompanionEventKind kind, int value, char? player = null)
        {
            _events.Add(new CompanionEvent(_events.Count + 1, kind, player is { } x ? Id(x) : null, value));
            return this;
        }

        public Game Undo()
        {
            _events.RemoveAt(_events.Count - 1);
            return this;
        }

        /// <summary>Picks cards for whoever's turn it is, one after the other, and confirms them after the last</summary>
        public Game Pick(params int[] cards)
        {
            PickOnly(cards);
            return State.IsCheckingCards ? Do(CompanionEventKind.ConfirmCards) : this;
        }

        public Game PickOnly(params int[] cards)
        {
            foreach (var card in cards)
                Do(CompanionEventKind.PickCard, Current, card);
            return this;
        }

        public Game Score(char player, PointSource source, int points = 1)
        {
            return Do(CompanionEventKind.Score, player, points, source: source);
        }

        public string? TrySupport(char supporter, char player, int points = 1, PointSource source = PointSource.SupportForTheThrone)
        {
            return Add(new CompanionEvent(_events.Count + 1, CompanionEventKind.Score, Id(player), points, Source: source,
                SupporterIdentifier: Id(supporter)));
        }

        public string? TryScore(char player, PointSource source, int points = 1)
        {
            return Try(CompanionEventKind.Score, player, points, source: source);
        }

        /// <summary>Nobody scores anything else, and the rest of the steps are done</summary>
        public Game FinishStatus()
        {
            while (State is { IsScoring: true, Current: { } current })
                Do(CompanionEventKind.EndScoring, current.Person.Name[0]);
            while (State.Phase == CompanionPhase.Status)
                Do(CompanionEventKind.CompleteStep, value: StatusStep.EndOf(State.Step));
            return this;
        }

        /// <summary>Chooses somebody else after Politics, and then gives the token back so that nothing changes</summary>
        public Game ReturnSpeaker()
        {
            var speaker = State.Speaker;
            return Do(CompanionEventKind.BecomeSpeaker, State.Players.First(x => !x.Eliminated && x.Identifier != speaker.Identifier).Person.Name[0])
                .Do(CompanionEventKind.BecomeSpeaker, speaker.Person.Name[0]);
        }

        /// <summary>Everybody uses their cards and passes</summary>
        public Game FinishActions()
        {
            while (State is { Phase: CompanionPhase.Action, Current: { } current } state)
            {
                var player = current.Person.Name[0];
                var card = current.Cards.Except(current.UsedCards).FirstOrDefault();
                if (state.IsChoosingSpeaker) ReturnSpeaker();
                else if (state.IsDoingPrimary) Do(CompanionEventKind.CompletePrimary, player);
                else if (state.HasActed) Do(CompanionEventKind.EndTurn, player);
                else if (card == 0) Do(CompanionEventKind.Pass, player);
                else Do(CompanionEventKind.StrategicAction, player, card);
            }

            return this;
        }
    }

    private static string Names(IEnumerable<CompanionPlayerState> players)
    {
        return string.Concat(players.Select(x => x.Person.Name));
    }

    [Fact]
    public void The_first_round_is_picked_in_the_drafted_order_and_later_ones_clockwise()
    {
        var game = new Game("CAEBD");
        Assert.Equal("CAEBD", Names(game.State.PickOrder));
        game.Pick(1, 2, 3, 4, 5);
        Assert.Equal(CompanionPhase.Action, game.State.Phase);

        game.FinishActions().FinishStatus();

        Assert.Equal((2, CompanionPhase.Strategy), (game.State.Round, game.State.Phase));
        Assert.Equal("CDEAB", Names(game.State.PickOrder));
        game.Do(CompanionEventKind.BecomeSpeaker, 'E');
        Assert.Equal(('E', "EABCD"), (game.Current!.Value, Names(game.State.PickOrder)));
        game.Pick(1);
        Assert.Equal("The speaker cannot change now", game.Try(CompanionEventKind.BecomeSpeaker, 'A'));
    }

    [Theory]
    [InlineData("ABC", 2)]
    [InlineData("ABCD", 2)]
    [InlineData("ABCDE", 1)]
    [InlineData("ABCDEFGH", 1)]
    public void Up_to_four_players_have_two_strategy_cards(string players, int cards)
    {
        var game = new Game(players);
        var picked = "";
        for (var card = 1; game.State.Phase == CompanionPhase.Strategy; card++)
        {
            picked += game.Current;
            game.Pick(card);
        }

        Assert.Equal(string.Concat(Enumerable.Repeat(players, cards)), picked);
        Assert.All(game.State.Players, x => Assert.Equal(cards, x.Cards.Count));
    }

    [Fact]
    public void Trade_goods_build_up_on_cards_until_they_are_picked()
    {
        var game = new Game("ABCDEF").Pick(1, 2, 3, 4, 5, 6);
        Assert.Equal((0, 1, 1), (game.State.TradeGoodsOn(1), game.State.TradeGoodsOn(7), game.State.TradeGoodsOn(8)));

        game.FinishActions().FinishStatus().Pick(7, 1, 2, 3, 4, 5);

        Assert.Equal((1, 0, 2), (game.State.TradeGoodsOn(6), game.State.TradeGoodsOn(7), game.State.TradeGoodsOn(8)));
    }

    [Fact]
    public void Picks_that_are_not_allowed_are_refused()
    {
        var game = new Game("ABC");
        Assert.Equal("It is the turn of A", game.Try(CompanionEventKind.PickCard, 'B', 1));
        Assert.Equal("There is no such strategy card", game.Try(CompanionEventKind.PickCard, 'A', 9));
        Assert.Equal("They are not in this game", game.Try(CompanionEventKind.PickCard, 'Z', 1));
        Assert.Equal("They are not in this game", game.Try(CompanionEventKind.PickCard, null, 1));
        Assert.Equal("It is not the action phase", game.Try(CompanionEventKind.Pass, 'A'));
        game.Pick(1);
        Assert.Equal("That strategy card has already been picked", game.Try(CompanionEventKind.PickCard, 'B', 1));
    }

    [Fact]
    public void Strategy_cards_can_change_hands_before_the_action_phase()
    {
        const string tooEarly = "The strategy cards can only be changed once they have all been picked";
        var game = new Game("ABCDE").PickOnly(1, 2, 3, 4);
        Assert.Equal(tooEarly, game.Try(CompanionEventKind.SwapCards, value: 12));
        Assert.Equal(tooEarly, game.Try(CompanionEventKind.GiveCard, 'A', 2));
        Assert.Equal(tooEarly, game.Try(CompanionEventKind.ConfirmCards));

        game.PickOnly(5);
        Assert.Equal((CompanionPhase.Strategy, true, null), (game.State.Phase, game.State.IsCheckingCards, game.Current));
        Assert.Equal("It is not the action phase", game.Try(CompanionEventKind.TacticalAction, 'A'));
        Assert.Equal("There is no such strategy card", game.Try(CompanionEventKind.SwapCards, value: 19));
        Assert.Equal("There is no such strategy card", game.Try(CompanionEventKind.SwapCards, value: 1));
        Assert.Equal("Those strategy cards are already in the same place", game.Try(CompanionEventKind.SwapCards, value: 67));
        Assert.Equal("A already has that strategy card", game.Try(CompanionEventKind.GiveCard, 'A', 1));

        // With another player, then with one that nobody has, and then without anything in return
        game.Do(CompanionEventKind.SwapCards, value: 15).Do(CompanionEventKind.SwapCards, value: 28).Do(CompanionEventKind.GiveCard, 'D', 3);
        Assert.Equal(["5", "8", "", "34", "1"], game.State.Players.Select(x => string.Concat(x.Cards)));
        // Nobody picks again because of that
        game.Do(CompanionEventKind.BecomeSpeaker, 'C');
        Assert.True(game.State.IsCheckingCards);

        game.Do(CompanionEventKind.ConfirmCards);
        Assert.Equal((CompanionPhase.Action, false, 'E'), (game.State.Phase, game.State.IsCheckingCards, game.Current!.Value));
        Assert.Equal((1, 1, 0), (game.State.TradeGoodsOn(2), game.State.TradeGoodsOn(6), game.State.TradeGoodsOn(8)));
        Assert.Equal(tooEarly, game.Try(CompanionEventKind.SwapCards, value: 12));

        game.FinishActions().FinishStatus().PickOnly(1, 2, 3, 4, 5);
        Assert.True(game.State.IsCheckingCards);
    }

    [Fact]
    public void Checks_and_balances_has_players_pick_for_each_other()
    {
        var game = new Game("ABCDE");
        Assert.Null(game.TryLaw("Checks and Balances"));
        Assert.Equal((true, "BCDE"), (game.State.GivesCards, Names(game.State.CardRecipients)));
        game.PickOnly(1);
        Assert.Equal((1, 'A'), (game.State.CardToGive, game.Current!.Value));
        Assert.Equal("Leadership must be given to another player first", game.Try(CompanionEventKind.PickCard, 'A', 2));
        Assert.Equal("That is not the strategy card that was picked", game.Try(CompanionEventKind.GiveCard, 'B', 2));
        Assert.Equal("A cannot be given a strategy card", game.Try(CompanionEventKind.GiveCard, 'A', 1));

        // B still picks after being given one, but cannot be given another
        game.Do(CompanionEventKind.GiveCard, 'B', 1);
        Assert.Equal((null, 'B'), (game.State.CardToGive, game.Current!.Value));
        game.PickOnly(2).Do(CompanionEventKind.GiveCard, 'A', 2).PickOnly(3);
        Assert.Equal("B cannot be given a strategy card", game.Try(CompanionEventKind.GiveCard, 'B', 3));
        game.Do(CompanionEventKind.GiveCard, 'D', 3).PickOnly(4).Do(CompanionEventKind.GiveCard, 'C', 4);

        // Nobody else is left without one, so the last player keeps it
        game.PickOnly(8);
        Assert.Equal((true, null), (game.State.IsCheckingCards, game.State.CardToGive));
        Assert.Equal(["2", "1", "4", "3", "8"], game.State.Players.Select(x => string.Concat(x.Cards)));
        game.Do(CompanionEventKind.ConfirmCards);
        Assert.Equal('B', game.Current);
    }

    [Theory]
    [InlineData("ABC")]
    [InlineData("ABCD")]
    [InlineData("ABCDEFGH")]
    public void Everybody_has_enough_strategy_cards_with_checks_and_balances(string players)
    {
        var game = new Game(players);
        Assert.Null(game.TryLaw("Checks and Balances"));
        var picked = "";
        for (var card = 1; !game.State.IsCheckingCards; card++)
        {
            picked += game.Current;
            game.PickOnly(card);
            if (game.State.CardToGive != null) game.Do(CompanionEventKind.GiveCard, game.State.CardRecipients.Last().Person.Name[0], card);
        }

        Assert.All(game.State.Players, x => Assert.Equal(game.State.CardsPerPlayer, x.Cards.Count));
        Assert.Equal(string.Concat(Enumerable.Repeat(players, game.State.CardsPerPlayer)), picked);
    }

    [Fact]
    public void Checks_and_balances_can_be_interrupted()
    {
        var game = new Game("ABCDE");
        Assert.Null(game.TryLaw("Checks and Balances"));
        var law = game.State.Laws[0].Number;

        // Whoever picked it keeps it if the law is repealed
        game.PickOnly(1).Do(CompanionEventKind.DiscardLaw, value: law);
        Assert.Equal((null, 'B', "1"), (game.State.CardToGive, game.Current!.Value, string.Concat(game.State.Players[0].Cards)));
        game.Undo().Do(CompanionEventKind.GiveCard, 'E', 1).PickOnly(2);

        // The card is given back when they are eliminated
        game.Do(CompanionEventKind.Eliminate, 'B');
        Assert.Equal((null, 'C', null), (game.State.CardToGive, game.Current!.Value, game.State.HolderOf(2)));
        // C picks for A, D for C, and E already has one but D does not
        game.PickOnly(2).Do(CompanionEventKind.GiveCard, 'A', 2).PickOnly(3).Do(CompanionEventKind.GiveCard, 'C', 3).PickOnly(4)
            .Do(CompanionEventKind.GiveCard, 'D', 4);
        Assert.True(game.State.IsCheckingCards);
    }

    [Fact]
    public void Everybody_gets_a_card_after_an_elimination_with_checks_and_balances()
    {
        var game = new Game("ABCDE");
        Assert.Null(game.TryLaw("Checks and Balances"));
        // The card that E was given goes with them
        game.PickOnly(1).Do(CompanionEventKind.GiveCard, 'E', 1).PickOnly(2).Do(CompanionEventKind.GiveCard, 'C', 2)
            .Do(CompanionEventKind.Eliminate, 'E').PickOnly(3).Do(CompanionEventKind.GiveCard, 'A', 3)
            .PickOnly(4).Do(CompanionEventKind.GiveCard, 'B', 4);
        // Everybody has picked, but D has no card yet
        Assert.Equal('D', game.Current);
        game.PickOnly(5);
        Assert.Equal((true, "5"), (game.State.IsCheckingCards, string.Concat(game.State.Players[3].Cards)));
    }

    [Fact]
    public void Games_from_before_strategy_cards_were_given_go_on()
    {
        var game = new Game("ABC");
        Assert.Null(game.TryLaw("Checks and Balances"));
        for (var card = 1; card <= 6; card++) game.Force(CompanionEventKind.PickCard, card, "ABC"[(card - 1) % 3]);
        Assert.Equal(["14", "25", "36"], game.State.Players.Select(x => string.Concat(x.Cards)));
        game.Force(CompanionEventKind.TacticalAction, 0, 'A');
        Assert.Equal((CompanionPhase.Action, null), (game.State.Phase, game.State.CardToGive));
    }

    [Fact]
    public void Games_from_before_strategy_cards_were_confirmed_go_straight_on()
    {
        var game = new Game("ABC").PickOnly(1, 2, 3, 4, 5, 6).Force(CompanionEventKind.TacticalAction, 0, 'A');
        Assert.Equal((CompanionPhase.Action, 'A', true, 1), (game.State.Phase, game.Current!.Value, game.State.HasActed, game.State.TradeGoodsOn(7)));
        game.Do(CompanionEventKind.EndTurn, 'A');
        Assert.Equal('B', game.Current);
    }

    [Fact]
    public void Turns_go_in_initiative_order_until_everybody_has_passed()
    {
        // A has 3 and 8, B has 5 and 6, and C has 1 and 7
        var game = new Game("ABC").Pick(8, 5, 1, 3, 6, 7);
        Assert.Equal("CAB", Names(game.State.InitiativeOrder));

        Assert.Equal("They must take an action or pass", game.Try(CompanionEventKind.EndTurn, 'C'));
        Assert.Equal("They must use their strategy cards before passing", game.Try(CompanionEventKind.Pass, 'C'));
        Assert.Equal("C does not have that strategy card", game.Try(CompanionEventKind.StrategicAction, 'C', 3));
        game.Do(CompanionEventKind.StrategicAction, 'C', 1);
        Assert.Equal("That strategy card has already been used", game.Try(CompanionEventKind.StrategicAction, 'C', 1));
        Assert.Equal('C', game.Current);
        game.Do(CompanionEventKind.EndTurn, 'C');
        Assert.Equal("It is the turn of A", game.Try(CompanionEventKind.TacticalAction, 'B'));
        game.Do(CompanionEventKind.TacticalAction, 'A').Do(CompanionEventKind.EndTurn, 'A')
            .Do(CompanionEventKind.ComponentAction, 'B').Do(CompanionEventKind.EndTurn, 'B')
            .Do(CompanionEventKind.StrategicAction, 'C', 7);
        Assert.Equal("They have already taken an action this turn", game.Try(CompanionEventKind.Pass, 'C'));
        game.Do(CompanionEventKind.EndTurn, 'C').Do(CompanionEventKind.StrategicAction, 'A', 3).ReturnSpeaker().Do(CompanionEventKind.EndTurn, 'A')
            .Do(CompanionEventKind.StrategicAction, 'B', 5).Do(CompanionEventKind.EndTurn, 'B')
            .Do(CompanionEventKind.Pass, 'C')
            .Do(CompanionEventKind.StrategicAction, 'A', 8).Do(CompanionEventKind.CompletePrimary, 'A').Do(CompanionEventKind.EndTurn, 'A')
            .Do(CompanionEventKind.StrategicAction, 'B', 6).Do(CompanionEventKind.EndTurn, 'B')
            .Do(CompanionEventKind.Pass, 'A');

        // The last player can go on for as long as they like
        game.Do(CompanionEventKind.TacticalAction, 'B').Do(CompanionEventKind.EndTurn, 'B');
        Assert.Equal((1, 'B'), (game.State.Round, game.Current!.Value));
        game.Do(CompanionEventKind.Pass, 'B');
        Assert.Equal(CompanionPhase.Status, game.State.Phase);
        game.Undo();
        Assert.Equal((CompanionPhase.Action, 'B'), (game.State.Phase, game.Current!.Value));
    }

    [Fact]
    public void The_turn_ends_once_everybody_is_done_with_a_strategy_card()
    {
        var game = new Game("ABCDE").Pick(3, 2, 4, 5, 6).Do(CompanionEventKind.TacticalAction, 'B');
        Assert.Equal("That strategy card is not being resolved", game.Try(CompanionEventKind.FinishFollowing, 'A', 2));
        Assert.Empty(game.State.Following);
        game.Do(CompanionEventKind.StrategicAction, 'B', 2);
        Assert.Equal("ABCDE", Names(game.State.Following));
        Assert.Equal("That strategy card is not being resolved", game.Try(CompanionEventKind.FinishFollowing, 'A', 3));

        foreach (var player in "CBDE") game.Do(CompanionEventKind.FinishFollowing, player, 2);
        Assert.Equal("C is already done", game.Try(CompanionEventKind.FinishFollowing, 'C', 2));
        Assert.Equal(("A", 'B', 2), (Names(game.State.Following), game.Current!.Value, game.State.ResolvingCard));
        game.Do(CompanionEventKind.FinishFollowing, 'A', 2);
        Assert.Equal(('A', null, false), (game.Current!.Value, game.State.ResolvingCard, game.State.HasActed));

        // Others can be done before the speaker is chosen, but not whoever has to choose
        game.Do(CompanionEventKind.StrategicAction, 'A', 3).Do(CompanionEventKind.FinishFollowing, 'B', 3);
        Assert.Equal("ACDE", Names(game.State.Following));
        Assert.Equal("The new speaker must be chosen first", game.Try(CompanionEventKind.FinishFollowing, 'A', 3));
        game.Do(CompanionEventKind.BecomeSpeaker, 'D').Do(CompanionEventKind.FinishFollowing, 'A', 3);

        // It can be moved on without the rest, and nobody is waited for once they are eliminated
        game.Do(CompanionEventKind.EndTurn, 'A');
        Assert.Equal('C', game.Current);
        game.Undo().Do(CompanionEventKind.FinishFollowing, 'C', 3).Do(CompanionEventKind.FinishFollowing, 'D', 3)
            .Do(CompanionEventKind.Eliminate, 'E');
        Assert.Equal(('C', null), (game.Current!.Value, game.State.ResolvingCard));
    }

    [Fact]
    public void Using_politics_asks_for_a_new_speaker()
    {
        var game = new Game("ABCDE").Pick(3, 2, 4, 5, 6).Do(CompanionEventKind.StrategicAction, 'B', 2);
        Assert.False(game.State.IsChoosingSpeaker);
        game.Do(CompanionEventKind.EndTurn, 'B').Do(CompanionEventKind.StrategicAction, 'A', 3);
        Assert.True(game.State.IsChoosingSpeaker);
        Assert.Equal("A is already the speaker", game.Try(CompanionEventKind.BecomeSpeaker, 'A'));

        game.Do(CompanionEventKind.BecomeSpeaker, 'D');
        Assert.Equal((false, "D", 'A'), (game.State.IsChoosingSpeaker, game.State.Speaker.Person.Name, game.Current!.Value));

        // Nothing else can be done in the turn until somebody is chosen
        game.Undo();
        foreach (var kind in new[] { CompanionEventKind.EndTurn, CompanionEventKind.TacticalAction, CompanionEventKind.ComponentAction })
            Assert.Equal("The new speaker must be chosen first", game.Try(kind, 'A'));
        game.Do(CompanionEventKind.BecomeSpeaker, 'D').Do(CompanionEventKind.EndTurn, 'A');
        Assert.Equal((false, "D", 'C'), (game.State.IsChoosingSpeaker, game.State.Speaker.Person.Name, game.Current!.Value));
    }

    [Fact]
    public void The_last_player_left_does_not_have_to_choose_a_speaker()
    {
        var game = new Game("ABC").Pick(3, 1, 2, 4, 5, 6).Do(CompanionEventKind.TacticalAction, 'B').Do(CompanionEventKind.EndTurn, 'B')
            .Do(CompanionEventKind.TacticalAction, 'C').Do(CompanionEventKind.EndTurn, 'C').Do(CompanionEventKind.StrategicAction, 'A', 3)
            .Do(CompanionEventKind.Eliminate, 'B');
        Assert.True(game.State.IsChoosingSpeaker);

        game.Do(CompanionEventKind.Eliminate, 'C');

        Assert.False(game.State.IsChoosingSpeaker);
        game.Do(CompanionEventKind.EndTurn, 'A');
    }

    [Fact]
    public void Points_are_scored_with_imperial_before_the_turn_goes_on()
    {
        var game = new Game("ABC").Reveal("Expand Borders").Pick(1, 2, 3, 8, 4, 5);
        Assert.Equal("There is no primary ability to finish", game.Try(CompanionEventKind.CompletePrimary, 'A'));
        game.Do(CompanionEventKind.StrategicAction, 'A', 8);
        Assert.Equal((true, false, false), (game.State.IsDoingPrimary, game.State.ImperialObjectiveScored, game.State.ImperialPointScored));
        foreach (var kind in new[] { CompanionEventKind.EndTurn, CompanionEventKind.TacticalAction, CompanionEventKind.ComponentAction })
            Assert.Equal("The primary ability of Imperial must be finished first", game.Try(kind, 'A'));
        Assert.Equal("It is the turn of A", game.Try(CompanionEventKind.CompletePrimary, 'B'));

        // Points of others are not from the card
        game.Score('B', PointSource.PublicObjective);
        Assert.False(game.State.ImperialObjectiveScored);
        Assert.Null(game.TryObjective('A', "Expand Borders"));
        game.Score('A', PointSource.Imperial);
        Assert.Equal((true, true, 2), (game.State.ImperialObjectiveScored, game.State.ImperialPointScored, game.State.Find(Game.Id('A')).Points));

        game.Do(CompanionEventKind.CompletePrimary, 'A');
        Assert.Equal((false, true, 8), (game.State.IsDoingPrimary, game.State.HasActed, game.State.ResolvingCard));
        game.Do(CompanionEventKind.TacticalAction, 'A').Do(CompanionEventKind.EndTurn, 'A');
        Assert.Equal('B', game.Current);
    }

    [Fact]
    public void The_latest_action_is_known_until_the_turn_ends()
    {
        var game = new Game("ABCDE").Pick(1, 2, 3, 4, 5);
        Assert.Null(game.State.Action);
        game.Do(CompanionEventKind.StrategicAction, 'A', 1);
        Assert.Equal((CompanionEventKind.StrategicAction, 1), (game.State.Action, game.State.ResolvingCard));
        game.Do(CompanionEventKind.TacticalAction, 'A');
        Assert.Equal((CompanionEventKind.TacticalAction, null), (game.State.Action, game.State.ResolvingCard));
        game.Do(CompanionEventKind.EndTurn, 'A');
        Assert.Null(game.State.Action);
    }

    [Fact]
    public void Naalu_go_first_unless_they_give_it_away()
    {
        var game = new Game("ABCDE", naalu: 'E').Pick(1, 2, 3, 4, 5);
        Assert.Equal("EABCD", Names(game.State.InitiativeOrder));

        game.Do(CompanionEventKind.GoFirst, 'C');
        Assert.Equal(("CABDE", 'C'), (Names(game.State.InitiativeOrder), game.Current!.Value));
        game.Do(CompanionEventKind.TacticalAction, 'C');
        Assert.Equal("That can only be done before anybody takes an action", game.Try(CompanionEventKind.GoFirst, 'A'));

        // Only for that round
        game.FinishActions().FinishStatus().Pick(1, 2, 3, 4, 5);
        Assert.Equal('E', game.Current);

        Assert.False(new Game("ABCDE").Pick(1, 2, 3, 4, 5).State.CanChangeFirst);
    }

    [Fact]
    public void Eliminated_players_are_left_out()
    {
        var game = new Game("ABCDE").Pick(1, 2, 3, 4, 5);
        game.Do(CompanionEventKind.TacticalAction, 'A').Do(CompanionEventKind.EndTurn, 'A');

        // On their own turn, which goes to the next player
        game.Do(CompanionEventKind.Eliminate, 'B');
        Assert.Equal('C', game.Current);
        Assert.Equal("B has been eliminated", game.Try(CompanionEventKind.BecomeSpeaker, 'B'));

        // The speaker token goes to the left
        game.Do(CompanionEventKind.Eliminate, 'A');
        Assert.Equal(("C", 'C'), (game.State.Speaker.Person.Name, game.Current!.Value));

        // There is still only one card for each, as five players started
        game.FinishActions().FinishStatus();
        Assert.Equal((2, "CDE", 1), (game.State.Round, Names(game.State.PickOrder), game.State.CardsPerPlayer));

        game.Do(CompanionEventKind.Eliminate, 'C');
        Assert.Equal('D', game.Current);
        game.Do(CompanionEventKind.Eliminate, 'D');
        Assert.Equal("They are the only player left", game.Try(CompanionEventKind.Eliminate, 'E'));
    }

    [Fact]
    public void Eliminating_the_last_player_to_go_ends_the_action_phase()
    {
        var game = new Game("ABCDE").Pick(1, 2, 3, 4, 5);
        while (game.State.Players.Count(x => !x.Passed) > 1)
        {
            var player = game.State.Current!;
            var name = player.Person.Name[0];
            if (game.State.IsChoosingSpeaker) game.ReturnSpeaker();
            else if (game.State.HasActed) game.Do(CompanionEventKind.EndTurn, name);
            else if (player.UsedCards.Count == 0) game.Do(CompanionEventKind.StrategicAction, name, player.Cards.Min);
            else game.Do(CompanionEventKind.Pass, name);
        }

        game.Do(CompanionEventKind.Eliminate, game.Current);

        Assert.Equal(CompanionPhase.Status, game.State.Phase);
    }

    [Fact]
    public void Objectives_are_scored_in_initiative_order_and_then_the_steps_are_done()
    {
        var game = new Game("CAB").Pick(1, 2, 3, 4, 5, 6).FinishActions();
        Assert.Equal((CompanionPhase.Status, 'C'), (game.State.Phase, game.Current!.Value));
        Assert.Equal("It is the turn of C", game.TryScore('A', PointSource.PublicObjective));
        Assert.Equal("Not everybody has scored their objectives", game.Try(CompanionEventKind.CompleteStep, value: 1));

        game.Score('C', PointSource.PublicObjective, 2).Score('C', PointSource.SecretObjective);
        foreach (var source in new[] { PointSource.PublicObjective, PointSource.SecretObjective })
            Assert.Equal("Only one public and one secret objective can be scored in the status phase", game.TryScore('C', source));
        Assert.Equal("It is the turn of C", game.Try(CompanionEventKind.EndScoring, 'A'));
        game.Do(CompanionEventKind.EndScoring, 'C').Do(CompanionEventKind.EndScoring, 'A')
            .Do(CompanionEventKind.EndScoring, 'B');

        Assert.Null(game.Current);
        Assert.Equal("That is not the current step", game.Try(CompanionEventKind.CompleteStep, value: 3));
        game.Do(CompanionEventKind.CompleteStep, value: 2);
        Assert.Equal("That is not the current step", game.Try(CompanionEventKind.CompleteStep, value: 3));
        game.Do(CompanionEventKind.CompleteStep, value: 7);
        Assert.Equal((CompanionPhase.Status, 8), (game.State.Phase, game.State.Step));
        game.Do(CompanionEventKind.CompleteStep, value: 8);
        Assert.Equal((2, CompanionPhase.Strategy, 3), (game.State.Round, game.State.Phase, game.State.Find(Game.Id('C')).Points));

        // They can score again in the next one
        game.Pick(1, 2, 3, 4, 5, 6).FinishActions().Score('C', PointSource.PublicObjective);
    }

    [Fact]
    public void Eliminated_players_do_not_score_objectives()
    {
        var game = new Game("ABC").Pick(1, 2, 3, 4, 5, 6).FinishActions().Do(CompanionEventKind.Eliminate, 'A');
        Assert.Equal('B', game.Current);
        game.Do(CompanionEventKind.EndScoring, 'B').Do(CompanionEventKind.Eliminate, 'C');
        Assert.Equal((2, null), (game.State.Step, game.Current));
    }

    [Fact]
    public void Points_must_be_possible()
    {
        var game = new Game("ABC").Pick(1, 2, 3, 4, 5, 6);
        const string wrong = "That is not worth that many points";
        Assert.Equal(wrong, game.TryScore('A', PointSource.PublicObjective, 3));
        Assert.Equal(wrong, game.TryScore('A', PointSource.SecretObjective, 2));
        Assert.Equal(wrong, game.TryScore('A', PointSource.Other, 0));
        Assert.Equal(wrong, game.Try(CompanionEventKind.Score, 'A', 1));
        Assert.Equal("A does not have that many points to lose", game.TryScore('A', PointSource.Agenda, -1));

        // Anybody can gain these at any time, such as when it is not their turn
        game.Score('B', PointSource.Agenda).Score('B', PointSource.Agenda, -1);
        Assert.Equal(0, game.State.Find(Game.Id('B')).Points);

        game.Score('C', PointSource.Custodians);
        Assert.True(game.State.CustodiansTaken);
        Assert.Equal("The custodians token has already been taken", game.TryScore('A', PointSource.Custodians));
        Assert.Equal("It is not the action phase", new Game("ABC").TryScore('A', PointSource.Custodians));
    }

    [Fact]
    public void Players_support_one_other_player_at_a_time()
    {
        var game = new Game("ABCD");
        Assert.Equal("It must be known whose support it is", game.TryScore('A', PointSource.SupportForTheThrone));
        Assert.Equal("Nobody can support themselves", game.TrySupport('A', 'A'));
        Assert.Equal("They are not in this game", game.TrySupport('Z', 'A'));
        Assert.Equal("That is not worth that many points", game.TrySupport('B', 'A', 2));
        Assert.Equal("That is not for Support for the Throne", game.TrySupport('B', 'A', source: PointSource.Other));

        // One player can have the support of many
        Assert.Null(game.TrySupport('B', 'A'));
        Assert.Null(game.TrySupport('C', 'A'));
        Assert.Equal(2, game.State.Find(Game.Id('A')).Points);
        Assert.Equal("A", game.State.Find(Game.Id('B')).Supports?.Person.Name);
        Assert.Equal("B already supports A", game.TrySupport('B', 'A'));
        Assert.Equal("B already supports A", game.TrySupport('B', 'C'));

        game.Score('C', PointSource.Other);
        Assert.Equal("B does not support C", game.TrySupport('B', 'C', -1));
        Assert.Null(game.TrySupport('B', 'A', -1));
        Assert.Null(game.TrySupport('B', 'C'));
        Assert.Equal((1, 2), (game.State.Find(Game.Id('A')).Points, game.State.Find(Game.Id('C')).Points));
    }

    [Fact]
    public void Support_can_be_given_again_after_somebody_is_eliminated()
    {
        var game = new Game("ABCD");
        Assert.Null(game.TrySupport('B', 'A'));
        Assert.Null(game.TrySupport('A', 'C'));
        game.Do(CompanionEventKind.Eliminate, 'A');
        Assert.Null(game.TrySupport('B', 'D'));
        Assert.Null(game.TrySupport('A', 'C', -1));
        Assert.Equal("A has been eliminated", game.TrySupport('A', 'C'));
    }

    [Fact]
    public void Revealed_objectives_are_scored_once_by_each_player()
    {
        var game = new Game("ABC").Reveal("Expand Borders").Reveal("Hold Vast Reserves", 2);
        Assert.Equal([("Expand Borders", 1), ("Hold Vast Reserves", 2)], game.State.Objectives.Select(x => (x.Name, x.Points)));
        Assert.Equal("That objective has already been revealed", game.TryReveal("Expand Borders"));
        Assert.Equal("There is no such objective", game.Try(CompanionEventKind.RevealObjective, value: 1, text: "Unknown"));
        Assert.Equal("That objective has not been revealed", game.TryObjective('A', "Diversify Research"));
        Assert.Equal("That is not worth that many points", game.TryObjective('A', "Hold Vast Reserves"));
        Assert.Equal("That is not for an objective", game.TryObjective('A', "Expand Borders", source: PointSource.Imperial));

        Assert.Null(game.TryObjective('B', "Hold Vast Reserves", 2));
        Assert.Null(game.TryObjective('A', "Hold Vast Reserves", 2));
        Assert.Equal("B has already scored that objective", game.TryObjective('B', "Hold Vast Reserves", 2));
        Assert.Equal(["", "BA"], game.State.Objectives.Select(x => Names(x.ScoredBy)));
        Assert.Equal(2, game.State.Find(Game.Id('A')).Points);

        game.Undo();
        Assert.Equal((0, "B"), (game.State.Find(Game.Id('A')).Points, Names(game.State.Objectives[1].ScoredBy)));
    }

    [Fact]
    public void Only_one_revealed_objective_is_scored_in_each_status_phase()
    {
        var game = new Game("ABC").Reveal("Expand Borders").Reveal("Diversify Research").Pick(1, 2, 3, 4, 5, 6).FinishActions();
        Assert.Null(game.TryObjective('A', "Expand Borders"));
        Assert.Equal("Only one public and one secret objective can be scored in the status phase",
            game.TryObjective('A', "Diversify Research"));
        Assert.Equal("It is the turn of A", game.TryObjective('B', "Expand Borders"));
    }

    [Fact]
    public void Secret_objectives_are_only_scored_once_by_each_player()
    {
        var game = new Game("ABC");
        Assert.Null(game.TryObjective('A', "Become the Gatekeeper", source: PointSource.SecretObjective));
        Assert.Equal([Game.ObjectiveId("Become the Gatekeeper")], game.State.ScoredSecrets);
        Assert.Equal("A has already scored that objective",
            game.TryObjective('A', "Become the Gatekeeper", source: PointSource.SecretObjective));
        // Rare, but others still can
        Assert.Null(game.TryObjective('B', "Become the Gatekeeper", source: PointSource.SecretObjective));
        Assert.Single(game.State.ScoredSecrets);
        Assert.Equal((1, 1), (game.State.Players[0].SecretsScored, game.State.Players[1].SecretsScored));
        Assert.Null(game.TryObjective('B', "Mine Rare Minerals", source: PointSource.SecretObjective));
    }

    [Fact]
    public void The_secret_objective_of_a_status_phase_is_known_until_the_next_one()
    {
        var game = new Game("ABC").Pick(1, 2, 3, 4, 5, 6).FinishActions();
        Assert.Null(game.TryObjective('A', "Become the Gatekeeper", source: PointSource.SecretObjective));
        Assert.Equal((true, "Become the Gatekeeper"), (game.State.Current!.ScoredSecret, game.State.Current.ScoredSecretName));
        game.Do(CompanionEventKind.EndScoring, 'A').Score('B', PointSource.SecretObjective);
        Assert.Equal((true, null), (game.State.Current!.ScoredSecret, game.State.Current.ScoredSecretName));

        game.FinishStatus().Pick(1, 2, 3, 4, 5, 6).FinishActions();
        Assert.Equal((false, null), (game.State.Current!.ScoredSecret, game.State.Current.ScoredSecretName));
    }

    [Fact]
    public void Revealing_an_objective_completes_its_step()
    {
        var game = new Game("ABC").Pick(1, 2, 3, 4, 5, 6).FinishActions().Reveal("Expand Borders");
        Assert.Equal(StatusStep.ScoreObjectives, game.State.Step);
        while (game.State.IsScoring) game.Do(CompanionEventKind.EndScoring, game.Current);

        game.Reveal("Diversify Research");
        Assert.Equal(StatusStep.RevealObjective + 1, game.State.Step);
        game.Reveal("Corner the Market");
        Assert.Equal(StatusStep.RevealObjective + 1, game.State.Step);
        game.Undo().Undo();
        Assert.Equal(StatusStep.RevealObjective, game.State.Step);

        // Games from before then have an event for the step as well
        game.Reveal("Diversify Research").Force(CompanionEventKind.CompleteStep, StatusStep.RevealObjective);
        Assert.Equal(StatusStep.RevealObjective + 1, game.State.Step);

        // As well as for each of those that are now completed together
        game.Force(CompanionEventKind.CompleteStep, 3).Force(CompanionEventKind.CompleteStep, 4);
        Assert.Equal(5, game.State.Step);
        game.Do(CompanionEventKind.CompleteStep, value: 7);
        Assert.Equal(8, game.State.Step);
    }

    /// <summary>
    /// A game that has got to its first agenda, with C as the speaker
    /// </summary>
    private static Game StartAgenda()
    {
        return new Game("CABD").Pick(1, 2, 3, 4, 5, 6, 7, 8).Score('A', PointSource.Custodians).FinishActions().FinishStatus();
    }

    [Fact]
    public void There_are_two_agendas_in_each_round_once_the_custodians_token_is_taken()
    {
        var game = StartAgenda();
        Assert.Equal((1, CompanionPhase.Agenda, 1), (game.State.Round, game.State.Phase, game.State.AgendaNumber));
        Assert.All(game.State.Players, x => Assert.Empty(x.Cards));
        Assert.Equal("The agenda has not been revealed", game.Try(CompanionEventKind.Vote, 'D'));
        Assert.Equal("There is no such kind of agenda", game.Try(CompanionEventKind.RevealAgenda, value: 99));

        // The first one is replaced
        game.Do(CompanionEventKind.RevealAgenda, text: "Mutiny")
            .Do(CompanionEventKind.RevealAgenda, value: (int)AgendaChoice.Player, text: "Minister of War");
        Assert.Equal(new CompanionAgenda("Minister of War", AgendaChoice.Player), game.State.Agenda);
        Assert.Equal("DABC", Names(game.State.VotingOrder));

        Assert.Equal("Votes must be for something", game.Try(CompanionEventKind.Vote, 'D', 3));
        Assert.Equal("Votes must be for something", game.Try(CompanionEventKind.Vote, 'D', 0, "A"));
        Assert.Equal("That is not a possible number of votes", game.Try(CompanionEventKind.Vote, 'D', -1, "A"));
        game.Do(CompanionEventKind.Vote, 'D', 3, "A");
        Assert.Equal("Votes have already been cast", game.Try(CompanionEventKind.RevealAgenda));
        Assert.Equal("The speaker cannot change now", game.Try(CompanionEventKind.BecomeSpeaker, 'A'));
        Assert.Equal('A', game.Current);

        // Out of turn, as some abilities allow
        game.Do(CompanionEventKind.Vote, 'B', 4, "B");
        Assert.Equal("B has already voted", game.Try(CompanionEventKind.Vote, 'B'));
        Assert.Equal('A', game.Current);
        game.Do(CompanionEventKind.Vote, 'A');
        Assert.Equal("Not everybody has voted", game.Try(CompanionEventKind.ResolveAgenda, text: "A"));
        game.Do(CompanionEventKind.Vote, 'C', 2, "a");
        Assert.Equal([("A", 5), ("B", 4)], game.State.Tally);
        Assert.Equal("There must be an outcome", game.Try(CompanionEventKind.ResolveAgenda));

        game.Do(CompanionEventKind.ResolveAgenda, text: "A");
        Assert.Equal((2, null, 0), (game.State.AgendaNumber, game.State.Agenda, game.State.Votes.Count));
        // Such as from the outcome of the first
        game.Do(CompanionEventKind.BecomeSpeaker, 'A').Do(CompanionEventKind.RevealAgenda);
        Assert.Equal("BCDA", Names(game.State.VotingOrder));
        foreach (var player in "BCDA") game.Do(CompanionEventKind.Vote, player);
        game.Do(CompanionEventKind.ResolveAgenda, text: "Against");

        Assert.Equal((2, CompanionPhase.Strategy, 'A'), (game.State.Round, game.State.Phase, game.Current!.Value));
        Assert.Equal("It is not the agenda phase", game.Try(CompanionEventKind.RevealAgenda));
        game.Pick(1, 2, 3, 4, 5, 6, 7, 8).FinishActions().FinishStatus();
        Assert.Equal(CompanionPhase.Agenda, game.State.Phase);
    }

    [Fact]
    public void Laws_stay_in_play_once_they_have_passed()
    {
        var game = StartAgenda();
        Assert.Equal("A law must have a name", game.TryAgenda(null, AgendaType.Law));
        Assert.Equal("There is no such type of agenda", game.TryAgenda("Mutiny", (AgendaType)2));
        Assert.Equal("That is not for an agenda", game.TryAgenda("Mutiny", AgendaType.Law, kind: CompanionEventKind.ResolveAgenda));

        // The one that it replaces never passes
        Assert.Null(game.TryAgenda("Fleet Regulations", AgendaType.Law));
        Assert.Empty(Pass("Minister of War", AgendaType.Law, AgendaChoice.Player, "b").Where(x => x.Owner == null));
        var war = Assert.Single(game.State.Laws);
        Assert.Equal(("Minister of War", "b", "B"), (war.Name, war.Elected, war.Owner!.Person.Name));

        Pass("Senate Sanctuary", AgendaType.Law, AgendaChoice.CulturalPlanet, "Quann");
        NextAgendaPhase();
        Pass("Shared Research", AgendaType.Law, AgendaChoice.ForOrAgainst, "Against");
        Pass("Mutiny", AgendaType.Directive, AgendaChoice.ForOrAgainst, "For");
        NextAgendaPhase();
        Pass("Conventions of War", AgendaType.Law, AgendaChoice.ForOrAgainst, "For");
        Pass("Not said", null, AgendaChoice.ForOrAgainst, "For");
        Assert.Equal([("Minister of War", "b"), ("Senate Sanctuary", "Quann"), ("Conventions of War", null)],
            game.State.Laws.Select(x => (x.Name, x.Elected)));
        Assert.Null(game.State.Laws[1].Owner);

        // At any time, such as when its owner uses it
        game.Do(CompanionEventKind.DiscardLaw, value: war.Number);
        Assert.Equal(["Senate Sanctuary", "Conventions of War"], game.State.Laws.Select(x => x.Name));
        Assert.Equal("That law is not in play", game.Try(CompanionEventKind.DiscardLaw, value: war.Number));

        IReadOnlyList<CompanionLaw> Pass(string name, AgendaType? type, AgendaChoice choice, string outcome)
        {
            Assert.Null(game.TryAgenda(name, type, choice));
            while (game.Current is { } player) game.Do(CompanionEventKind.Vote, player);
            return game.Do(CompanionEventKind.ResolveAgenda, text: outcome).State.Laws;
        }

        void NextAgendaPhase() => game.Pick(1, 2, 3, 4, 5, 6, 7, 8).FinishActions().FinishStatus();
    }

    [Fact]
    public void Laws_can_be_put_into_play_and_changed_without_a_vote()
    {
        // Not only in the agenda phase
        var game = new Game("ABC");
        Assert.Equal("A law must have a name", game.TryLaw(null));
        Assert.Equal("That is not a law", game.TryLaw("Mutiny", type: AgendaType.Directive));
        Assert.Equal("There is no such kind of agenda", game.TryLaw("Law", (AgendaChoice)99));
        Assert.Equal("That law does not elect anything", game.TryLaw("Law", elected: "A"));
        Assert.Equal("Somebody or something must be elected", game.TryLaw("Law", AgendaChoice.Planet));
        Assert.Equal("They are not in this game", game.TryLaw("Law", AgendaChoice.Player, "Z"));
        Assert.Equal("That is too long", game.TryLaw("Law", AgendaChoice.Planet, new string('a', 101)));
        Assert.Equal("That does not elect anything", game.TryChange(CompanionEventKind.EndTurn, 0, "A"));

        Assert.Null(game.TryLaw("Shard of the Throne", AgendaChoice.Player, "A"));
        Assert.Null(game.TryLaw("Core Mining", AgendaChoice.HazardousPlanet, "Vefut II"));
        Assert.Null(game.TryLaw("Fleet Regulations"));
        var (shard, mining, fleet) = (game.State.Laws[0], game.State.Laws[1], game.State.Laws[2]);
        Assert.Equal(("A", "Vefut II", null), (shard.Owner!.Person.Name, mining.Elected, fleet.Elected));

        Assert.Equal("That law does not elect anything", game.TryChange(CompanionEventKind.ChangeLaw, fleet.Number, "B"));
        Assert.Equal("They are not in this game", game.TryChange(CompanionEventKind.ChangeLaw, shard.Number, "Z"));
        Assert.Equal("Somebody or something must be elected", game.TryChange(CompanionEventKind.ChangeLaw, shard.Number, null));
        Assert.Equal("That law is not in play", game.TryChange(CompanionEventKind.ChangeLaw, 1, "B"));
        Assert.Null(game.TryChange(CompanionEventKind.ChangeLaw, shard.Number, "B"));
        Assert.Null(game.TryChange(CompanionEventKind.ChangeLaw, mining.Number, "Quann"));
        // They stay in the same order
        Assert.Equal([("Shard of the Throne", "B"), ("Core Mining", null), ("Fleet Regulations", null)],
            game.State.Laws.Select(x => (x.Name, x.Owner?.Person.Name)));
        Assert.Equal("Quann", game.State.Laws[1].Elected);

        game.Do(CompanionEventKind.DiscardLaw, value: fleet.Number);
        Assert.Equal(2, game.State.Laws.Count);
    }

    [Fact]
    public void Eliminated_players_do_not_vote()
    {
        var game = StartAgenda().Do(CompanionEventKind.RevealAgenda).Do(CompanionEventKind.Eliminate, 'D');
        Assert.Equal('A', game.Current);
        game.Do(CompanionEventKind.Vote, 'A').Do(CompanionEventKind.Vote, 'B').Do(CompanionEventKind.Eliminate, 'C');
        Assert.Null(game.Current);
        game.Do(CompanionEventKind.ResolveAgenda, text: "For");
    }

    [Fact]
    public void Points_are_counted_by_what_they_were_for()
    {
        var game = new Game("ABC").Reveal("Monument").Reveal("Wealth", 2);
        Assert.Null(game.TryObjective('A', "Monument"));
        Assert.Null(game.TryObjective('A', "Wealth", 2));
        Assert.Null(game.TryObjective('A', "Spark", source: PointSource.SecretObjective));
        // Neither of these is in a list
        game.Score('A', PointSource.SecretObjective).Score('A', PointSource.PublicObjective);
        Assert.Null(game.TrySupport('B', 'A'));
        game.Score('A', PointSource.Agenda, 2);
        Assert.Null(game.TrySupport('B', 'A', -1));
        game.Score('B', PointSource.SecretObjective).Score('B', PointSource.Agenda, -1);

        var players = game.State.Players;
        Assert.Equal((8, 2, 3), (players[0].Points, players[0].SecretsScored, players[0].OtherPoints));
        Assert.Equal([new CompanionSecret(Game.ObjectiveId("Spark"), "Spark"), new CompanionSecret(null, null)], players[0].Secrets);
        Assert.Equal((0, 1, -1), (players[1].Points, players[1].SecretsScored, players[1].OtherPoints));
        Assert.Equal((0, 0, 0), (players[2].Points, players[2].SecretsScored, players[2].OtherPoints));

        // Without the support that was taken back
        Assert.Equal([(PointSource.PublicObjective, 1, "Monument"), (PointSource.PublicObjective, 2, "Wealth"),
                (PointSource.SecretObjective, 1, "Spark"), (PointSource.SecretObjective, 1, null),
                (PointSource.PublicObjective, 1, null), (PointSource.Agenda, 2, null)],
            players[0].Scores.Select(x => (x.Source, x.Points, x.Text)));
        Assert.Equal([1, -1], players[1].Scores.Select(x => x.Points));
        Assert.Empty(players[2].Scores);

        Assert.Null(game.TrySupport('B', 'A'));
        players = game.State.Players;
        Assert.Equal(players[1], players[0].Scores[^1].Supporter);
        Assert.All(players, x => Assert.Equal(x.Points, x.Scores.Sum(y => y.Points)));
    }

    [Fact]
    public void Whoever_reaches_the_point_goal_first_wins()
    {
        var game = new Game("ABC");
        for (var i = 0; i < 3; i++) game.Score('A', PointSource.Other, 3).Score('B', PointSource.Other, 3);
        Assert.Null(game.State.ReachedGoal);

        game.Score('B', PointSource.Imperial).Score('A', PointSource.Other, 3);
        Assert.Equal("B", game.State.ReachedGoal!.Person.Name);
        game.Score('B', PointSource.Agenda, -1);
        Assert.Equal("A", game.State.ReachedGoal!.Person.Name);
        game.Do(CompanionEventKind.Eliminate, 'A');
        Assert.Null(game.State.ReachedGoal);
    }

    private static AgendaPoints Change(AgendaMoment when, AgendaTarget target, int points)
    {
        return new AgendaPoints { When = when, Target = target, Points = points };
    }

    private static readonly AgendaPoints Gained = Change(AgendaMoment.Gained, AgendaTarget.Owner, 1);
    private static readonly AgendaPoints Lost = Change(AgendaMoment.Lost, AgendaTarget.Owner, -1);
    private static readonly AgendaPoints Repealed = Change(AgendaMoment.Repealed, AgendaTarget.Owner, -1);

    private static readonly Agenda Mutiny = new()
    {
        Name = "Mutiny", Type = AgendaType.Directive, Choice = AgendaChoice.ForOrAgainst,
        Points = [Change(AgendaMoment.For, AgendaTarget.VotedFor, 1), Change(AgendaMoment.Against, AgendaTarget.VotedFor, -1)]
    };

    private static readonly Agenda Seed = new()
    {
        Name = "Seed of an Empire", Type = AgendaType.Directive, Choice = AgendaChoice.ForOrAgainst,
        Points = [Change(AgendaMoment.For, AgendaTarget.MostPoints, 1), Change(AgendaMoment.Against, AgendaTarget.FewestPoints, 1)]
    };

    private static readonly Agenda Censure = new()
        { Name = "Political Censure", Type = AgendaType.Law, Choice = AgendaChoice.Player, Points = [Gained, Lost, Repealed] };

    private static readonly Agenda Shard = new()
        { Name = "Shard of the Throne", Type = AgendaType.Law, Choice = AgendaChoice.Player, Points = [Gained, Lost] };

    private static readonly Agenda Ixth = new()
        { Name = "Holy Planet of Ixth", Type = AgendaType.Law, Choice = AgendaChoice.CulturalPlanet, Points = [Gained, Lost] };

    /// <summary>Votes on an agenda, and changes the points of whoever it says</summary>
    private static List<PointAwardGroup> Vote(Game game, Agenda agenda, string outcome, string votedFor = "")
    {
        Assert.Null(game.TryAgenda(agenda.Name, agenda.Type, agenda.Choice));
        while (game.Current is { } player)
        {
            if (votedFor.Contains(player)) game.Do(CompanionEventKind.Vote, player, 1, "For");
            else game.Do(CompanionEventKind.Vote, player);
        }

        return PointAwards.ForOutcome(agenda, game.State, outcome);
    }

    private static void Resolve(Game game, string outcome, List<PointAwardGroup> groups)
    {
        Assert.Null(game.TryEvent(new CompanionEvent(0, CompanionEventKind.ResolveAgenda, Text: outcome, Awards: PointAwards.Combine(groups))));
    }

    private static string PointsOf(Game game) => string.Join(",", game.State.Players.Select(x => x.Points));

    [Fact]
    public void Mutiny_changes_the_points_of_those_who_voted_for()
    {
        // The custodians token was taken by one of them
        var game = StartAgenda();
        var taker = game.State.Players.Single(x => x.Points == 1).Person.Name[0];
        var before = game.State.Players.Select(x => x.Points).ToArray();

        Resolve(game, "For", Vote(game, Mutiny, "For", "AB"));
        Assert.Equal([before[0] + 1, before[1] + 1, before[2], before[3]], game.State.Players.Select(x => x.Points));
        Assert.Equal((PointSource.Agenda, 1, "Mutiny"),
            game.State.Players[0].Scores.Select(x => (x.Source, x.Points, x.Text)).Last());
        Assert.All(game.State.Players, x => Assert.Equal(x.Points, x.Scores.Sum(y => y.Points)));

        // All of it is taken back at once
        game.Undo();
        Assert.Equal(before, game.State.Players.Select(x => x.Points));
        Assert.Equal(1, game.State.AgendaNumber);

        // Nobody can have fewer than no points
        var lost = Assert.Single(PointAwards.ForOutcome(Mutiny, game.State, "against"));
        Assert.Equal(-1, lost.Points);
        Assert.Equal("AB".Contains(taker) ? [Game.Id(taker)] : [], lost.Chosen);
    }

    [Fact]
    public void Seed_of_an_empire_is_for_everybody_who_is_tied()
    {
        var game = StartAgenda();
        foreach (var player in game.State.Players.Where(x => x.Points == 1).Select(x => x.Person.Name[0]).ToList())
            game.Score(player, PointSource.Agenda, -1);
        game.Score('A', PointSource.Other, 3).Score('B', PointSource.Other, 3).Score('C', PointSource.Other);

        Assert.Equal([Game.Id('D')], Assert.Single(PointAwards.ForOutcome(Seed, game.State, "Against")).Chosen);
        var groups = Vote(game, Seed, "For");
        Assert.Equal([Game.Id('A'), Game.Id('B')], Assert.Single(groups).Chosen.Order());

        // It can be corrected
        groups[0].Toggle(Game.Id('B'));
        groups[0].Toggle(Game.Id('C'));
        Resolve(game, "For", groups);
        Assert.Equal("4,3,2,0", PointsOf(game));
    }

    [Fact]
    public void A_point_moves_along_with_the_law_that_it_is_for()
    {
        var game = StartAgenda();
        var before = game.State.Players.Select(x => x.Points).ToArray();
        Resolve(game, "A", Vote(game, Shard, "A"));
        var law = Assert.Single(game.State.Laws);
        Assert.Equal((law.Owner, before[0] + 1), (law.Holder, law.Holder!.Points));

        Assert.Empty(PointAwards.ForTransfer(Shard, game.State, law, game.State.Players[0]));
        var awards = PointAwards.Combine(PointAwards.ForTransfer(Shard, game.State, game.State.Laws[0], game.State.Players[1]));
        Assert.Equal([new PointAward(Game.Id('B'), 1), new PointAward(Game.Id('A'), -1)], awards);
        Assert.Null(game.TryEvent(new CompanionEvent(0, CompanionEventKind.ChangeLaw, Value: law.Number, Elected: "B", Awards: awards)));
        Assert.Equal([before[0], before[1] + 1, before[2], before[3]], game.State.Players.Select(x => x.Points));
        Assert.Equal("B", game.State.Laws[0].Holder!.Person.Name);

        // Only some are lost when they are repealed
        Assert.Empty(PointAwards.ForRepeal(Shard, game.State, game.State.Laws[0]));
        var repealed = PointAwards.Combine(PointAwards.ForRepeal(Censure, game.State, game.State.Laws[0]));
        Assert.Equal([new PointAward(Game.Id('B'), -1)], repealed);
        Assert.Null(game.TryEvent(new CompanionEvent(0, CompanionEventKind.DiscardLaw, Value: law.Number, Awards: repealed)));
        Assert.Equal(before, game.State.Players.Select(x => x.Points));
    }

    [Fact]
    public void Whoever_controls_an_elected_planet_is_known_from_the_points()
    {
        var game = StartAgenda();
        var groups = Vote(game, Ixth, "Quann");
        Assert.Empty(Assert.Single(groups).Chosen);
        // There can only be one, so another one replaces them
        groups[0].Toggle(Game.Id('A'));
        groups[0].Toggle(Game.Id('C'));
        Resolve(game, "Quann", groups);
        var law = game.State.Laws[0];
        Assert.Equal((null, "C"), (law.Owner, law.Holder!.Person.Name));

        // Correcting the planet does not change who has it
        Assert.Null(game.TryChange(CompanionEventKind.ChangeLaw, law.Number, "Lodor"));
        Assert.Equal(("Lodor", "C"), (game.State.Laws[0].Elected, game.State.Laws[0].Holder!.Person.Name));

        // Nobody has to gain it
        var awards = PointAwards.Combine(PointAwards.ForTransfer(Ixth, game.State, game.State.Laws[0], null));
        Assert.Equal([new PointAward(Game.Id('C'), -1)], awards);
        Assert.Null(game.TryEvent(new CompanionEvent(0, CompanionEventKind.ChangeLaw, Value: law.Number, Elected: "Lodor", Awards: awards)));
        Assert.Null(game.State.Laws[0].Holder);
    }

    [Fact]
    public void The_first_in_speaker_order_wins_when_an_agenda_takes_several_there()
    {
        var game = StartAgenda();
        foreach (var player in game.State.Players.Select(x => (Name: x.Person.Name[0], x.Points)).ToList())
            for (var points = player.Points; points < 9; points += Math.Min(3, 9 - points))
                game.Score(player.Name, PointSource.Other, Math.Min(3, 9 - points));

        var groups = Vote(game, Mutiny, "For", "ABD");
        Resolve(game, "For", groups);
        Assert.Equal("10,10,9,10", PointsOf(game));
        Assert.Equal("D", game.State.ReachedGoal!.Person.Name);
    }

    [Fact]
    public void Points_from_an_agenda_must_be_possible()
    {
        var game = new Game("ABC").Do(CompanionEventKind.Eliminate, 'C');
        Assert.Null(game.TryLaw("Shard of the Throne", AgendaChoice.Player, "A"));
        var law = game.State.Laws[0].Number;

        Assert.Equal("That does not change the points of others", Try(CompanionEventKind.Score, new PointAward(Game.Id('A'), 1)));
        Assert.Equal("They are not in this game", Try(CompanionEventKind.DiscardLaw, new PointAward(Guid.NewGuid(), 1)));
        Assert.Equal("C has been eliminated", Try(CompanionEventKind.DiscardLaw, new PointAward(Game.Id('C'), 1)));
        Assert.Equal("That is not worth that many points", Try(CompanionEventKind.DiscardLaw, new PointAward(Game.Id('A'), 4)));
        Assert.Equal("That is not worth that many points", Try(CompanionEventKind.DiscardLaw, new PointAward(Game.Id('A'), 0)));
        Assert.Equal("A does not have that many points to lose", Try(CompanionEventKind.DiscardLaw, new PointAward(Game.Id('A'), -1)));
        Assert.Equal("Nobody can be given points twice at once",
            Try(CompanionEventKind.DiscardLaw, new PointAward(Game.Id('A'), 1), new PointAward(Game.Id('A'), 1)));

        string? Try(CompanionEventKind kind, params PointAward[] awards) =>
            game.TryEvent(new CompanionEvent(0, kind, Game.Id('A'), law, Awards: awards));
    }
}
