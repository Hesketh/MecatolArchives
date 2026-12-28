namespace Hesketh.MecatolArchives.API.Data;

/// <summary>
/// The tags that maps are given to find them by. Those that differ only by case are the same tag.
/// </summary>
public static class MapTags
{
    public const int MaxLength = 50;
    public const int MaxCount = 20;

    /// <summary>
    /// Tidies up tags, leaving out any that are blank or repeated
    /// </summary>
    /// <param name="existing">Tags already in use, the spelling of which is kept</param>
    public static List<string> Tidy(IEnumerable<string?> tags, IEnumerable<string> existing)
    {
        var known = existing.ToList();
        return tags
            .Select(x => string.Join(' ', (x ?? string.Empty).Split((char[]?)null, StringSplitOptions.RemoveEmptyEntries)))
            .Where(x => x.Length > 0)
            .Select(x => known.FirstOrDefault(y => Same(x, y)) ?? x)
            .Distinct(StringComparer.OrdinalIgnoreCase)
            .Order(StringComparer.OrdinalIgnoreCase)
            .ToList();
    }

    /// <summary>
    /// The tags to offer for what has been typed: those already in use, starting with the closest, and then what was
    /// typed as a new one, unless it is already in use or chosen
    /// </summary>
    public static List<string> Suggest(string? typed, IEnumerable<string> existing, IReadOnlyCollection<string> chosen)
    {
        var text = Tidy([typed], []).FirstOrDefault() ?? string.Empty;
        var available = Tidy(existing, []).Where(x => !chosen.Any(y => Same(x, y))).ToList();
        var suggestions = available
            .Where(x => x.Contains(text, StringComparison.OrdinalIgnoreCase))
            .OrderBy(x => Same(x, text) ? 0 : x.StartsWith(text, StringComparison.OrdinalIgnoreCase) ? 1 : 2)
            .ToList();

        if (text.Length > 0 && !suggestions.Concat(chosen).Any(x => Same(x, text))) suggestions.Add(text);
        return suggestions;
    }

    public static bool Same(string first, string second)
    {
        return string.Equals(first, second, StringComparison.OrdinalIgnoreCase);
    }
}
