using System.Text.RegularExpressions;

namespace Hesketh.MecatolArchives.API.Data;

public static partial class TileNumber
{
    public const int MaxLength = 32;

    /// <summary>
    /// Puts a tile number into the form it is kept in, so that "83a" and "83A" are the same tile
    /// </summary>
    /// <returns>Null if it cannot be a tile number</returns>
    public static string? Normalise(string? number)
    {
        number = number?.Trim().ToLowerInvariant();
        if (string.IsNullOrEmpty(number) || number.Length > MaxLength || !Allowed().IsMatch(number))
            return null;

        return Sided().IsMatch(number) ? number.ToUpperInvariant() : number;
    }

    [GeneratedRegex("^[a-z0-9]+$")]
    private static partial Regex Allowed();

    [GeneratedRegex("^[0-9]+[ab]$")]
    private static partial Regex Sided();
}
