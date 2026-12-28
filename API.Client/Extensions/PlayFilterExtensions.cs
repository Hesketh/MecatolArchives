using Hesketh.MecatolArchives.API.Data;

namespace Hesketh.MecatolArchives.API.Client.Extensions;

internal static class PlayFilterExtensions
{
    public static string ToQuery(this PlayFilter filter)
    {
        return string.Join('&', filter.PlayerCounts.Select(x => $"playerCounts={x}")
            .Concat(filter.WithPeople.Select(x => $"withPeople={x}"))
            .Concat(filter.WithoutPeople.Select(x => $"withoutPeople={x}"))
            .Concat(filter.WithFactions.Select(x => $"withFactions={x}"))
            .Concat(filter.WithoutFactions.Select(x => $"withoutFactions={x}"))
            .Concat(filter.WithExpansions.Select(x => $"withExpansions={x}"))
            .Concat(filter.WithoutExpansions.Select(x => $"withoutExpansions={x}"))
            .Concat(filter.Status is { } status ? [$"status={status}"] : Array.Empty<string>()));
    }
}
