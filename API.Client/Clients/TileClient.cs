using System.Net;
using Hesketh.MecatolArchives.API.Client.Auth;
using Hesketh.MecatolArchives.API.Data;

namespace Hesketh.MecatolArchives.API.Client.Clients;

public sealed class TileClient : Client
{
    public TileClient(HttpClient client, IAuthHeaderProvider authHeaderProvider) : base(client, authHeaderProvider)
    {
    }

    /// <returns>The numbers of the tiles that have an image</returns>
    public async Task<IEnumerable<string>> GetAsync()
    {
        return await GetAllAsync<string>("tiles");
    }

    /// <returns>The expansions of each tile that is not from the base game, by tile number</returns>
    public async Task<IReadOnlyDictionary<string, ICollection<Guid>>> GetExpansionsAsync()
    {
        return await GetAsync<Dictionary<string, ICollection<Guid>>>("tiles/expansions");
    }

    /// <summary>
    /// Replaces the expansions that a tile comes with
    /// </summary>
    public Task UpdateExpansionsAsync(string number, ICollection<Guid> identifiers)
    {
        return PutAsync($"tiles/{Uri.EscapeDataString(number)}/expansions", identifiers);
    }

    /// <returns>What is on each tile that it has been recorded for, by tile number</returns>
    public async Task<IReadOnlyDictionary<string, TileDetails>> GetDetailsAsync()
    {
        return await GetAsync<Dictionary<string, TileDetails>>("tiles/details");
    }

    /// <summary>
    /// Replaces what is recorded as being on a tile
    /// </summary>
    public Task UpdateDetailsAsync(string number, TileDetails details)
    {
        return PutAsync($"tiles/{Uri.EscapeDataString(number)}/details", details);
    }

    /// <returns>Null if there is no image for the tile</returns>
    public async Task<TileImage?> GetImageAsync(string number, CancellationToken cancellationToken = default)
    {
        using var response = await HttpClient.GetAsync($"tiles/{Uri.EscapeDataString(number)}/image", cancellationToken);
        if (response.StatusCode == HttpStatusCode.NotFound)
            return null;

        await EnsureSuccessAsync(response);
        return new TileImage(await response.Content.ReadAsByteArrayAsync(cancellationToken),
            response.Content.Headers.ContentType!.ToString());
    }

    /// <summary>
    /// Adds or replaces the image of a tile with a PNG or WebP image
    /// </summary>
    public async Task UpdateImageAsync(string number, byte[] content)
    {
        using var requestMessage =
            new HttpRequestMessage(HttpMethod.Put, $"tiles/{Uri.EscapeDataString(number)}/image");
        requestMessage.Headers.Authorization = await AuthHeaderProvider.GetHeaderAsync();
        requestMessage.Content = new MultipartFormDataContent { { new ByteArrayContent(content), "file", "tile" } };

        using var response = await HttpClient.SendAsync(requestMessage);
        await EnsureSuccessAsync(response);
    }

    public Task DeleteImageAsync(string number)
    {
        return DeleteAsync($"tiles/{Uri.EscapeDataString(number)}");
    }
}
