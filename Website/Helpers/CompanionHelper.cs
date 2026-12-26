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
            CompanionEventKind.EndTurn => $"{name} ended their turn",
            CompanionEventKind.Pass => $"{name} passed",
            CompanionEventKind.BecomeSpeaker => $"{name} became the speaker",
            CompanionEventKind.Eliminate => $"{name} was eliminated",
            _ => happened.Kind.ToString()
        };
    }
}
