using System.Net;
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
}