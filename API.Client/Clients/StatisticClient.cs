using Hesketh.MecatolArchives.API.Client.Auth;
using Hesketh.MecatolArchives.API.Client.Extensions;
using Hesketh.MecatolArchives.API.Data;

namespace Hesketh.MecatolArchives.API.Client.Clients;

public sealed class StatisticClient : Client
{
    public StatisticClient(HttpClient client, IAuthHeaderProvider authHeaderProvider) : base(client, authHeaderProvider)
    {
    }

    public async Task<Statistics> GetFactionStatistics(PlayFilter? filter = null)
    {
        return await GetAsync<Statistics>("stats/factions?" + (filter ?? new PlayFilter()).ToQuery());
    }

    public async Task<Statistics> GetPersonFactionStatistics(Guid personIdentifier)
    {
        return await GetAsync<Statistics>($"stats/factions/person={personIdentifier}");
    }

    public async Task<Statistics> GetPeopleStatistics(PlayFilter? filter = null)
    {
        return await GetAsync<Statistics>("stats/people?" + (filter ?? new PlayFilter()).ToQuery());
    }

    public async Task<Statistics> GetFactionPeopleStatistics(Guid factionIdentifier)
    {
        return await GetAsync<Statistics>($"stats/people/faction={factionIdentifier}");
    }

    public async Task<int[]> GetPlayerCounts()
    {
        return await GetAsync<int[]>("stats/player-counts");
    }
}
