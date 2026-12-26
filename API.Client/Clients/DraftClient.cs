using System.Net.Http.Json;
using Hesketh.MecatolArchives.API.Client.Auth;
using Hesketh.MecatolArchives.API.Data;

namespace Hesketh.MecatolArchives.API.Client.Clients;

public sealed class DraftClient : Client
{
    public DraftClient(HttpClient client, IAuthHeaderProvider authHeaderProvider) : base(client, authHeaderProvider)
    {
    }

    /// <summary>
    /// Every draft, newest first, which only admins can see
    /// </summary>
    public async Task<ICollection<Draft>> GetAsync()
    {
        using var requestMessage = new HttpRequestMessage(HttpMethod.Get, "drafts");
        requestMessage.Headers.Authorization = await AuthHeaderProvider.GetHeaderAsync();

        using var response = await HttpClient.SendAsync(requestMessage);
        await EnsureSuccessAsync(response);

        return await response.Content.ReadFromJsonAsync<ICollection<Draft>>()
               ?? throw new InvalidOperationException("Expected valid JSON response from request");
    }

    public Task<Draft> GetAsync(Guid identifier)
    {
        return GetAsync<Draft>($"drafts/{identifier}");
    }

    /// <returns>A number that is different after every change to the draft</returns>
    public Task<int> GetRevisionAsync(Guid identifier)
    {
        return GetAsync<int>($"drafts/{identifier}/revision");
    }

    public Task<Draft> CreateAsync(Post.Draft draft)
    {
        return PostAsync<Draft, Post.Draft>("drafts", draft);
    }

    /// <summary>
    /// Makes a pick, which does not need an admin
    /// </summary>
    public async Task<Draft> PickAsync(Guid identifier, DraftPick pick)
    {
        // Players are not logged in, so there is nothing to send to say who they are
        using var response = await HttpClient.PostAsJsonAsync($"drafts/{identifier}/picks", pick);
        await EnsureSuccessAsync(response);

        return await response.Content.ReadFromJsonAsync<Draft>()
               ?? throw new InvalidOperationException("Expected valid JSON response from request");
    }

    /// <summary>
    /// Takes back the latest pick
    /// </summary>
    /// <param name="number">The number of the pick, so that a later one is not taken back by mistake</param>
    public Task UndoAsync(Guid identifier, int number)
    {
        return DeleteAsync($"drafts/{identifier}/picks/{number}");
    }

    /// <returns>The game that was made from the draft</returns>
    public Task<Play> CompleteAsync(Guid identifier)
    {
        return PostAsync<Play, object>($"drafts/{identifier}/complete", new { });
    }

    public Task DeleteAsync(Guid identifier)
    {
        return DeleteAsync($"drafts/{identifier}");
    }
}
