namespace Hesketh.MecatolArchives.DB.Models;

public class CompanionEvent
{
    public Guid PlayIdentifier { get; set; }

    /// <summary>
    /// The first of the game is 1
    /// </summary>
    public int Number { get; set; }

    public DateTime UtcTime { get; set; }

    /// <remarks>As named by the API</remarks>
    public int Kind { get; set; }

    /// <remarks>Always one of the seats, which are kept for as long as the game is</remarks>
    public Guid? PersonIdentifier { get; set; }

    public int Value { get; set; }

    /// <summary>
    /// What points were for
    /// </summary>
    /// <remarks>As named by the API</remarks>
    public int? Source { get; set; }

    public string? Text { get; set; }

    /// <summary>
    /// The public or secret objective that it is about
    /// </summary>
    /// <remarks>Not a foreign key, as what happened is kept when an objective is deleted</remarks>
    public Guid? ObjectiveIdentifier { get; set; }

    /// <summary>
    /// The agenda that was revealed
    /// </summary>
    /// <remarks>Not a foreign key, as what happened is kept when an agenda is deleted</remarks>
    public Guid? AgendaIdentifier { get; set; }

    /// <remarks>As named by the API</remarks>
    public int? AgendaType { get; set; }

    /// <summary>
    /// Who or what a law elects, when it did not come from a vote
    /// </summary>
    public string? Elected { get; set; }

    /// <summary>
    /// Whose Support for the Throne it is
    /// </summary>
    /// <remarks>Always one of the seats, which are kept for as long as the game is</remarks>
    public Guid? SupporterIdentifier { get; set; }

    /// <summary>
    /// Whose points changed because of an agenda
    /// </summary>
    public virtual ICollection<CompanionAward> Awards { get; set; } = [];
}
