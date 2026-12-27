using Hesketh.MecatolArchives.API.Data;

namespace Hesketh.MecatolArchives.Website.Helpers;

public static class AgendaHelper
{
    /// <returns>What an agenda does while it is in play</returns>
    public static string DescribeLaw(Agenda agenda)
    {
        return string.Join("\n", new[] { agenda.Description, agenda.ForEffect }.Where(x => !string.IsNullOrWhiteSpace(x)));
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
