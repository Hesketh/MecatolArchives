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

    public static string Name(int card)
    {
        return Names[card - 1];
    }
}
