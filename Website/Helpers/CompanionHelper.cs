using Hesketh.MecatolArchives.API.Data;

namespace Hesketh.MecatolArchives.Website.Helpers;

public static class CompanionHelper
{
    public static string Describe(CompanionPhase phase)
    {
        return $"{phase} phase";
    }

    /// <returns>A line of the history of a game</returns>
    public static string Describe(CompanionEvent happened, Companion companion)
    {
        var name = companion.Players.FirstOrDefault(x => x.Person.Identifier == happened.PersonIdentifier)?.Person.Name;
        return happened.Kind switch
        {
            CompanionEventKind.PickCard => $"{name} picked {StrategyCard.Name(happened.Value)}",
            CompanionEventKind.GoFirst => $"{name} goes first this round",
            CompanionEventKind.TacticalAction => $"{name} took a tactical action",
            CompanionEventKind.StrategicAction => $"{name} used {StrategyCard.Name(happened.Value)}",
            CompanionEventKind.ComponentAction => $"{name} took a component action",
            CompanionEventKind.CompletePrimary => $"{name} finished the primary of {StrategyCard.Name(StrategyCard.Imperial)}",
            CompanionEventKind.EndTurn => $"{name} ended their turn",
            CompanionEventKind.Pass => $"{name} passed",
            CompanionEventKind.BecomeSpeaker => $"{name} became the speaker",
            CompanionEventKind.Eliminate => $"{name} was eliminated",
            CompanionEventKind.Score => DescribeScore(happened, name),
            CompanionEventKind.EndScoring => $"{name} finished scoring",
            // The earlier ones may have been completed separately, in games from before they were done together
            CompanionEventKind.CompleteStep when StatusStep.EndOf(happened.Value - 1) == happened.Value =>
                $"Done: everything up to {StatusStep.Name(happened.Value).ToLowerInvariant()}",
            CompanionEventKind.CompleteStep => $"Done: {StatusStep.Name(happened.Value).ToLowerInvariant()}",
            CompanionEventKind.RevealAgenda => $"Agenda: {happened.Text ?? "not named"}",
            CompanionEventKind.Vote when happened.Text == null => $"{name} abstained",
            CompanionEventKind.Vote => $"{name} cast {happened.Value} vote{(happened.Value == 1 ? "" : "s")} for {happened.Text}",
            CompanionEventKind.ResolveAgenda => $"Outcome: {happened.Text}",
            CompanionEventKind.RevealObjective => $"Objective revealed: {happened.Text}",
            CompanionEventKind.StartGame => "The game started",
            CompanionEventKind.PauseGame => "The game was paused",
            CompanionEventKind.ResumeGame => "The game was resumed",
            _ => happened.Kind.ToString()
        };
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

    /// <returns>What a timer is for</returns>
    public static string Describe(CompanionTimer timer, CompanionState state)
    {
        return timer.Kind switch
        {
            CompanionTimerKind.Player => state.Find(timer.Player).Person.Name,
            CompanionTimerKind.StrategyCard => StrategyCard.Name(timer.Card),
            CompanionTimerKind.StatusPhase => "Status phase",
            CompanionTimerKind.AgendaPhase => "Agenda phase",
            _ => "Whole game"
        };
    }

    /// <param name="expansion">What something comes with, or null if that is the base game</param>
    public static bool IsInGame(Guid? expansion, Play play)
    {
        return expansion == null || play.Expansions.Any(x => x.Identifier == expansion);
    }

    /// <returns>Whether a public objective is one of those of the game and has not been revealed yet</returns>
    public static bool CanReveal(PublicObjective objective, Play play, CompanionState state)
    {
        return IsInGame(objective.ExpansionIdentifier, play) && state.FindObjective(objective.Identifier) == null;
    }

    private static string DescribeScore(CompanionEvent happened, string? name)
    {
        var points = Math.Abs(happened.Value);
        var note = happened.Text == null ? null : $" ({happened.Text})";
        return $"{name} {(happened.Value > 0 ? "gained" : "lost")} {points} point{(points == 1 ? "" : "s")}: {Describe(happened.Source!.Value)}{note}";
    }
}
