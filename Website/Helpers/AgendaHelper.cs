using Hesketh.MecatolArchives.API.Data;

namespace Hesketh.MecatolArchives.Website.Helpers;

public static class AgendaHelper
{
    /// <returns>What an agenda does while it is in play</returns>
    public static string DescribeLaw(Agenda agenda)
    {
        return string.Join("\n", new[] { agenda.Description, agenda.ForEffect }.Where(x => !string.IsNullOrWhiteSpace(x)));
    }

    /// <returns>Such as +1 VP</returns>
    public static string DescribePoints(int points)
    {
        return $"{points:+0;-0} VP";
    }

    public static string Describe(AgendaPoints change)
    {
        return $"{Describe(change.When)}: {DescribePoints(change.Points)}, {Describe(change.Target).ToLowerInvariant()}";
    }

    public static string Describe(AgendaMoment moment)
    {
        return moment.ToString();
    }

    public static string Describe(AgendaTarget target)
    {
        return target switch
        {
            AgendaTarget.Owner => "Owner",
            AgendaTarget.VotedFor => "Voted for",
            AgendaTarget.MostPoints => "Most points",
            AgendaTarget.FewestPoints => "Fewest points",
            _ => target.ToString()
        };
    }

    /// <returns>Who it is that gains or loses points</returns>
    public static string Describe(AgendaMoment moment, AgendaTarget target)
    {
        return target switch
        {
            AgendaTarget.Owner when moment == AgendaMoment.Gained => "whoever gains it",
            AgendaTarget.Owner when moment == AgendaMoment.Lost => "whoever loses it",
            AgendaTarget.Owner => "its owner",
            AgendaTarget.VotedFor => "everybody who voted \"For\"",
            AgendaTarget.MostPoints => "whoever has the most points",
            AgendaTarget.FewestPoints => "whoever has the fewest points",
            _ => target.ToString()
        };
    }

    public static string Describe(AgendaType type)
    {
        return type.ToString();
    }

    public static string Describe(AgendaChoice choice)
    {
        return choice switch
        {
            AgendaChoice.ForOrAgainst => "For or against",
            AgendaChoice.Player => "Elect player",
            AgendaChoice.Other => "Elect something else",
            AgendaChoice.Planet => "Elect planet",
            AgendaChoice.CulturalPlanet => "Elect cultural planet",
            AgendaChoice.HazardousPlanet => "Elect hazardous planet",
            AgendaChoice.IndustrialPlanet => "Elect industrial planet",
            AgendaChoice.NonHomePlanet => "Elect non-home planet other than Mecatol Rex",
            AgendaChoice.Law => "Elect law",
            AgendaChoice.StrategyCard => "Elect strategy card",
            AgendaChoice.ScoredSecretObjective => "Elect scored secret objective",
            AgendaChoice.NextAgenda => "That of the next agenda",
            _ => choice.ToString()
        };
    }
}
