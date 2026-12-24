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

    /// <returns>A short description of what is on a tile</returns>
    public static string Summarise(TileDetails details)
    {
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
