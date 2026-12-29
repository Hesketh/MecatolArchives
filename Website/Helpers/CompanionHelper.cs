using Hesketh.MecatolArchives.API.Data;

namespace Hesketh.MecatolArchives.Website.Helpers;

public static class CompanionHelper
{
    public static string Describe(CompanionPhase phase)
    {
        return $"{phase} phase";
    }

    /// <param name="me">Who is asking, if they are a player</param>
    /// <returns>What everybody is waiting for</returns>
    public static string DescribeNext(CompanionState state, Guid? me = null)
    {
        if (!state.Started) return "Start the game once everything has been set up";
        if (state.Paused) return "The game is paused";

        var name = state.Current?.Person.Name;
        var turn = me != null && state.Current?.Identifier == me ? $"{name}, it is your turn" : $"It is {name}'s turn";
        return state.Phase switch
        {
            CompanionPhase.Strategy when state.IsCheckingCards => "Do any strategy cards change hands?",
            CompanionPhase.Strategy when state.CardToGive is { } card => $"{turn} to give {StrategyCard.Name(card)} to another player",
            CompanionPhase.Strategy when state.GivesCards && state.CardRecipients.Any() => $"{turn} to pick a strategy card for another player",
            CompanionPhase.Strategy => $"{turn} to pick a strategy card",
            CompanionPhase.Status when state.IsScoring => $"{turn} to score objectives",
            CompanionPhase.Status => StatusStep.Describe(state.Step),
            CompanionPhase.Agenda when state.Agenda == null => $"Reveal agenda {state.AgendaNumber} of 2",
            CompanionPhase.Agenda when state.Current == null => "Everybody has voted",
            CompanionPhase.Agenda => $"{turn} to vote",
            CompanionPhase.Action when state.ResolvingCard is { } card && me != null && state.Current?.Identifier != me =>
                state.Following.Any(x => x.Identifier == me)
                    ? $"{name} popped {StrategyCard.Name(card)}. Are you done following?"
                    : DescribeFollowing(state),
            _ => turn
        };
    }

    /// <returns>Who is not done with the strategy card that is being resolved</returns>
    public static string DescribeFollowing(CompanionState state)
    {
        return $"Waiting for {string.Join(", ", state.Following.Select(x => x.Person.Name))}";
    }

    /// <returns>A line of the history of a game</returns>
    public static string Describe(CompanionEvent happened, Companion companion)
    {
        var name = companion.Players.FirstOrDefault(x => x.Person.Identifier == happened.PersonIdentifier)?.Person.Name;
        return happened.Kind switch
        {
            CompanionEventKind.PickCard => $"{name} picked {StrategyCard.Name(happened.Value)}",
            CompanionEventKind.GiveCard => $"{name} was given {StrategyCard.Name(happened.Value)}",
            CompanionEventKind.SwapCards => DescribeSwap(StrategyCard.FromPair(happened.Value)),
            CompanionEventKind.ConfirmCards => "The strategy cards were confirmed",
            CompanionEventKind.GoFirst => $"{name} goes first this round",
            CompanionEventKind.TacticalAction => $"{name} took a tactical action",
            CompanionEventKind.StrategicAction => $"{name} used {StrategyCard.Name(happened.Value)}",
            CompanionEventKind.ComponentAction => $"{name} took a component action",
            CompanionEventKind.CompletePrimary => $"{name} finished the primary of {StrategyCard.Name(StrategyCard.Imperial)}",
            CompanionEventKind.FinishFollowing => $"{name} is done with {StrategyCard.Name(happened.Value)}",
            CompanionEventKind.EndTurn => $"{name} ended their turn",
            CompanionEventKind.Pass => $"{name} passed",
            CompanionEventKind.BecomeSpeaker => $"{name} became the speaker",
            CompanionEventKind.Eliminate => $"{name} was eliminated",
            CompanionEventKind.Score => DescribeScore(happened, name, companion),
            CompanionEventKind.EndScoring => $"{name} finished scoring",
            // The earlier ones may have been completed separately, in games from before they were done together
            CompanionEventKind.CompleteStep when StatusStep.EndOf(happened.Value - 1) == happened.Value =>
                $"Done: everything up to {StatusStep.Name(happened.Value).ToLowerInvariant()}",
            CompanionEventKind.CompleteStep => $"Done: {StatusStep.Name(happened.Value).ToLowerInvariant()}",
            CompanionEventKind.RevealAgenda => $"Agenda: {happened.Text ?? "not named"}",
            CompanionEventKind.Vote when happened.Text == null => $"{name} abstained",
            CompanionEventKind.Vote => $"{name} cast {happened.Value} vote{(happened.Value == 1 ? "" : "s")} for {happened.Text}",
            CompanionEventKind.ResolveAgenda => $"Outcome: {happened.Text}{DescribeAwards(happened, companion)}",
            CompanionEventKind.RevealObjective => $"Objective revealed: {happened.Text}",
            CompanionEventKind.DiscardLaw => $"Law repealed: {happened.Text}{DescribeAwards(happened, companion)}",
            CompanionEventKind.EnactLaw => $"Law added: {happened.Text}{(happened.Elected == null ? null : $" ({happened.Elected})")}{DescribeAwards(happened, companion)}",
            CompanionEventKind.ChangeLaw => $"Law changed: {happened.Text} ({happened.Elected}){DescribeAwards(happened, companion)}",
            CompanionEventKind.StartGame => "The game started",
            CompanionEventKind.PauseGame => "The game was paused",
            CompanionEventKind.ResumeGame => "The game was resumed",
            _ => happened.Kind.ToString()
        };
    }

    /// <returns>Such as "A +1, B -1 VP"</returns>
    public static string DescribeAwards(IEnumerable<PointAward> awards, IEnumerable<CompanionPlayer> players)
    {
        var names = players.ToDictionary(x => x.Person.Identifier, x => x.Person.Name);
        return $"{string.Join(", ", awards.Select(x => $"{names.GetValueOrDefault(x.PersonIdentifier)} {x.Points:+0;-0}"))} VP";
    }

    private static string? DescribeAwards(CompanionEvent happened, Companion companion)
    {
        return happened.Awards is { Count: > 0 } awards ? $". {DescribeAwards(awards, companion.Players)}" : null;
    }

    /// <returns>The style that gives something the colour of a player</returns>
    public static string PlayerColour(CompanionPlayerState player)
    {
        // The unknown colour has nothing to show
        return $"--player: {(player.Player.Colour?.Hex is { Length: > 0 } hex ? hex : "gray")}";
    }

    public static string Describe(PointSource source)
    {
        return source switch
        {
            PointSource.PublicObjective => "Public objective",
            PointSource.SecretObjective => "Secret objective",
            PointSource.Custodians => "Custodians token",
            PointSource.SupportForTheThrone => "Support for the Throne",
            _ => source.ToString()
        };
    }

    /// <returns>Such as 4:05 or 1:04:05, as games can take more than a day</returns>
    public static string Describe(TimeSpan time)
    {
        var hours = (int)time.TotalHours;
        return hours > 0 ? $"{hours}:{time.Minutes:00}:{time.Seconds:00}" : $"{time.Minutes}:{time.Seconds:00}";
    }

    /// <param name="expansion">What something comes with, or null if that is the base game</param>
    public static bool IsInGame(Guid? expansion, Play play)
    {
        return expansion == null || play.Expansions.Any(x => x.Identifier == expansion);
    }

    private static string DescribeSwap((int First, int Second) cards)
    {
        return $"{StrategyCard.Name(cards.First)} and {StrategyCard.Name(cards.Second)} were swapped";
    }

    private static string DescribeScore(CompanionEvent happened, string? name, Companion companion)
    {
        var points = Math.Abs(happened.Value);
        var note = happened.Text == null ? null : $" ({happened.Text})";
        var supporter = companion.Players.FirstOrDefault(x => x.Person.Identifier == happened.SupporterIdentifier)?.Person.Name;
        if (supporter != null) note = $" of {supporter}{note}";
        return $"{name} {(happened.Value > 0 ? "gained" : "lost")} {points} point{(points == 1 ? "" : "s")}: {Describe(happened.Source!.Value)}{note}";
    }
}
