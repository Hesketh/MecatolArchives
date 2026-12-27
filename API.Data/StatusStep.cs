namespace Hesketh.MecatolArchives.API.Data;

/// <summary>
/// The steps of the status phase, which are known by their number from 1
/// </summary>
public static class StatusStep
{
    /// <summary>Done by one player at a time, unlike the others</summary>
    public const int ScoreObjectives = 1;

    public const int RevealObjective = 2;

    public const int ReturnCards = 8;

    // Everybody does these by themselves at the same time, so they are completed together
    private const int FirstTogether = 3;
    private const int LastTogether = 7;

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

    /// <returns>The last of the steps that are completed together with a step, which can be itself</returns>
    public static int EndOf(int step)
    {
        return step is >= FirstTogether and <= LastTogether ? LastTogether : step;
    }

    /// <returns>What is left to do before the next step that is completed separately</returns>
    public static string Describe(int step)
    {
        var end = EndOf(step);
        return end == step ? Name(step) : $"{Name(step)} through to {Name(end).ToLowerInvariant()}";
    }
}
