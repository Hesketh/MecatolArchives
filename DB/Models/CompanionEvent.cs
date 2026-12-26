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
}
