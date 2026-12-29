using System.Net;
using System.Net.Http.Json;
using Hesketh.MecatolArchives.API.Client.Auth;
using Hesketh.MecatolArchives.API.Data;

namespace Hesketh.MecatolArchives.API.Client.Clients;

public sealed class FactionClient : EntityClient<Faction, Faction, Post.Faction>
{
    public FactionClient(HttpClient client, IAuthHeaderProvider authHeaderProvider) : base(client, authHeaderProvider,
        "factions")
    {
    }

    /// <returns>Null if the faction does not have an icon</returns>
    public async Task<FactionIcon?> GetIconAsync(Guid identifier, CancellationToken cancellationToken = default)
    {
        using var response = await HttpClient.GetAsync($"factions/{identifier}/icon", cancellationToken);
        if (response.StatusCode == HttpStatusCode.NotFound)
            return null;

        await EnsureSuccessAsync(response);
        return new FactionIcon(await response.Content.ReadAsByteArrayAsync(cancellationToken),
            response.Content.Headers.ContentType!.ToString());
    }

    /// <summary>
    /// Replaces the icon of a faction with a PNG, WebP or JPEG image
    /// </summary>
    public async Task UpdateIconAsync(Guid identifier, byte[] content)
    {
        using var requestMessage = new HttpRequestMessage(HttpMethod.Put, $"factions/{identifier}/icon");
        requestMessage.Headers.Authorization = await AuthHeaderProvider.GetHeaderAsync();
        requestMessage.Content = new MultipartFormDataContent { { new ByteArrayContent(content), "file", "icon" } };

        using var response = await HttpClient.SendAsync(requestMessage);
        await EnsureSuccessAsync(response);
    }

    /// <returns>The factions that have a picture of their reference card</returns>
    public async Task<ICollection<Guid>> GetReferenceCardsAsync()
    {
        using var response = await HttpClient.GetAsync("factions/reference-cards");
        await EnsureSuccessAsync(response);
        return (await response.Content.ReadFromJsonAsync<ICollection<Guid>>())!;
    }

    /// <returns>Null if the faction does not have a picture of its reference card</returns>
    public async Task<FactionReferenceCard?> GetReferenceCardAsync(Guid identifier,
        CancellationToken cancellationToken = default)
    {
        using var response = await HttpClient.GetAsync($"factions/{identifier}/reference-card", cancellationToken);
        if (response.StatusCode == HttpStatusCode.NotFound)
            return null;

        await EnsureSuccessAsync(response);
        return new FactionReferenceCard(await response.Content.ReadAsByteArrayAsync(cancellationToken),
            response.Content.Headers.ContentType!.ToString());
    }

    /// <summary>
    /// Replaces the picture of the reference card of a faction with a PNG, WebP or JPEG image
    /// </summary>
    public async Task UpdateReferenceCardAsync(Guid identifier, byte[] content)
    {
        using var requestMessage = new HttpRequestMessage(HttpMethod.Put, $"factions/{identifier}/reference-card");
        requestMessage.Headers.Authorization = await AuthHeaderProvider.GetHeaderAsync();
        requestMessage.Content = new MultipartFormDataContent
            { { new ByteArrayContent(content), "file", "reference-card" } };

        using var response = await HttpClient.SendAsync(requestMessage);
        await EnsureSuccessAsync(response);
    }
}
