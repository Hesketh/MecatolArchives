using System.Text.RegularExpressions;
using Hesketh.MecatolArchives.API.Data;

namespace Hesketh.MecatolArchives.Website.Helpers;

public static partial class TileDetailsHelper
{
    /// <returns>Each of the flags that can be chosen, other than none</returns>
    public static IEnumerable<T> Choices<T>() where T : struct, Enum
    {
        return Enum.GetValues<T>().Where(x => Convert.ToInt32(x) != 0);
    }

    /// <returns>The name of a single flag, with spaces between its words</returns>
    public static string Name<T>(T value) where T : struct, Enum
    {
        return Words().Replace(value.ToString(), " ");
    }

    /// <returns>The name of a side of a tile, which are numbered clockwise from the top</returns>
    public static string SideName(int side)
    {
        return side switch
        {
            0 => "Top", 1 => "Top right", 2 => "Bottom right", 3 => "Bottom", 4 => "Bottom left", _ => "Top left"
        };
    }

    /// <returns>Why two adjacent tiles would be better apart</returns>
    public static string Describe(MapClash clash)
    {
        var reasons = Choices<Wormholes>().Where(x => clash.Wormholes.HasFlag(x))
            .Select(x => $"{Name(x).ToLowerInvariant()} wormholes").ToList();
        if (clash.Anomalies)
            reasons.Insert(0, "anomalies");

        return $"{clash.First} and {clash.Second} ({string.Join(" and ", reasons)})";
    }

    /// <returns>A short description of what is on a tile</returns>
    public static string Summarise(TileDetails details)
    {
        if (details.Hyperlanes.Count > 0)
            return $"Hyperlane with {details.Hyperlanes.Count} {(details.Hyperlanes.Count == 1 ? "connection" : "connections")}";

        var parts = new List<string>();
        if (details.HomeSystem)
            parts.Add("Home system");
        parts.AddRange(Choices<Anomalies>().Where(x => details.Anomalies.HasFlag(x)).Select(Name));
        parts.AddRange(Choices<Wormholes>().Where(x => details.Wormholes.HasFlag(x)).Select(x => $"{Name(x)} wormhole"));
        parts.AddRange(details.Planets.Select(x => $"{x.Name} {x.Resources}/{x.Influence}{(x.Legendary ? " ★" : null)}"));

        return parts.Count == 0 ? "Empty space" : string.Join(", ", parts);
    }

    [GeneratedRegex("(?<=[a-z])(?=[A-Z])")]
    private static partial Regex Words();
}
