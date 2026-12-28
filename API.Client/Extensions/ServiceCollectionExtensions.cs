using Hesketh.MecatolArchives.API.Client.Clients;
using Microsoft.Extensions.DependencyInjection;

namespace Hesketh.MecatolArchives.API.Client.Extensions;

public static class ServiceCollectionExtensions
{
    /// <summary>
    /// The assumption is that you have already registered an IAuthHeaderProvider
    /// </summary>
    /// <param name="serviceCollection">The application services you are adding too</param>
    /// <param name="apiAddress">The address of the Mecatol Archives API Server</param>
    /// <returns></returns>
    public static IServiceCollection AddClients(this IServiceCollection serviceCollection, Uri apiAddress)
    {
        serviceCollection.AddHttpClient<AdminClient>(client => { client.BaseAddress = apiAddress; });
        serviceCollection.AddHttpClient<AgendaClient>(client => { client.BaseAddress = apiAddress; });
        serviceCollection.AddHttpClient<ColourClient>(client => { client.BaseAddress = apiAddress; });
        serviceCollection.AddHttpClient<ExpansionClient>(client => { client.BaseAddress = apiAddress; });
        serviceCollection.AddHttpClient<FactionClient>(client => { client.BaseAddress = apiAddress; });
        serviceCollection.AddHttpClient<PersonClient>(client => { client.BaseAddress = apiAddress; });
        serviceCollection.AddHttpClient<VariantClient>(client => { client.BaseAddress = apiAddress; });
        serviceCollection.AddHttpClient<GalacticEventClient>(client => { client.BaseAddress = apiAddress; });
        serviceCollection.AddHttpClient<HouseRuleClient>(client => { client.BaseAddress = apiAddress; });
        serviceCollection.AddHttpClient<MapClient>(client => { client.BaseAddress = apiAddress; });
        serviceCollection.AddHttpClient<CompanionClient>(client => { client.BaseAddress = apiAddress; });
        serviceCollection.AddHttpClient<DraftClient>(client => { client.BaseAddress = apiAddress; });
        serviceCollection.AddHttpClient<DraftPlanClient>(client => { client.BaseAddress = apiAddress; });
        serviceCollection.AddHttpClient<PlayClient>(client => { client.BaseAddress = apiAddress; });
        serviceCollection.AddHttpClient<PlayImageClient>(client => { client.BaseAddress = apiAddress; });
        serviceCollection.AddHttpClient<PublicObjectiveClient>(client => { client.BaseAddress = apiAddress; });
        serviceCollection.AddHttpClient<SecretObjectiveClient>(client => { client.BaseAddress = apiAddress; });
        serviceCollection.AddHttpClient<StrategyCardClient>(client => { client.BaseAddress = apiAddress; });
        serviceCollection.AddHttpClient<TileClient>(client => { client.BaseAddress = apiAddress; });
        serviceCollection.AddHttpClient<StatisticClient>(client => { client.BaseAddress = apiAddress; });

        return serviceCollection;
    }
}