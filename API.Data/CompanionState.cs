namespace Hesketh.MecatolArchives.API.Data;

public enum CompanionPhase
{
    Strategy,
    Action
}

/// <summary>
/// Where one player is in the current round
/// </summary>
public sealed class CompanionPlayerState(CompanionPlayer player)
{
    public CompanionPlayer Player { get; } = player;
    public Person Person => Player.Person;
    public Guid Identifier => Player.Person.Identifier;

    /// <summary>The strategy cards that they have this round, lowest first</summary>
    public SortedSet<int> Cards { get; } = [];

    /// <summary>Those of their strategy cards that they have used</summary>
    public HashSet<int> UsedCards { get; } = [];

    public bool Passed { get; internal set; }
    public bool Eliminated { get; internal set; }
}

/// <summary>
/// Follows a game by the rules, from what has happened in it
/// </summary>
public sealed class CompanionState
{
    // Goes first in the initiative order, unless they give that away
    private static readonly Guid Naalu = Guid.Parse("2002e0b3-603f-4b66-8268-2ca8ab2bfce4");

    private readonly int[] _tradeGoods = new int[StrategyCard.All.Count() + 1];

    public CompanionState(IReadOnlyList<CompanionPlayer> players)
    {
        Players = players.Select(x => new CompanionPlayerState(x)).ToList();
        Speaker = Players.MinBy(x => x.Player.SpeakerOrder)!;
        First = DefaultFirst;
        UpdatePicking();
    }

    /// <summary>
    /// Clockwise, in the order that they sit
    /// </summary>
    public IReadOnlyList<CompanionPlayerState> Players { get; }

    public int Round { get; private set; } = 1;
    public CompanionPhase Phase { get; private set; } = CompanionPhase.Strategy;
    public CompanionPlayerState Speaker { get; private set; }

    /// <summary>
    /// Who is before everybody else in the initiative order, whatever their strategy cards are
    /// </summary>
    public CompanionPlayerState? First { get; private set; }

    /// <summary>
    /// Whose turn it is in the strategy and action phases
    /// </summary>
    public CompanionPlayerState? Current { get; private set; }

    /// <summary>
    /// Whether an action has been taken in the current turn
    /// </summary>
    public bool HasActed { get; private set; }

    /// <summary>
    /// Whether anything has been done since the strategy cards were picked
    /// </summary>
    private bool ActionsStarted { get; set; }

    /// <summary>
    /// Still counts those that have been eliminated, as the rules do
    /// </summary>
    public int CardsPerPlayer => Players.Count <= 4 ? 2 : 1;

    private CompanionPlayerState? DefaultFirst => Players.FirstOrDefault(x => x.Player.Faction?.Identifier == Naalu);

    /// <summary>
    /// The order of the action phase, and for scoring objectives
    /// </summary>
    public IReadOnlyList<CompanionPlayerState> InitiativeOrder => Players.Where(x => !x.Eliminated)
        .OrderBy(x => x == First ? 0 : x.Cards.Count == 0 ? int.MaxValue : x.Cards.Min).ToList();

    /// <summary>
    /// As drafted in the first round, and otherwise clockwise from the speaker
    /// </summary>
    public IReadOnlyList<CompanionPlayerState> PickOrder => Round == 1
        ? Players.Where(x => !x.Eliminated).OrderBy(x => x.Player.SpeakerOrder).ToList()
        : ClockwiseFrom(Speaker).Where(x => !x.Eliminated).ToList();

    public CompanionPlayerState Find(Guid person)
    {
        return Players.First(x => x.Identifier == person);
    }

    /// <returns>Who has a strategy card, or null if nobody does</returns>
    public CompanionPlayerState? HolderOf(int card)
    {
        return Players.FirstOrDefault(x => x.Cards.Contains(card));
    }

    /// <returns>How many trade goods come with a strategy card that nobody has</returns>
    public int TradeGoodsOn(int card)
    {
        return _tradeGoods[card];
    }

    /// <summary>
    /// Whether somebody can still be put first in the initiative order
    /// </summary>
    public bool CanChangeFirst => DefaultFirst is { Eliminated: false } && Phase == CompanionPhase.Action && !ActionsStarted;

    /// <summary>
    /// Changing it part way through picking or voting would change whose turn it was
    /// </summary>
    public bool CanChangeSpeaker => Phase switch
    {
        CompanionPhase.Strategy => Round > 1 && Players.All(x => x.Cards.Count == 0),
        _ => true
    };

    /// <returns>Why something cannot happen now, or null if it can</returns>
    public string? FindProblem(CompanionEvent next)
    {
        if (!Enum.IsDefined(next.Kind)) return "There is no such event";
        if (next.Text?.Length > CompanionEvent.MaxTextLength) return "That is too long";

        var player = Players.FirstOrDefault(x => x.Identifier == next.PersonIdentifier);
        if (player == null) return "They are not in this game";
        if (player.Eliminated) return $"{player.Person.Name} has been eliminated";

        switch (next.Kind)
        {
            case CompanionEventKind.PickCard:
                if (Phase != CompanionPhase.Strategy) return "It is not the strategy phase";
                if (player != Current) return NotTheirTurn();
                if (!StrategyCard.All.Contains(next.Value)) return "There is no such strategy card";
                return HolderOf(next.Value) == null ? null : "That strategy card has already been picked";

            case CompanionEventKind.GoFirst:
                if (!CanChangeFirst) return "That can only be done before anybody takes an action";
                return player == First ? $"{player.Person.Name} is already first" : null;

            case CompanionEventKind.TacticalAction:
            case CompanionEventKind.ComponentAction:
                return FindTurnProblem(player);

            case CompanionEventKind.StrategicAction:
                if (FindTurnProblem(player) is { } problem) return problem;
                if (!player.Cards.Contains(next.Value)) return $"{player.Person.Name} does not have that strategy card";
                return player.UsedCards.Contains(next.Value) ? "That strategy card has already been used" : null;

            case CompanionEventKind.EndTurn:
                return FindTurnProblem(player) ?? (HasActed ? null : "They must take an action or pass");

            case CompanionEventKind.Pass:
                if (FindTurnProblem(player) is { } passProblem) return passProblem;
                if (HasActed) return "They have already taken an action this turn";
                return player.UsedCards.Count < player.Cards.Count ? "They must use their strategy cards before passing" : null;

            case CompanionEventKind.BecomeSpeaker:
                if (!CanChangeSpeaker) return "The speaker cannot change now";
                return player == Speaker ? $"{player.Person.Name} is already the speaker" : null;

            case CompanionEventKind.Eliminate:
                return Players.Count(x => !x.Eliminated) == 1 ? "They are the only player left" : null;

            default:
                return "There is no such event";
        }
    }

    private string? FindTurnProblem(CompanionPlayerState player)
    {
        if (Phase != CompanionPhase.Action) return "It is not the action phase";
        return player == Current ? null : NotTheirTurn();
    }

    private string NotTheirTurn()
    {
        return Current == null ? "It is nobody's turn" : $"It is the turn of {Current.Person.Name}";
    }

    /// <summary>
    /// Moves the game on, which must first have been checked with <see cref="FindProblem"/>
    /// </summary>
    internal void Apply(CompanionEvent happened)
    {
        var player = Players.FirstOrDefault(x => x.Identifier == happened.PersonIdentifier);
        switch (happened.Kind)
        {
            case CompanionEventKind.PickCard:
                player!.Cards.Add(happened.Value);
                _tradeGoods[happened.Value] = 0;
                UpdatePicking();
                break;

            case CompanionEventKind.GoFirst:
                First = player;
                Current = InitiativeOrder[0];
                break;

            case CompanionEventKind.StrategicAction:
                player!.UsedCards.Add(happened.Value);
                goto case CompanionEventKind.TacticalAction;
            case CompanionEventKind.TacticalAction:
            case CompanionEventKind.ComponentAction:
                HasActed = ActionsStarted = true;
                break;

            case CompanionEventKind.Pass:
                player!.Passed = ActionsStarted = true;
                goto case CompanionEventKind.EndTurn;
            case CompanionEventKind.EndTurn:
                NextTurn();
                break;

            case CompanionEventKind.BecomeSpeaker:
                Speaker = player!;
                if (Phase == CompanionPhase.Strategy) UpdatePicking();
                break;

            case CompanionEventKind.Eliminate:
                Eliminate(player!);
                break;
        }
    }

    private void Eliminate(CompanionPlayerState player)
    {
        // Found first, as the order that it is worked out from is about to change
        var next = Phase == CompanionPhase.Action && player == Current ? FindNextTurn() : null;

        player.Eliminated = true;
        player.Cards.Clear();
        player.UsedCards.Clear();
        if (player == Speaker) Speaker = ClockwiseFrom(player).First(x => !x.Eliminated);
        if (player == First) First = null;

        if (Phase == CompanionPhase.Strategy)
            UpdatePicking();
        else if (Phase == CompanionPhase.Action && player == Current)
            StartTurn(next);
    }

    private void UpdatePicking()
    {
        Current = Enumerable.Range(1, CardsPerPlayer)
            .Select(count => PickOrder.FirstOrDefault(x => x.Cards.Count < count))
            .FirstOrDefault(x => x != null);
        if (Current != null) return;

        foreach (var card in StrategyCard.All.Where(x => HolderOf(x) == null))
            _tradeGoods[card]++;

        Phase = CompanionPhase.Action;
        ActionsStarted = false;
        StartTurn(InitiativeOrder[0]);
    }

    private void NextTurn()
    {
        StartTurn(FindNextTurn());
    }

    /// <returns>Who is after the current player, which is themselves if everybody else has passed</returns>
    private CompanionPlayerState? FindNextTurn()
    {
        var order = InitiativeOrder.ToList();
        var place = order.IndexOf(Current!);
        return order.Skip(place + 1).Concat(order.Take(place + 1)).FirstOrDefault(x => !x.Passed);
    }

    private void StartTurn(CompanionPlayerState? player)
    {
        HasActed = false;
        Current = player;
        if (player == null || player.Eliminated) StartRound();
    }

    private void StartRound()
    {
        Round++;
        foreach (var player in Players)
        {
            player.Cards.Clear();
            player.UsedCards.Clear();
            player.Passed = false;
        }

        First = DefaultFirst is { Eliminated: false } first ? first : null;
        Phase = CompanionPhase.Strategy;
        UpdatePicking();
    }

    private IEnumerable<CompanionPlayerState> ClockwiseFrom(CompanionPlayerState player)
    {
        var seat = Players.ToList().IndexOf(player);
        return Players.Skip(seat).Concat(Players.Take(seat));
    }
}
