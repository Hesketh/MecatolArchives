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
        public Game(string order, char? naalu = null)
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
        }

        public CompanionState State => _companion.Replay();
        public char? Current => State.Current?.Person.Name[0];

        public static Guid Id(char player) => new(player, 0, 0, new byte[8]);

        public string? Try(CompanionEventKind kind, char? player = null, int value = 0, string? text = null)
        {
            var next = new CompanionEvent(_events.Count + 1, kind, player is { } x ? Id(x) : null, value, text);
            var problem = _companion.FindProblem(next);
            if (problem == null) _events.Add(next);
            return problem;
        }

        public Game Do(CompanionEventKind kind, char? player = null, int value = 0, string? text = null)
        {
            Assert.Null(Try(kind, player, value, text));
            return this;
        }

        public Game Undo()
        {
            _events.RemoveAt(_events.Count - 1);
            return this;
        }

        /// <summary>Picks cards for whoever's turn it is, one after the other</summary>
        public Game Pick(params int[] cards)
        {
            foreach (var card in cards)
                Do(CompanionEventKind.PickCard, Current, card);
            return this;
        }

        /// <summary>Everybody uses their cards and passes</summary>
        public Game FinishActions()
        {
            while (State is { Phase: CompanionPhase.Action, Current: { } current } state)
            {
                var player = current.Person.Name[0];
                var card = current.Cards.Except(current.UsedCards).FirstOrDefault();
                if (state.HasActed) Do(CompanionEventKind.EndTurn, player);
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

        game.FinishActions();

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

        game.FinishActions().Pick(7, 1, 2, 3, 4, 5);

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
        game.Do(CompanionEventKind.EndTurn, 'C').Do(CompanionEventKind.StrategicAction, 'A', 3).Do(CompanionEventKind.EndTurn, 'A')
            .Do(CompanionEventKind.StrategicAction, 'B', 5).Do(CompanionEventKind.EndTurn, 'B')
            .Do(CompanionEventKind.Pass, 'C')
            .Do(CompanionEventKind.StrategicAction, 'A', 8).Do(CompanionEventKind.EndTurn, 'A')
            .Do(CompanionEventKind.StrategicAction, 'B', 6).Do(CompanionEventKind.EndTurn, 'B')
            .Do(CompanionEventKind.Pass, 'A');

        // The last player can go on for as long as they like
        game.Do(CompanionEventKind.TacticalAction, 'B').Do(CompanionEventKind.EndTurn, 'B');
        Assert.Equal((1, 'B'), (game.State.Round, game.Current!.Value));
        game.Do(CompanionEventKind.Pass, 'B');
        Assert.NotEqual(CompanionPhase.Action, game.State.Phase);
        game.Undo();
        Assert.Equal((CompanionPhase.Action, 'B'), (game.State.Phase, game.Current!.Value));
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
        game.FinishActions().Pick(1, 2, 3, 4, 5);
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
        game.FinishActions();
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
            if (game.State.HasActed) game.Do(CompanionEventKind.EndTurn, name);
            else if (player.UsedCards.Count == 0) game.Do(CompanionEventKind.StrategicAction, name, player.Cards.Min);
            else game.Do(CompanionEventKind.Pass, name);
        }

        game.Do(CompanionEventKind.Eliminate, game.Current);

        Assert.NotEqual(CompanionPhase.Action, game.State.Phase);
    }
}
