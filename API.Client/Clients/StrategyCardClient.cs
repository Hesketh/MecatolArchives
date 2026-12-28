using System.Net;
using Hesketh.MecatolArchives.API.Client.Auth;
using Hesketh.MecatolArchives.API.Data;

namespace Hesketh.MecatolArchives.API.Client.Clients;

public sealed class StrategyCardClient : Client
{
    public StrategyCardClient(HttpClient client, IAuthHeaderProvider authHeaderProvider) : base(client, authHeaderProvider)
    {
    }

    /// <returns>The strategy cards that have an audio cue</returns>
    public Task<IEnumerable<int>> GetCuesAsync()
    {
        return GetAllAsync<int>("strategy-cards/cues");
    }

    /// <returns>Null if the strategy card does not have an audio cue</returns>
    public async Task<StrategyCardCue?> GetCueAsync(int card, CancellationToken cancellationToken = default)
    {
        using var response = await HttpClient.GetAsync($"strategy-cards/{card}/cue", cancellationToken);
        if (response.StatusCode == HttpStatusCode.NotFound)
            return null;

        await EnsureSuccessAsync(response);
        return new StrategyCardCue(await response.Content.ReadAsByteArrayAsync(cancellationToken),
            response.Content.Headers.ContentType!.ToString());
    }

    /// <summary>
    /// Adds or replaces the audio cue of a strategy card with a WAV, MP3, Ogg or M4A file
    /// </summary>
    public async Task UpdateCueAsync(int card, byte[] content)
    {
        using var requestMessage = new HttpRequestMessage(HttpMethod.Put, $"strategy-cards/{card}/cue");
        requestMessage.Headers.Authorization = await AuthHeaderProvider.GetHeaderAsync();
        requestMessage.Content = new MultipartFormDataContent { { new ByteArrayContent(content), "file", "cue" } };

        using var response = await HttpClient.SendAsync(requestMessage);
        await EnsureSuccessAsync(response);
    }

    public Task DeleteCueAsync(int card)
    {
        return DeleteAsync($"strategy-cards/{card}/cue");
    }
}
