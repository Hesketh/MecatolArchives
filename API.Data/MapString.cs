using System.Text.RegularExpressions;

namespace Hesketh.MecatolArchives.API.Data;

/// <param name="Q">Columns of the hexagon grid are numbered by <paramref name="R"/>, this is the other axis</param>
/// <param name="R">How many columns to the right of the centre</param>
/// <param name="Number">Null for a home system that has not been filled in</param>
/// <param name="Rotation">Clockwise, in sixths of a turn</param>
public sealed record MapTile(int Q, int R, string? Number, int Rotation);

/// <summary>
/// Reads the map strings used by https://keeganw.github.io/ti4/ and Tabletop Simulator
/// </summary>
public static partial class MapString
{
    private const string MecatolRex = "18";
    private const int MaxRings = 10;

    private static readonly (int Q, int R)[] Sides = [(-1, 1), (-1, 0), (0, -1), (1, -1), (1, 0), (0, 1)];

    /// <returns>
    /// The tiles that are on the map, which is empty if no string was given. Null if the string is not a map.
    /// </returns>
    public static IReadOnlyList<MapTile>? Parse(string? map)
    {
        if (string.IsNullOrWhiteSpace(map)) return [];

        var tokens = Tokens(map.Trim()).ToList();
        var positions = Positions().Take(tokens.Count).ToList();
        if (tokens.Count > positions.Count) return null;

        var tiles = new List<MapTile>();
        foreach (var (token, position) in tokens.Zip(positions))
        {
            if (token is "" or "-1") continue;

            if (token == "0")
            {
                tiles.Add(new MapTile(position.Q, position.R, null, 0));
                continue;
            }

            var match = Hyperlane().Match(token);
            if (!match.Success) match = Rotated().Match(token);

            var number = match.Success ? match.Groups["number"].Value : token;
            var rotation = match.Success && match.Groups["rotation"].Success
                ? int.Parse(match.Groups["rotation"].Value)
                : 0;

            if (!Tile().IsMatch(number)) return null;

            tiles.Add(new MapTile(position.Q, position.R, TileNumber.Normalise(number), rotation));
        }

        // Such as a string of nothing but separators
        return tiles.Count > 0 ? tiles : null;
    }

    /// <returns>A token for each position, starting with the centre</returns>
    private static IEnumerable<string> Tokens(string map)
    {
        // A whole address from the map generator can be given
        var address = Address().Match(map);
        if (address.Success) map = Uri.UnescapeDataString(address.Groups["tiles"].Value);

        if (map.Contains(','))
            return map.TrimStart('[').TrimEnd(']').Split(',', StringSplitOptions.TrimEntries);

        var tokens = map.Split((char[]?)null, StringSplitOptions.RemoveEmptyEntries).ToList();
        if (tokens.Count == 0) return tokens;

        // Tabletop Simulator strings leave out the centre, which is Mecatol Rex. It is included when it is given in
        // braces, or when Mecatol Rex is in the string, such as in maps that have it away from the centre.
        if (tokens[0] is ['{', .., '}'])
            tokens[0] = tokens[0][1..^1];
        else if (!tokens.Any(MapLayout.IsMecatolRex))
            tokens.Insert(0, MecatolRex);

        return tokens;
    }

    /// <returns>How a tile is written in a map string, which <see cref="Parse"/> reads back</returns>
    public static string Token(string number, int rotation)
    {
        // The hyperlanes of the game always have how far they are turned, without a dash as for Tabletop Simulator
        if (Hyperlane().IsMatch(number)) return $"{number}{rotation}";
        return rotation == 0 ? number : $"{number}-{rotation}";
    }

    /// <returns>Whether a tile can be part of a map string, as not every name that a tile can have is allowed there</returns>
    public static bool CanContain(string number)
    {
        return Tile().IsMatch(number);
    }

    /// <returns>Where a place in a map string is on the map, with 0 being the centre</returns>
    public static (int Q, int R) PositionOf(int index)
    {
        return Positions().ElementAt(index);
    }

    /// <summary>
    /// The centre, then each ring around it, clockwise from the top
    /// </summary>
    internal static IEnumerable<(int Q, int R)> Positions()
    {
        yield return (0, 0);

        for (var ring = 1; ring <= MaxRings; ring++)
        {
            var (q, r) = (ring, 0);
            foreach (var side in Sides)
                for (var step = 0; step < ring; step++)
                {
                    yield return (q, r);
                    (q, r) = (q + side.Q, r + side.R);
                }
        }
    }

    // Numbers, and the hyperlanes and other extras of the map generator
    [GeneratedRegex(@"^([0-9]{1,4}[ab]?|er[0-9]+|hyp[a-z0-9]+)$", RegexOptions.IgnoreCase)]
    private static partial Regex Tile();

    [GeneratedRegex("[?&]tiles=(?<tiles>[^&#]*)")]
    private static partial Regex Address();

    // Tabletop Simulator leaves out the dash, as in 83A2
    [GeneratedRegex("^(?<number>(8[3-9]|9[01])[ABab])-?(?<rotation>[0-5])?$")]
    private static partial Regex Hyperlane();

    [GeneratedRegex("^(?<number>.+?)-(?<rotation>[0-5])$")]
    private static partial Regex Rotated();
}
