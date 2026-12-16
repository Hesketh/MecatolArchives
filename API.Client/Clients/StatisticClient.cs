using Hesketh.MecatolArchives.API.Client.Auth;
using Hesketh.MecatolArchives.API.Data;

namespace Hesketh.MecatolArchives.API.Client.Clients;

public sealed class StatisticClient : Client
{
    public StatisticClient(HttpClient client, IAuthHeaderProvider authHeaderProvider) : base(client, authHeaderProvider)
    {
    }

    public async Task<Statistics> GetFactionStatistics(PlayFilter? filter = null)
    {
        return await GetAsync<Statistics>("stats/factions?" + GetQuery(filter ?? new PlayFilter()));
    }

    public async Task<Statistics> GetPersonFactionStatistics(Guid personIdentifier)
    {
        return await GetAsync<Statistics>($"stats/factions/person={personIdentifier}");
    }

    public async Task<Statistics> GetPeopleStatistics(PlayFilter? filter = null)
    {
        return await GetAsync<Statistics>("stats/people?" + GetQuery(filter ?? new PlayFilter()));
    }

    public async Task<Statistics> GetFactionPeopleStatistics(Guid factionIdentifier)
    {
        return await GetAsync<Statistics>($"stats/people/faction={factionIdentifier}");
    }

    public async Task<int[]> GetPlayerCounts()
    {
        return await GetAsync<int[]>("stats/player-counts");
    }

    private static string GetQuery(PlayFilter filter)
    {
        return string.Join('&', filter.PlayerCounts.Select(x => $"playerCounts={x}")
            .Concat(filter.WithPeople.Select(x => $"withPeople={x}"))
            .Concat(filter.WithoutPeople.Select(x => $"withoutPeople={x}"))
            .Concat(filter.WithExpansions.Select(x => $"withExpansions={x}"))
            .Concat(filter.WithoutExpansions.Select(x => $"withoutExpansions={x}")));
    }
}
