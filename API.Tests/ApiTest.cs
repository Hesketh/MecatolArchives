using System.Net;
using System.Net.Http.Headers;
using Hesketh.MecatolArchives.API.Auth;
using Hesketh.MecatolArchives.API.Client.Auth;
using Hesketh.MecatolArchives.API.Client.Clients;
using Hesketh.MecatolArchives.API.Client.Extensions;
using Hesketh.MecatolArchives.API.Data;
using Microsoft.Extensions.DependencyInjection;
using Xunit;
using Post = Hesketh.MecatolArchives.API.Data.Post;

namespace Hesketh.MecatolArchives.API.Tests;

/// <summary>
/// Calls the API with the same clients as the website, logged in as an admin
/// </summary>
public abstract class ApiTest : IClassFixture<SqliteApiFactory>
{
    protected ApiTest(SqliteApiFactory factory)
    {
        Factory = factory;
        Http = factory.CreateClient();

        var clients = CreateClients(ApiFactory.CreateToken([AuthPolicies.AdminRole]));
        People = clients.GetRequiredService<PersonClient>();
        Factions = clients.GetRequiredService<FactionClient>();
        Colours = clients.GetRequiredService<ColourClient>();
        Variants = clients.GetRequiredService<VariantClient>();
        HouseRules = clients.GetRequiredService<HouseRuleClient>();
        DraftPlans = clients.GetRequiredService<DraftPlanClient>();
        Expansions = clients.GetRequiredService<ExpansionClient>();
        Plays = clients.GetRequiredService<PlayClient>();
        Statistics = clients.GetRequiredService<StatisticClient>();
        Admin = clients.GetRequiredService<AdminClient>();
    }

    protected SqliteApiFactory Factory { get; }
    protected HttpClient Http { get; }
    protected PersonClient People { get; }
    protected FactionClient Factions { get; }
    protected ColourClient Colours { get; }
    protected VariantClient Variants { get; }
    protected HouseRuleClient HouseRules { get; }
    protected DraftPlanClient DraftPlans { get; }
    protected ExpansionClient Expansions { get; }
    protected PlayClient Plays { get; }
    protected StatisticClient Statistics { get; }
    protected AdminClient Admin { get; }

    protected IServiceProvider CreateClients(string token)
    {
        var services = new ServiceCollection();
        services.AddSingleton<IAuthHeaderProvider>(new TokenHeaderProvider(token));
        services.ConfigureHttpClientDefaults(x =>
            x.ConfigurePrimaryHttpMessageHandler(() => Factory.Server.CreateHandler()));
        services.AddClients(Factory.Server.BaseAddress);
        return services.BuildServiceProvider();
    }

    protected static async Task AssertFails(HttpStatusCode status, string? message, Func<Task> action)
    {
        var exception = await Assert.ThrowsAsync<ApiException>(action);
        Assert.Equal(status, exception.StatusCode);
        if (message != null)
            Assert.Equal(message, exception.Message);
    }

    protected Task<Colour> CreateColour()
    {
        return Colours.CreateAsync(new Post.Colour { Name = "Red", Hex = "#ff0000" });
    }

    protected async Task<Post.Player> CreatePlayer(uint points = 0, bool winner = false, bool eliminated = false,
        bool hidePerson = false, bool hideFaction = false)
    {
        var person = await People.CreateAsync(new Post.Person { Name = "Player", HideFromStatistics = hidePerson });
        var faction = await Factions.CreateAsync(
            new Post.Faction { Name = "Faction", HideFromStatistics = hideFaction });
        var colour = await CreateColour();

        return new Post.Player
        {
            PersonIdentifier = person.Identifier,
            FactionIdentifier = faction.Identifier,
            ColourIdentifier = colour.Identifier,
            Points = points,
            Winner = winner,
            Eliminated = eliminated
        };
    }

    protected Task<Play> CreatePlay(Post.Player[] players, Variant? variant = null, Expansion? expansion = null,
        DateTime? date = null)
    {
        return Plays.CreateAsync(new Post.Play
        {
            UtcDate = date ?? DateTime.UtcNow,
            Players = players,
            VariantIdentifiers = variant == null ? [] : [variant.Identifier],
            ExpansionIdentifiers = expansion == null ? [] : [expansion.Identifier]
        });
    }

    private sealed class TokenHeaderProvider(string token) : IAuthHeaderProvider
    {
        public Task<AuthenticationHeaderValue> GetHeaderAsync()
        {
            return Task.FromResult(new AuthenticationHeaderValue("Bearer", token));
        }
    }
}
