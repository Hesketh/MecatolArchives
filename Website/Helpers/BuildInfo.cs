using System.Globalization;
using System.Reflection;

namespace Hesketh.MecatolArchives.Website.Helpers;

/// <summary>
/// The commit that the website was built from, which is added to the assembly by Website.csproj
/// </summary>
public static class BuildInfo
{
    /// <summary>
    /// The short commit ID, as used to tag the Docker images. Null if it was not known when building.
    /// </summary>
    public static string? Commit { get; } = GetMetadata("CommitHash") is { } hash ? hash[..Math.Min(7, hash.Length)] : null;

    public static DateTimeOffset? CommitDate { get; } =
        DateTimeOffset.TryParse(GetMetadata("CommitDate"), CultureInfo.InvariantCulture, out var date) ? date : null;

    private static string? GetMetadata(string key)
    {
        var value = typeof(BuildInfo).Assembly.GetCustomAttributes<AssemblyMetadataAttribute>()
            .FirstOrDefault(x => x.Key == key)?.Value;
        return string.IsNullOrWhiteSpace(value) ? null : value;
    }
}
