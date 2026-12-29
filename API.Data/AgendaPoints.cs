using System.ComponentModel.DataAnnotations;
using System.Text.Json.Serialization;

namespace Hesketh.MecatolArchives.API.Data;

/// <summary>
/// When an agenda gives or takes points
/// </summary>
/// <remarks>Kept in the database by number, so new ones go at the end</remarks>
[JsonConverter(typeof(JsonStringEnumConverter<AgendaMoment>))]
public enum AgendaMoment
{
    /// <summary>The outcome of the vote is for it</summary>
    For,

    /// <summary>The outcome of the vote is against it</summary>
    Against,

    /// <summary>Somebody becomes its owner, whether they were elected or got it from somebody else</summary>
    Gained,

    /// <summary>Somebody else becomes its owner</summary>
    Lost,

    /// <summary>It is no longer in play</summary>
    Repealed
}

/// <summary>
/// Whose points an agenda changes
/// </summary>
/// <remarks>Kept in the database by number, so new ones go at the end</remarks>
[JsonConverter(typeof(JsonStringEnumConverter<AgendaTarget>))]
public enum AgendaTarget
{
    /// <summary>The player that is elected, or whoever controls the planet that is</summary>
    Owner,

    /// <summary>Everybody who cast votes for it</summary>
    VotedFor,

    /// <summary>Whoever has the most points, which is everybody who is tied for that</summary>
    MostPoints,

    /// <summary>Whoever has the fewest points, which is everybody who is tied for that</summary>
    FewestPoints
}

/// <summary>
/// Points that an agenda gives, or takes if they are negative
/// </summary>
public sealed class AgendaPoints
{
    [EnumDataType(typeof(AgendaMoment), ErrorMessage = "There is no such time for points to change")]
    public AgendaMoment When { get; set; }

    [EnumDataType(typeof(AgendaTarget), ErrorMessage = "There is nobody like that to change the points of")]
    public AgendaTarget Target { get; set; }

    [Range(-CompanionEvent.MaxAgendaPoints, CompanionEvent.MaxAgendaPoints, ErrorMessage = "An agenda can change points by up to 3")]
    public int Points { get; set; }

    /// <returns>Why an agenda cannot have these points, or null if it can</returns>
    public static string? FindProblem(IReadOnlyCollection<AgendaPoints> points, AgendaType type, AgendaChoice choice)
    {
        if (points.Any(x => x.Points == 0)) return "An agenda cannot change points by nothing";
        if (points.DistinctBy(x => (x.When, x.Target)).Count() != points.Count)
            return "An agenda can only change the points of the same players once at a time";

        foreach (var change in points)
        {
            var isVote = change.When is AgendaMoment.For or AgendaMoment.Against;
            if (isVote != (choice == AgendaChoice.ForOrAgainst))
                return isVote
                    ? "Only an agenda that is voted for or against can change points for each of them"
                    : "An agenda that is voted for or against has no owner";
            if (isVote == (change.Target == AgendaTarget.Owner))
                return isVote ? "An agenda that is voted for or against has no owner" : "Only the points of its owner can change then";
            if (change.When is AgendaMoment.Lost or AgendaMoment.Repealed && type != AgendaType.Law)
                return "Only a law can be lost or repealed";
        }

        return null;
    }
}
