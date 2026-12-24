using System.Net.Http.Json;
using Hesketh.MecatolArchives.API.Client.Auth;
using Hesketh.MecatolArchives.API.Data;

namespace Hesketh.MecatolArchives.API.Client.Clients;

/// <summary>
/// Pictures from games. All of these need an admin, including reading them
/// </summary>
public sealed class PlayImageClient : Client
{
    public PlayImageClient(HttpClient client, IAuthHeaderProvider authHeaderProvider) : base(client, authHeaderProvider)
    {
    }

    public async Task<ICollection<PlayImage>> GetAsync(Guid playIdentifier)
    {
        using var response = await SendAsync(HttpMethod.Get, Endpoint(playIdentifier));
        return await response.Content.ReadFromJsonAsync<ICollection<PlayImage>>()
               ?? throw new InvalidOperationException("Expected valid JSON response from request");
    }

    public async Task<(byte[] Content, string ContentType)> GetContentAsync(Guid playIdentifier, Guid identifier,
        CancellationToken cancellationToken = default)
    {
        using var response = await SendAsync(HttpMethod.Get, $"{Endpoint(playIdentifier)}/{identifier}",
            cancellationToken: cancellationToken);
        return (await response.Content.ReadAsByteArrayAsync(cancellationToken),
            response.Content.Headers.ContentType!.ToString());
    }

    /// <summary>
    /// Adds a PNG, WebP or JPEG image to a game
    /// </summary>
    public async Task AddAsync(Guid playIdentifier, byte[] content)
    {
        var form = new MultipartFormDataContent { { new ByteArrayContent(content), "file", "image" } };
        using var response = await SendAsync(HttpMethod.Post, Endpoint(playIdentifier), form);
    }

    public Task DeleteImageAsync(Guid playIdentifier, Guid identifier)
    {
        return DeleteAsync($"{Endpoint(playIdentifier)}/{identifier}");
    }

    private static string Endpoint(Guid playIdentifier)
    {
        return $"plays/{playIdentifier}/images";
    }

    private async Task<HttpResponseMessage> SendAsync(HttpMethod method, string endpoint, HttpContent? content = null,
        CancellationToken cancellationToken = default)
    {
        using var requestMessage = new HttpRequestMessage(method, endpoint);
        requestMessage.Headers.Authorization = await AuthHeaderProvider.GetHeaderAsync();
        requestMessage.Content = content;

        var response = await HttpClient.SendAsync(requestMessage, cancellationToken);
        await EnsureSuccessAsync(response);
        return response;
    }
}
