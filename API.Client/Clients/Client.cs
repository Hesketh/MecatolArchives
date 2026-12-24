using System.Net.Http.Json;
using Hesketh.MecatolArchives.API.Client.Auth;
using Hesketh.MecatolArchives.API.Data;

namespace Hesketh.MecatolArchives.API.Client.Clients;

public abstract class Client
{
    protected Client(HttpClient client, IAuthHeaderProvider authHeaderProvider)
    {
        HttpClient = client;
        AuthHeaderProvider = authHeaderProvider;
    }

    protected HttpClient HttpClient { get; }
    public IAuthHeaderProvider AuthHeaderProvider { get; }

    protected static async Task EnsureSuccessAsync(HttpResponseMessage response)
    {
        if (!response.IsSuccessStatusCode)
            throw await ApiException.CreateAsync(response);
    }

    protected async Task<TTransfer> PostAsync<TTransfer, TPost>(string endpoint, TPost entity) where TTransfer : IEntity
    {
        using var requestMessage = new HttpRequestMessage(HttpMethod.Post, endpoint);
        requestMessage.Headers.Authorization = await AuthHeaderProvider.GetHeaderAsync();
        requestMessage.Content = JsonContent.Create(entity);

        using var response = await HttpClient.SendAsync(requestMessage);
        await EnsureSuccessAsync(response);

        var content = await response.Content.ReadFromJsonAsync<TTransfer>()
                      ?? throw new InvalidOperationException("Expected valid JSON response from request");

        return content;
    }

    protected async Task PostAsync<TPostType>(string endpoint, TPostType content)
    {
        using var requestMessage = new HttpRequestMessage(HttpMethod.Post, endpoint);
        requestMessage.Headers.Authorization = await AuthHeaderProvider.GetHeaderAsync();
        requestMessage.Content = JsonContent.Create(content);

        using var response = await HttpClient.SendAsync(requestMessage);
        await EnsureSuccessAsync(response);
    }

    protected async Task<TTransfer> PutAsync<TTransfer, TPut>(string endpoint, TPut entity)
        where TTransfer : IEntity
        where TPut : IEntity
    {
        using var requestMessage = new HttpRequestMessage(HttpMethod.Put, endpoint);
        requestMessage.Headers.Authorization = await AuthHeaderProvider.GetHeaderAsync();
        requestMessage.Content = JsonContent.Create(entity);

        using var response = await HttpClient.SendAsync(requestMessage);
        await EnsureSuccessAsync(response);

        var content = await response.Content.ReadFromJsonAsync<TTransfer>()
                      ?? throw new InvalidOperationException("Expected valid JSON response from request");

        return content;
    }

    protected async Task PutAsync<TPut>(string endpoint, TPut content)
    {
        using var requestMessage = new HttpRequestMessage(HttpMethod.Put, endpoint);
        requestMessage.Headers.Authorization = await AuthHeaderProvider.GetHeaderAsync();
        requestMessage.Content = JsonContent.Create(content);

        using var response = await HttpClient.SendAsync(requestMessage);
        await EnsureSuccessAsync(response);
    }

    protected async Task DeleteAsync(string endpoint)
    {
        using var requestMessage = new HttpRequestMessage(HttpMethod.Delete, endpoint);
        requestMessage.Headers.Authorization = await AuthHeaderProvider.GetHeaderAsync();

        using var response = await HttpClient.SendAsync(requestMessage);
        await EnsureSuccessAsync(response);
    }

    protected async Task<TTransfer> GetAsync<TTransfer>(string endpoint)
    {
        using var response = await HttpClient.GetAsync(endpoint);
        await EnsureSuccessAsync(response);

        var content = await response.Content.ReadFromJsonAsync<TTransfer>()
                      ?? throw new InvalidOperationException("Expected valid JSON response from request");

        return content;
    }

    protected async Task<IEnumerable<TTransfer>> GetAllAsync<TTransfer>(string endpoint)
    {
        using var response = await HttpClient.GetAsync(endpoint);
        await EnsureSuccessAsync(response);

        var content = await response.Content.ReadFromJsonAsync<IEnumerable<TTransfer>>()
                      ?? throw new InvalidOperationException("Expected valid JSON response from request");

        return content;
    }
}