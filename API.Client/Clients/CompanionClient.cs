using System.Net.Http.Json;
using Hesketh.MecatolArchives.API.Client.Auth;
using Hesketh.MecatolArchives.API.Data;

namespace Hesketh.MecatolArchives.API.Client.Clients;

/// <remarks>
/// Players are not logged in, so nothing is sent to say who they are. Knowing the link is enough to change a game.
/// </remarks>
public sealed class CompanionClient : Client
{
    public CompanionClient(HttpClient client, IAuthHeaderProvider authHeaderProvider) : base(client, authHeaderProvider)
    {
    }

    public Task<Companion> GetAsync(Guid link)
    {
        return GetAsync<Companion>($"companions/{link}");
    }

    /// <returns>A number that is different after every change to the game</returns>
    public Task<int> GetRevisionAsync(Guid link)
    {
        return GetAsync<int>($"companions/{link}/revision");
    }

    public async Task<Companion> AddAsync(Guid link, CompanionEvent next)
    {
        using var response = await HttpClient.PostAsJsonAsync($"companions/{link}/events", next);
        await EnsureSuccessAsync(response);

        return await response.Content.ReadFromJsonAsync<Companion>()
               ?? throw new InvalidOperationException("Expected valid JSON response from request");
    }

    /// <summary>
    /// Takes back the latest event
    /// </summary>
    /// <param name="number">The number of the event, so that a later one is not taken back by mistake</param>
    public async Task UndoAsync(Guid link, int number)
    {
        using var response = await HttpClient.DeleteAsync($"companions/{link}/events/{number}");
        await EnsureSuccessAsync(response);
    }

    /// <summary>
    /// What has happened in a game, which anybody can see
    /// </summary>
    public Task<Companion> GetByPlayAsync(Guid playIdentifier)
    {
        return GetAsync<Companion>($"plays/{playIdentifier}/companion");
    }

    /// <returns>A number that is different after every change to the game</returns>
    public Task<int> GetRevisionByPlayAsync(Guid playIdentifier)
    {
        return GetAsync<int>($"plays/{playIdentifier}/companion/revision");
    }

    /// <summary>
    /// The link to the companion of a game, which only admins can look up
    /// </summary>
    public async Task<CompanionAccess> GetAccessAsync(Guid playIdentifier)
    {
        using var requestMessage = new HttpRequestMessage(HttpMethod.Get, $"plays/{playIdentifier}/companion/access");
        requestMessage.Headers.Authorization = await AuthHeaderProvider.GetHeaderAsync();

        using var response = await HttpClient.SendAsync(requestMessage);
        await EnsureSuccessAsync(response);

        return await response.Content.ReadFromJsonAsync<CompanionAccess>()
               ?? throw new InvalidOperationException("Expected valid JSON response from request");
    }

    /// <summary>
    /// Replaces the link, after which the old one no longer works
    /// </summary>
    public Task ResetLinkAsync(Guid playIdentifier)
    {
        return PostAsync($"plays/{playIdentifier}/companion/reset-link", new { });
    }

    public Task SetShownOnDraftAsync(Guid playIdentifier, bool shown)
    {
        return PutAsync($"plays/{playIdentifier}/companion/shown-on-draft", shown);
    }
}
