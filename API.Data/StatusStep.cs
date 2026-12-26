namespace Hesketh.MecatolArchives.API.Data;

/// <summary>
/// The steps of the status phase, which are known by their number from 1
/// </summary>
public static class StatusStep
{
    /// <summary>Done by one player at a time, unlike the others</summary>
    public const int ScoreObjectives = 1;

    public const int RevealObjective = 2;

    private static readonly string[] Names =
    [
        "Score objectives", "Reveal a public objective", "Draw action cards", "Remove command tokens from the board",
        "Gain and redistribute command tokens", "Ready cards", "Repair units", "Return strategy cards"
    ];

    public static int Last => Names.Length;
    public static IEnumerable<int> All => Enumerable.Range(1, Last);

    public static string Name(int step)
    {
        return Names[step - 1];
    }
}
