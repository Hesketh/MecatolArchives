namespace Hesketh.MecatolArchives.API.Data;

/// <summary>
/// The strategy cards, which are known by their initiative from 1 to 8
/// </summary>
public static class StrategyCard
{
    public const int Politics = 3;
    public const int Imperial = 8;

    private static readonly string[] Names =
        ["Leadership", "Diplomacy", "Politics", "Construction", "Trade", "Warfare", "Technology", "Imperial"];

    public static IEnumerable<int> All => Enumerable.Range(1, Names.Length);

    /// <returns>Two cards as the value of an event that swaps them</returns>
    public static int ToPair(int first, int second)
    {
        return first * 10 + second;
    }

    public static (int First, int Second) FromPair(int pair)
    {
        return (pair / 10, pair % 10);
    }

    public static string Name(int card)
    {
        return Names[card - 1];
    }
}
