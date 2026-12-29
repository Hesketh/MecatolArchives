namespace Hesketh.MecatolArchives.API.Data;

public enum CompanionPhase
{
    Strategy,
    Action,
    Status,
    Agenda
}

/// <param name="Name">Null if nobody typed it in</param>
/// <param name="Type">Null if nobody said</param>
/// <param name="Identifier">Null if it is not a known one</param>
public sealed record CompanionAgenda(string? Name, AgendaChoice Choice, AgendaType? Type = null, Guid? Identifier = null);

/// <summary>
/// A law that is in play
/// </summary>
/// <param name="Number">That of the event that revealed or enacted it</param>
/// <param name="Name">As it was called when it was revealed</param>
/// <param name="AgendaIdentifier">Null if it is not a known one</param>
/// <param name="Choice">What was voted for</param>
/// <param name="Elected">Who or what was elected, or null if it was voted for</param>
/// <param name="Owner">Null unless a player was elected</param>
/// <param name="Holder">
/// Whose points it counts towards: its owner, or whoever last gained points for the planet that was elected. Null if
/// that is nobody, or is not known.
/// </param>
public sealed record CompanionLaw(int Number, string Name, Guid? AgendaIdentifier, AgendaChoice Choice, string? Elected,
    CompanionPlayerState? Owner, CompanionPlayerState? Holder);

/// <param name="Outcome">Null if they abstained</param>
public sealed record CompanionVote(CompanionPlayerState Player, int Votes, string? Outcome);

/// <summary>
/// A secret objective that somebody has scored
/// </summary>
/// <param name="Identifier">Null if it is not a known one</param>
/// <param name="Name">As it was called when it was scored, or null if it is not known and there was no note about it</param>
public sealed record CompanionSecret(Guid? Identifier, string? Name);

/// <summary>
/// Points that a player has gained, or lost if they are negative
/// </summary>
/// <param name="Text">The name of the objective, or the note about it. Null if there was neither.</param>
/// <param name="ObjectiveIdentifier">Null if it was not for a known objective</param>
/// <param name="Supporter">Whose Support for the Throne it was for, or null if it was for something else or is not known</param>
public sealed record CompanionScore(PointSource Source, int Points, string? Text, Guid? ObjectiveIdentifier,
    CompanionPlayerState? Supporter);

/// <summary>
/// A public objective that has been revealed
/// </summary>
public sealed class CompanionObjective(Guid identifier, string name, int points)
{
    private readonly List<CompanionPlayerState> _scoredBy = [];

    public Guid Identifier { get; } = identifier;

    /// <summary>As it was called when it was revealed</summary>
    public string Name { get; } = name;

    public int Points { get; } = points;

    /// <summary>In the order that they scored it</summary>
    public IReadOnlyList<CompanionPlayerState> ScoredBy => _scoredBy;

    internal void Score(CompanionPlayerState player)
    {
        _scoredBy.Add(player);
    }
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
    public int Points { get; internal set; }

    private readonly List<CompanionScore> _scores = [];

    /// <summary>
    /// What all of their points are for, in the order that they got them. Support for the Throne that was taken back is
    /// left out.
    /// </summary>
    public IReadOnlyList<CompanionScore> Scores => _scores;

    internal void AddScore(CompanionScore score)
    {
        var returned = score is { Supporter: not null, Points: < 0 }
            ? _scores.FindLastIndex(x => x.Supporter == score.Supporter && x.Points == -score.Points)
            : -1;
        if (returned >= 0) _scores.RemoveAt(returned);
        else _scores.Add(score);
    }

    private readonly List<CompanionSecret> _secrets = [];

    /// <summary>The secret objectives that they have scored in the whole game, in that order</summary>
    public IReadOnlyList<CompanionSecret> Secrets => _secrets;

    /// <summary>How many secret objectives they have scored in the whole game</summary>
    public int SecretsScored => _secrets.Count;

    public bool HasScoredSecret(Guid identifier)
    {
        return _secrets.Any(x => x.Identifier == identifier);
    }

    internal void ScoreSecret(CompanionSecret secret)
    {
        _secrets.Add(secret);
    }

    /// <summary>
    /// Those of their points that are for neither a secret objective nor a public one that was revealed, such as for the
    /// custodians token. Negative if they have lost more than they gained.
    /// </summary>
    public int OtherPoints { get; internal set; }

    /// <summary>
    /// Who has their Support for the Throne, or null if they still have it themselves. Also null if it was given before
    /// that was recorded.
    /// </summary>
    public CompanionPlayerState? Supports { get; internal set; }

    // What they have done in the current status phase
    public bool ScoredPublic { get; internal set; }
    public bool ScoredSecret { get; internal set; }

    /// <summary>
    /// The name of the secret objective, or the note of one that was not listed. Null if there was neither.
    /// </summary>
    public string? ScoredSecretName { get; internal set; }

    /// <summary>Whether they are done with the strategy card that is being resolved</summary>
    public bool FinishedFollowing { get; internal set; }

    internal bool FinishedScoring { get; set; }

    /// <summary>How many strategy cards they have picked this round, for themselves or for others</summary>
    internal int Picks { get; set; }
}

/// <summary>
/// Follows a game by the rules, from what has happened in it
/// </summary>
public sealed class CompanionState
{
    public const int MaxVotes = 999;

    // Goes first in the initiative order, unless they give that away
    private static readonly Guid Naalu = Guid.Parse("2002e0b3-603f-4b66-8268-2ca8ab2bfce4");

    // Known by its name, as each site has its own agendas
    private const string ChecksAndBalances = "Checks and Balances";

    private readonly int[] _tradeGoods = new int[StrategyCard.All.Count() + 1];

    private readonly List<CompanionVote> _votes = [];
    private readonly List<CompanionObjective> _objectives = [];
    private readonly HashSet<Guid> _scoredSecrets = [];
    private readonly List<CompanionLaw> _laws = [];

    // The number of the event that revealed the agenda
    private int _agendaRevealed;

    public CompanionState(IReadOnlyList<CompanionPlayer> players, uint pointGoal)
    {
        PointGoal = pointGoal;
        Players = players.Select(x => new CompanionPlayerState(x)).ToList();
        Speaker = Players.MinBy(x => x.Player.SpeakerOrder)!;
        First = DefaultFirst;
        UpdatePicking();
    }

    /// <summary>
    /// Clockwise, in the order that they sit
    /// </summary>
    public IReadOnlyList<CompanionPlayerState> Players { get; }

    /// <summary>
    /// How many points win the game
    /// </summary>
    public uint PointGoal { get; }

    /// <summary>
    /// The public objectives that can be scored, in the order that they were revealed
    /// </summary>
    public IReadOnlyList<CompanionObjective> Objectives => _objectives;

    /// <summary>
    /// The secret objectives that somebody has scored. There is only one of each, so it is rare for others to score them.
    /// </summary>
    public IReadOnlySet<Guid> ScoredSecrets => _scoredSecrets;

    /// <summary>
    /// The laws in play, in the order that they passed
    /// </summary>
    public IReadOnlyList<CompanionLaw> Laws => _laws;

    public int Round { get; private set; } = 1;
    public CompanionPhase Phase { get; private set; } = CompanionPhase.Strategy;
    public CompanionPlayerState Speaker { get; private set; }

    /// <summary>
    /// Who is before everybody else in the initiative order, whatever their strategy cards are
    /// </summary>
    public CompanionPlayerState? First { get; private set; }

    /// <summary>
    /// Whose turn it is, or null when there is something for everybody to do
    /// </summary>
    public CompanionPlayerState? Current { get; private set; }

    /// <summary>
    /// Whether players pick strategy cards for each other instead of for themselves
    /// </summary>
    public bool GivesCards => _laws.Any(x => x.Name.Trim().Equals(ChecksAndBalances, StringComparison.OrdinalIgnoreCase));

    /// <summary>
    /// The strategy card that was just picked and must be given to another player, or null if there is none
    /// </summary>
    public int? CardToGive { get; private set; }

    /// <summary>
    /// Who the current player can give a strategy card to. If there is nobody, they keep it.
    /// </summary>
    public IEnumerable<CompanionPlayerState> CardRecipients =>
        Players.Where(x => x != Current && !x.Eliminated && x.Cards.Count < CardsPerPlayer);

    /// <summary>
    /// Whether all of the strategy cards have been picked, so that they can be changed before the action phase starts,
    /// such as by Imperial Arbiter
    /// </summary>
    public bool IsCheckingCards { get; private set; }

    /// <summary>
    /// Whether an action has been taken in the current turn
    /// </summary>
    public bool HasActed => Action != null;

    /// <summary>
    /// The latest action of the current turn, or null if none has been taken yet
    /// </summary>
    public CompanionEventKind? Action { get; private set; }

    /// <summary>
    /// The strategy card that is being resolved, or null if none is
    /// </summary>
    public int? ResolvingCard { get; private set; }

    /// <summary>
    /// Who is not done with the strategy card that is being resolved, including whoever popped it
    /// </summary>
    public IEnumerable<CompanionPlayerState> Following =>
        ResolvingCard == null ? [] : Players.Where(x => x is { Eliminated: false, FinishedFollowing: false });

    /// <summary>
    /// Whether the game has started, before which objectives can only be revealed
    /// </summary>
    public bool Started { get; private set; }

    public bool Paused { get; private set; }

    /// <summary>
    /// Whether time is counting
    /// </summary>
    public bool IsRunning => Started && !Paused;

    /// <summary>
    /// Whether the speaker is still to be chosen by whoever just used Politics, which they must do before anything else
    /// in their turn
    /// </summary>
    public bool IsChoosingSpeaker => PoliticsUsed && Players.Any(x => !x.Eliminated && x != Speaker);

    private bool PoliticsUsed { get; set; }

    /// <summary>
    /// Whether whoever just used Imperial is still scoring points with it, which they must finish before anything else
    /// in their turn
    /// </summary>
    public bool IsDoingPrimary { get; private set; }

    /// <summary>
    /// Whether an objective has been scored with the Imperial that is being used
    /// </summary>
    public bool ImperialObjectiveScored { get; private set; }

    /// <summary>
    /// Whether the point for controlling Mecatol Rex has been gained with the Imperial that is being used
    /// </summary>
    public bool ImperialPointScored { get; private set; }

    /// <summary>
    /// Whether anything has been done since the strategy cards were picked
    /// </summary>
    private bool ActionsStarted { get; set; }

    /// <summary>
    /// Whether the custodians token has been taken from Mecatol Rex, after which every round has an agenda phase
    /// </summary>
    public bool CustodiansTaken { get; private set; }

    /// <summary>
    /// The step of the status phase that is being done
    /// </summary>
    public int Step { get; private set; }

    /// <summary>
    /// Whether the first or second agenda of the agenda phase is being done
    /// </summary>
    public int AgendaNumber { get; private set; }

    /// <summary>
    /// The agenda that is being voted on, or null if it has not been revealed yet
    /// </summary>
    public CompanionAgenda? Agenda { get; private set; }

    public IReadOnlyList<CompanionVote> Votes => _votes;

    /// <summary>
    /// Clockwise from the left of the speaker, who is last
    /// </summary>
    public IReadOnlyList<CompanionPlayerState> VotingOrder =>
        ClockwiseFrom(Speaker).Skip(1).Append(Speaker).Where(x => !x.Eliminated).ToList();

    /// <summary>
    /// How many votes each outcome has, with the most first
    /// </summary>
    public IReadOnlyList<(string Outcome, int Votes)> Tally => _votes.Where(x => x.Outcome != null)
        .GroupBy(x => x.Outcome!, StringComparer.OrdinalIgnoreCase)
        .Select(x => (x.Key, x.Sum(y => y.Votes)))
        .OrderByDescending(x => x.Item2).ToList();

    /// <summary>
    /// Who got to the point goal before anybody else, which wins them the game
    /// </summary>
    public CompanionPlayerState? ReachedGoal { get; private set; }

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
        CompanionPhase.Strategy => IsCheckingCards || Round > 1 && Players.All(x => x.Cards.Count == 0),
        CompanionPhase.Agenda => _votes.Count == 0,
        _ => true
    };

    /// <returns>Why something cannot happen now, or null if it can</returns>
    public string? FindProblem(CompanionEvent next)
    {
        if (!Enum.IsDefined(next.Kind)) return "There is no such event";
        if (next.Text?.Length > CompanionEvent.MaxTextLength) return "That is too long";

        switch (next.Kind)
        {
            case CompanionEventKind.StartGame:
                return Started ? "The game has already started" : null;
            case CompanionEventKind.PauseGame when Started:
                return Paused ? "The game is already paused" : null;
            case CompanionEventKind.ResumeGame:
                return Paused ? null : "The game is not paused";
        }

        if (Paused) return "The game is paused";
        if (!Started && next.Kind != CompanionEventKind.RevealObjective) return "The game has not started";

        if (next.ObjectiveIdentifier != null && next is not ({ Kind: CompanionEventKind.RevealObjective } or
                { Kind: CompanionEventKind.Score, Source: PointSource.PublicObjective or PointSource.SecretObjective }))
            return "That is not for an objective";

        if (next.SupporterIdentifier != null && next is not { Kind: CompanionEventKind.Score, Source: PointSource.SupportForTheThrone })
            return "That is not for Support for the Throne";

        var isForAgenda = next.Kind is CompanionEventKind.RevealAgenda or CompanionEventKind.EnactLaw;
        var isAgendaScore = next is { Kind: CompanionEventKind.Score, Source: PointSource.Agenda };
        if (next.AgendaIdentifier != null && !isForAgenda && !isAgendaScore || next.AgendaType != null && !isForAgenda)
            return "That is not for an agenda";

        if (next.Awards is { Count: > 0 } awards)
        {
            if (next.Kind is not (CompanionEventKind.ResolveAgenda or CompanionEventKind.EnactLaw or CompanionEventKind.ChangeLaw
                or CompanionEventKind.DiscardLaw)) return "That does not change the points of others";
            if (FindAwardsProblem(awards) is { } awardsProblem) return awardsProblem;
        }

        if (next.Elected != null && next.Kind is not (CompanionEventKind.EnactLaw or CompanionEventKind.ChangeLaw))
            return "That does not elect anything";
        if (next.Kind is CompanionEventKind.DiscardLaw or CompanionEventKind.EnactLaw or CompanionEventKind.ChangeLaw)
            return FindLawProblem(next);

        if (next.Kind == CompanionEventKind.RevealObjective)
        {
            if (next.ObjectiveIdentifier == null || next.Text == null || next.Value < 1) return "There is no such objective";
            return FindObjective(next.ObjectiveIdentifier) == null ? null : "That objective has already been revealed";
        }

        if (next.Kind == CompanionEventKind.CompleteStep)
        {
            if (Phase != CompanionPhase.Status) return "It is not the status phase";
            if (Step == StatusStep.ScoreObjectives) return "Not everybody has scored their objectives";
            return next.Value == StatusStep.EndOf(Step) ? null : "That is not the current step";
        }

        if (next.Kind is CompanionEventKind.RevealAgenda or CompanionEventKind.ResolveAgenda)
            return FindAgendaProblem(next);

        if (next.Kind is CompanionEventKind.SwapCards or CompanionEventKind.ConfirmCards)
        {
            if (!IsCheckingCards) return NotCheckingCards;
            return next.Kind == CompanionEventKind.SwapCards ? FindSwapProblem(next.Value) : null;
        }

        var player = Players.FirstOrDefault(x => x.Identifier == next.PersonIdentifier);
        if (player == null) return "They are not in this game";
        if (player.Eliminated) return $"{player.Person.Name} has been eliminated";

        switch (next.Kind)
        {
            case CompanionEventKind.PickCard:
                if (Phase != CompanionPhase.Strategy) return "It is not the strategy phase";
                if (player != Current) return NotTheirTurn();
                if (CardToGive is { } picked) return $"{StrategyCard.Name(picked)} must be given to another player first";
                if (!StrategyCard.All.Contains(next.Value)) return "There is no such strategy card";
                return HolderOf(next.Value) == null ? null : "That strategy card has already been picked";

            case CompanionEventKind.GiveCard when CardToGive != null:
                if (next.Value != CardToGive) return "That is not the strategy card that was picked";
                return CardRecipients.Contains(player) ? null : $"{player.Person.Name} cannot be given a strategy card";

            case CompanionEventKind.GiveCard:
                if (!IsCheckingCards) return NotCheckingCards;
                if (!StrategyCard.All.Contains(next.Value)) return "There is no such strategy card";
                return player.Cards.Contains(next.Value) ? $"{player.Person.Name} already has that strategy card" : null;

            case CompanionEventKind.GoFirst:
                if (!CanChangeFirst) return "That can only be done before anybody takes an action";
                return player == First ? $"{player.Person.Name} is already first" : null;

            case CompanionEventKind.TacticalAction:
            case CompanionEventKind.ComponentAction:
                return FindTurnProblem(player) ?? FindChoiceProblem();

            case CompanionEventKind.StrategicAction:
                if ((FindTurnProblem(player) ?? FindChoiceProblem()) is { } problem) return problem;
                if (!player.Cards.Contains(next.Value)) return $"{player.Person.Name} does not have that strategy card";
                return player.UsedCards.Contains(next.Value) ? "That strategy card has already been used" : null;

            case CompanionEventKind.EndTurn:
                return FindTurnProblem(player) ?? (HasActed ? FindChoiceProblem() : "They must take an action or pass");

            case CompanionEventKind.FinishFollowing:
                if (ResolvingCard == null || next.Value != ResolvingCard) return "That strategy card is not being resolved";
                if (player.FinishedFollowing) return $"{player.Person.Name} is already done";
                // The others can know straight away that they will not follow
                return player == Current ? FindChoiceProblem() : null;

            case CompanionEventKind.CompletePrimary:
                return FindTurnProblem(player) ?? (IsDoingPrimary ? null : "There is no primary ability to finish");

            case CompanionEventKind.Pass:
                if (FindTurnProblem(player) is { } passProblem) return passProblem;
                if (HasActed) return "They have already taken an action this turn";
                return player.UsedCards.Count < player.Cards.Count ? "They must use their strategy cards before passing" : null;

            case CompanionEventKind.BecomeSpeaker:
                if (!CanChangeSpeaker) return "The speaker cannot change now";
                return player == Speaker ? $"{player.Person.Name} is already the speaker" : null;

            case CompanionEventKind.Eliminate:
                return Players.Count(x => !x.Eliminated) == 1 ? "They are the only player left" : null;

            case CompanionEventKind.Score:
                return FindScoreProblem(player, next);

            case CompanionEventKind.EndScoring:
                if (!IsScoring) return "Objectives are not being scored";
                return player == Current ? null : NotTheirTurn();

            case CompanionEventKind.Vote:
                if (Phase != CompanionPhase.Agenda) return "It is not the agenda phase";
                if (Agenda == null) return "The agenda has not been revealed";
                // Some have abilities that let them vote before others
                if (_votes.Any(x => x.Player == player)) return $"{player.Person.Name} has already voted";
                if (next.Value is < 0 or > MaxVotes) return "That is not a possible number of votes";
                return next.Value > 0 == (next.Text != null) ? null : "Votes must be for something";

            default:
                return "There is no such event";
        }
    }

    /// <summary>
    /// Whether players are taking turns to score objectives
    /// </summary>
    public bool IsScoring => Phase == CompanionPhase.Status && Step == StatusStep.ScoreObjectives;

    private const string NotCheckingCards = "The strategy cards can only be changed once they have all been picked";

    private string? FindSwapProblem(int pair)
    {
        var (first, second) = StrategyCard.FromPair(pair);
        if (!StrategyCard.All.Contains(first) || !StrategyCard.All.Contains(second)) return "There is no such strategy card";
        return HolderOf(first) == HolderOf(second) ? "Those strategy cards are already in the same place" : null;
    }

    private string? FindAgendaProblem(CompanionEvent next)
    {
        if (Phase != CompanionPhase.Agenda) return "It is not the agenda phase";
        if (next.Kind == CompanionEventKind.RevealAgenda)
        {
            if (_votes.Count > 0) return "Votes have already been cast";
            if (next.AgendaIdentifier != null && next.Text == null) return "There is no such agenda";
            if (next.AgendaType is { } type && !Enum.IsDefined(type)) return "There is no such type of agenda";
            // It could not be told apart from the others in play
            if (next is { AgendaType: AgendaType.Law, Text: null }) return "A law must have a name";
            return Enum.IsDefined((AgendaChoice)next.Value) ? null : "There is no such kind of agenda";
        }

        if (Agenda == null) return "The agenda has not been revealed";
        if (Current != null) return "Not everybody has voted";
        return next.Text == null ? "There must be an outcome" : null;
    }

    private string? FindAwardsProblem(IReadOnlyList<PointAward> awards)
    {
        if (awards.DistinctBy(x => x.PersonIdentifier).Count() != awards.Count) return "Nobody can be given points twice at once";

        foreach (var award in awards)
        {
            var player = Players.FirstOrDefault(x => x.Identifier == award.PersonIdentifier);
            if (player == null) return "They are not in this game";
            if (player.Eliminated) return $"{player.Person.Name} has been eliminated";
            if (!IsAgendaWorth(award.Points)) return "That is not worth that many points";
            if (player.Points + award.Points < 0) return $"{player.Person.Name} does not have that many points to lose";
        }

        return null;
    }

    private static bool IsAgendaWorth(int points)
    {
        return points is >= -CompanionEvent.MaxAgendaPoints and <= CompanionEvent.MaxAgendaPoints and not 0;
    }

    private string? FindScoreProblem(CompanionPlayerState player, CompanionEvent next)
    {
        var objective = next.Source == PointSource.PublicObjective ? FindObjective(next.ObjectiveIdentifier) : null;
        if (next is { Source: PointSource.PublicObjective, ObjectiveIdentifier: not null } && objective == null)
            return "That objective has not been revealed";

        var allowed = next.Source switch
        {
            PointSource.PublicObjective when objective != null => next.Value == objective.Points,
            PointSource.PublicObjective => next.Value is 1 or 2,
            PointSource.SecretObjective or PointSource.Custodians or PointSource.Imperial => next.Value == 1,
            PointSource.SupportForTheThrone => next.Value is 1 or -1,
            PointSource.Agenda or PointSource.Other => IsAgendaWorth(next.Value),
            _ => false
        };
        if (!allowed) return "That is not worth that many points";
        if (player.Points + next.Value < 0) return $"{player.Person.Name} does not have that many points to lose";

        if (next.ObjectiveIdentifier != null && next.Text == null) return "There is no such objective";
        if (next.AgendaIdentifier != null && next.Text == null) return "There is no such agenda";
        if (objective?.ScoredBy.Contains(player) == true) return $"{player.Person.Name} has already scored that objective";
        if (next is { Source: PointSource.SecretObjective, ObjectiveIdentifier: { } secret } && player.HasScoredSecret(secret))
            return $"{player.Person.Name} has already scored that objective";

        if (next.Source == PointSource.SupportForTheThrone) return FindSupportProblem(player, next);

        if (next.Source == PointSource.Custodians)
        {
            if (CustodiansTaken) return "The custodians token has already been taken";
            return Phase == CompanionPhase.Action ? null : "It is not the action phase";
        }

        if (!IsScoring || next.Source is not (PointSource.PublicObjective or PointSource.SecretObjective)) return null;
        if (player != Current) return NotTheirTurn();
        return (next.Source == PointSource.PublicObjective ? player.ScoredPublic : player.ScoredSecret)
            ? "Only one public and one secret objective can be scored in the status phase"
            : null;
    }

    private string? FindSupportProblem(CompanionPlayerState player, CompanionEvent next)
    {
        if (next.SupporterIdentifier == null) return "It must be known whose support it is";

        var supporter = Players.FirstOrDefault(x => x.Identifier == next.SupporterIdentifier);
        if (supporter == null) return "They are not in this game";
        // The support of somebody who has been eliminated can still be lost
        if (next.Value < 0) return supporter.Supports == player ? null : $"{supporter.Person.Name} does not support {player.Person.Name}";

        if (supporter == player) return "Nobody can support themselves";
        if (supporter.Eliminated) return $"{supporter.Person.Name} has been eliminated";
        return supporter.Supports is { } other ? $"{supporter.Person.Name} already supports {other.Person.Name}" : null;
    }

    /// <returns>A public objective that has been revealed, or null if it has not been</returns>
    public CompanionObjective? FindObjective(Guid? identifier)
    {
        return _objectives.FirstOrDefault(x => x.Identifier == identifier);
    }

    private string? FindLawProblem(CompanionEvent next)
    {
        if (next.Elected?.Length > CompanionEvent.MaxTextLength) return "That is too long";

        if (next.Kind != CompanionEventKind.EnactLaw)
        {
            if (FindLaw(next.Value) is not { } law) return "That law is not in play";
            return next.Kind == CompanionEventKind.DiscardLaw ? null : FindElectionProblem(law.Choice, next.Elected);
        }

        if (next.AgendaIdentifier != null && next.Text == null) return "There is no such agenda";
        if (next.AgendaType != AgendaType.Law) return "That is not a law";
        if (next.Text == null) return "A law must have a name";
        if (!Enum.IsDefined((AgendaChoice)next.Value)) return "There is no such kind of agenda";
        if (next.AgendaIdentifier is { } agenda && _laws.Any(x => x.AgendaIdentifier == agenda)) return "That law is already in play";
        return FindElectionProblem((AgendaChoice)next.Value, next.Elected);
    }

    private string? FindElectionProblem(AgendaChoice choice, string? elected)
    {
        if (choice == AgendaChoice.ForOrAgainst) return elected == null ? null : "That law does not elect anything";
        if (elected == null) return "Somebody or something must be elected";
        return choice == AgendaChoice.Player && FindOwner(choice, elected) == null ? "They are not in this game" : null;
    }

    /// <param name="number">That of the event that revealed or enacted it</param>
    /// <returns>A law, or null if it is not in play</returns>
    public CompanionLaw? FindLaw(int number)
    {
        return _laws.FirstOrDefault(x => x.Number == number);
    }

    private string? FindTurnProblem(CompanionPlayerState player)
    {
        if (Phase != CompanionPhase.Action) return "It is not the action phase";
        return player == Current ? null : NotTheirTurn();
    }

    /// <returns>What must be chosen before the turn can go on, or null if there is nothing</returns>
    private string? FindChoiceProblem()
    {
        if (IsChoosingSpeaker) return "The new speaker must be chosen first";
        return IsDoingPrimary ? "The primary ability of Imperial must be finished first" : null;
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
        // Games from before there was an event for it started with whatever was done first
        if (happened.Kind != CompanionEventKind.RevealObjective) Started = true;

        // Games from before the strategy cards were confirmed went straight on to the first turn
        if (Phase == CompanionPhase.Strategy && happened.IsInActionPhase) StartActions();

        var player = Players.FirstOrDefault(x => x.Identifier == happened.PersonIdentifier);
        switch (happened.Kind)
        {
            case CompanionEventKind.PickCard:
                player!.Cards.Add(happened.Value);
                player.Picks++;
                _tradeGoods[happened.Value] = 0;
                // Games from before cards could be given just went on, with whoever picked them keeping them
                CardToGive = GivesCards ? happened.Value : null;
                UpdatePicking();
                break;

            case CompanionEventKind.GiveCard:
                GiveCard(happened.Value, player);
                CardToGive = null;
                UpdatePicking();
                break;

            case CompanionEventKind.SwapCards:
                var (one, other) = StrategyCard.FromPair(happened.Value);
                var (holder, otherHolder) = (HolderOf(one), HolderOf(other));
                GiveCard(one, otherHolder);
                GiveCard(other, holder);
                break;

            case CompanionEventKind.ConfirmCards:
                StartActions();
                break;

            case CompanionEventKind.GoFirst:
                First = player;
                Current = InitiativeOrder[0];
                break;

            case CompanionEventKind.StrategicAction:
                player!.UsedCards.Add(happened.Value);
                PoliticsUsed = happened.Value == StrategyCard.Politics;
                IsDoingPrimary = happened.Value == StrategyCard.Imperial;
                ImperialObjectiveScored = ImperialPointScored = false;
                ResolvingCard = happened.Value;
                foreach (var follower in Players) follower.FinishedFollowing = false;
                Action = happened.Kind;
                ActionsStarted = true;
                break;
            case CompanionEventKind.CompletePrimary:
                IsDoingPrimary = false;
                break;
            case CompanionEventKind.FinishFollowing:
                player!.FinishedFollowing = true;
                if (!Following.Any()) NextTurn();
                break;
            case CompanionEventKind.TacticalAction:
            case CompanionEventKind.ComponentAction:
                // Games from before the primary was finished on its own went straight on to this
                IsDoingPrimary = false;
                ResolvingCard = null;
                Action = happened.Kind;
                ActionsStarted = true;
                break;

            case CompanionEventKind.Pass:
                player!.Passed = ActionsStarted = true;
                goto case CompanionEventKind.EndTurn;
            case CompanionEventKind.EndTurn:
                NextTurn();
                break;

            case CompanionEventKind.BecomeSpeaker:
                Speaker = player!;
                PoliticsUsed = false;
                if (Phase == CompanionPhase.Strategy) UpdatePicking();
                else if (Phase == CompanionPhase.Agenda) NextToVote();
                break;

            case CompanionEventKind.Eliminate:
                Eliminate(player!);
                break;

            case CompanionEventKind.Score:
                Score(player!, happened);
                break;

            case CompanionEventKind.EndScoring:
                player!.FinishedScoring = true;
                NextToScore();
                break;

            case CompanionEventKind.CompleteStep:
                // Games from before revealing an objective moved on by itself have both, which must only count once
                Step = happened.Value + 1;
                if (Step <= StatusStep.Last) break;
                ReturnCards();
                if (CustodiansTaken) StartAgenda(1);
                else StartRound();
                break;

            case CompanionEventKind.RevealAgenda:
                Agenda = new CompanionAgenda(happened.Text, (AgendaChoice)happened.Value, happened.AgendaType,
                    happened.AgendaIdentifier);
                _agendaRevealed = happened.Number;
                NextToVote();
                break;

            case CompanionEventKind.Vote:
                _votes.Add(new CompanionVote(player!, happened.Value, happened.Text));
                NextToVote();
                break;

            case CompanionEventKind.ResolveAgenda:
                // Before the phase changes, as that decides who is first when several get to the point goal
                Award(happened.Awards, Agenda?.Name);
                Enact(happened.Text!, happened.Awards);
                if (AgendaNumber == 1) StartAgenda(2);
                else StartRound();
                break;

            case CompanionEventKind.RevealObjective:
                _objectives.Add(new CompanionObjective(happened.ObjectiveIdentifier!.Value, happened.Text!, happened.Value));
                if (Phase == CompanionPhase.Status && Step == StatusStep.RevealObjective) Step++;
                break;

            case CompanionEventKind.DiscardLaw:
                Award(happened.Awards, happened.Text);
                _laws.RemoveAll(x => x.Number == happened.Value);
                if (Phase == CompanionPhase.Strategy) UpdatePicking();
                break;

            case CompanionEventKind.EnactLaw:
                Award(happened.Awards, happened.Text);
                Enact(happened.Number, happened.Text!, happened.AgendaIdentifier, (AgendaChoice)happened.Value, happened.Elected,
                    happened.Awards);
                if (Phase == CompanionPhase.Strategy) UpdatePicking();
                break;

            case CompanionEventKind.ChangeLaw:
                Award(happened.Awards, happened.Text);
                var place = _laws.FindIndex(x => x.Number == happened.Value);
                var owner = FindOwner(_laws[place].Choice, happened.Elected);
                _laws[place] = _laws[place] with
                {
                    Elected = happened.Elected, Owner = owner,
                    // Without any points, only which planet it is was corrected
                    Holder = owner ?? (happened.Awards is { Count: > 0 } ? FindGainer(happened.Awards) : _laws[place].Holder)
                };
                break;

            case CompanionEventKind.PauseGame:
                Paused = true;
                break;

            case CompanionEventKind.ResumeGame:
                Paused = false;
                break;
        }
    }

    /// <summary>
    /// Puts the agenda into play if it is a law, unless it was voted against
    /// </summary>
    private void Enact(string outcome, IReadOnlyList<PointAward>? awards)
    {
        if (Agenda is not { Type: AgendaType.Law, Name: { } name } agenda) return;

        var isElection = agenda.Choice != AgendaChoice.ForOrAgainst;
        if (!isElection && !outcome.Equals("For", StringComparison.OrdinalIgnoreCase)) return;

        Enact(_agendaRevealed, name, agenda.Identifier, agenda.Choice, isElection ? outcome : null, awards);
    }

    private void Enact(int number, string name, Guid? agenda, AgendaChoice choice, string? elected, IReadOnlyList<PointAward>? awards)
    {
        var owner = FindOwner(choice, elected);
        var holder = owner ?? (choice == AgendaChoice.ForOrAgainst ? null : FindGainer(awards));
        _laws.Add(new CompanionLaw(number, name, agenda, choice, elected, owner, holder));
    }

    private CompanionPlayerState? FindGainer(IReadOnlyList<PointAward>? awards)
    {
        return awards?.FirstOrDefault(x => x.Points > 0) is { } award ? Find(award.PersonIdentifier) : null;
    }

    /// <summary>
    /// Changes the points of everybody at the same time, because of an agenda
    /// </summary>
    private void Award(IReadOnlyList<PointAward>? awards, string? name)
    {
        if (awards is not { Count: > 0 }) return;

        // Those that were already there got there first, if whoever was before them loses points now
        var alreadyThere = Players.Where(x => x.Points >= PointGoal).ToHashSet();
        foreach (var award in awards)
        {
            var player = Find(award.PersonIdentifier);
            player.Points += award.Points;
            player.OtherPoints += award.Points;
            player.AddScore(new CompanionScore(PointSource.Agenda, award.Points, name, null, null));
        }

        if (ReachedGoal?.Points < PointGoal) ReachedGoal = null;
        ReachedGoal ??= FindAtGoal(alreadyThere.Contains) ?? FindAtGoal(_ => true);
    }

    /// <summary>
    /// The first of those that have enough points to win: in speaker order in the agenda phase, as nobody has strategy
    /// cards by then, and otherwise in initiative order
    /// </summary>
    private CompanionPlayerState? FindAtGoal(Func<CompanionPlayerState, bool> predicate)
    {
        var order = Phase == CompanionPhase.Agenda ? ClockwiseFrom(Speaker).Where(x => !x.Eliminated) : InitiativeOrder;
        return order.FirstOrDefault(x => x.Points >= PointGoal && predicate(x));
    }

    /// <returns>The player that was elected, or null if none was</returns>
    public CompanionPlayerState? FindOwner(AgendaChoice choice, string? elected)
    {
        return choice == AgendaChoice.Player
            ? Players.FirstOrDefault(x => x.Person.Name.Equals(elected, StringComparison.OrdinalIgnoreCase))
            : null;
    }

    private void Score(CompanionPlayerState player, CompanionEvent happened)
    {
        player.Points += happened.Value;
        player.AddScore(new CompanionScore(happened.Source!.Value, happened.Value, happened.Text, happened.ObjectiveIdentifier,
            happened.SupporterIdentifier is { } from ? Find(from) : null));
        if (happened.Source == PointSource.Custodians) CustodiansTaken = true;
        if (happened is { Source: PointSource.SupportForTheThrone, SupporterIdentifier: { } supporter })
            Find(supporter).Supports = happened.Value > 0 ? player : null;
        if (happened is { Source: PointSource.SecretObjective, ObjectiveIdentifier: { } secret }) _scoredSecrets.Add(secret);
        var objective = happened.Source == PointSource.PublicObjective ? FindObjective(happened.ObjectiveIdentifier) : null;
        objective?.Score(player);
        if (happened.Source == PointSource.SecretObjective) player.ScoreSecret(new CompanionSecret(happened.ObjectiveIdentifier, happened.Text));
        else if (objective == null) player.OtherPoints += happened.Value;
        if (IsDoingPrimary && player == Current)
        {
            if (happened.Source == PointSource.PublicObjective) ImperialObjectiveScored = true;
            if (happened.Source == PointSource.Imperial) ImperialPointScored = true;
        }

        if (IsScoring && happened.Source == PointSource.PublicObjective) player.ScoredPublic = true;
        if (IsScoring && happened.Source == PointSource.SecretObjective)
        {
            player.ScoredSecret = true;
            player.ScoredSecretName = happened.Text;
        }

        // Somebody else may still be there when whoever was first loses points
        if (ReachedGoal?.Points < PointGoal) ReachedGoal = null;
        ReachedGoal ??= player.Points >= PointGoal ? player : FindAtGoal(_ => true);
    }

    private void Eliminate(CompanionPlayerState player)
    {
        // Found first, as the order that it is worked out from is about to change
        var next = Phase == CompanionPhase.Action && player == Current ? FindNextTurn() : null;

        player.Eliminated = true;
        player.Cards.Clear();
        player.UsedCards.Clear();
        // They give back what they had from others, who can then support somebody else
        foreach (var supporter in Players.Where(x => x.Supports == player)) supporter.Supports = null;
        if (player == Speaker) Speaker = ClockwiseFrom(player).First(x => !x.Eliminated);
        if (player == First) First = null;
        if (player == ReachedGoal) ReachedGoal = FindAtGoal(_ => true);

        if (Phase == CompanionPhase.Strategy)
            UpdatePicking();
        else if (Phase == CompanionPhase.Action && player == Current)
            StartTurn(next);
        else if (ResolvingCard != null && !Following.Any())
            NextTurn();
        else if (IsScoring)
            NextToScore();
        else if (Phase == CompanionPhase.Agenda)
            NextToVote();
    }

    /// <param name="player">Null to put it back with those that nobody has</param>
    private void GiveCard(int card, CompanionPlayerState? player)
    {
        HolderOf(card)?.Cards.Remove(card);
        player?.Cards.Add(card);
    }

    private void UpdatePicking()
    {
        // Nobody has to pick again, whoever has the cards now
        if (IsCheckingCards) return;

        if (CardToGive != null && GivesCards && !Current!.Eliminated && CardRecipients.Any()) return;

        CardToGive = null;
        var withoutCards = FindPicker(x => x.Cards.Count);
        IsCheckingCards = withoutCards == null;
        // Somebody who has been given a card still picks one, unless everybody has theirs after an elimination
        Current = IsCheckingCards || !GivesCards ? withoutCards : FindPicker(x => x.Picks) ?? withoutCards;
    }

    /// <returns>The first with the fewest, or null if everybody has enough</returns>
    private CompanionPlayerState? FindPicker(Func<CompanionPlayerState, int> count)
    {
        return Enumerable.Range(1, CardsPerPlayer)
            .Select(enough => PickOrder.FirstOrDefault(x => count(x) < enough))
            .FirstOrDefault(x => x != null);
    }

    private void StartActions()
    {
        IsCheckingCards = false;
        CardToGive = null;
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
        PoliticsUsed = IsDoingPrimary = false;
        Action = null;
        ResolvingCard = null;
        Current = player;
        if (player == null || player.Eliminated) StartStatus();
    }

    private void StartStatus()
    {
        Phase = CompanionPhase.Status;
        Step = StatusStep.ScoreObjectives;
        foreach (var player in Players)
        {
            player.ScoredPublic = player.ScoredSecret = player.FinishedScoring = false;
            player.ScoredSecretName = null;
        }

        NextToScore();
    }

    private void NextToScore()
    {
        Current = InitiativeOrder.FirstOrDefault(x => !x.FinishedScoring);
        if (Current == null) Step++;
    }

    private void StartAgenda(int number)
    {
        Phase = CompanionPhase.Agenda;
        AgendaNumber = number;
        Agenda = null;
        _votes.Clear();
        NextToVote();
    }

    private void NextToVote()
    {
        Current = Agenda == null ? null : VotingOrder.FirstOrDefault(x => _votes.All(y => y.Player != x));
    }

    private void ReturnCards()
    {
        foreach (var player in Players)
        {
            player.Cards.Clear();
            player.UsedCards.Clear();
            player.Picks = 0;
            player.Passed = false;
        }
    }

    private void StartRound()
    {
        Round++;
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
