using System.Net;
using Hesketh.MecatolArchives.API.Client.Auth;

namespace Hesketh.MecatolArchives.API.Client.Clients;

public sealed class AdminClient : Client
{
    public AdminClient(HttpClient client, IAuthHeaderProvider authHeaderProvider) : base(client, authHeaderProvider)
    {
    }

    /// <summary>
    /// Asks the API if the current user is an admin
    /// </summary>
    public async Task<bool> Confirm()
    {
        using var requestMessage = new HttpRequestMessage(HttpMethod.Get, "admin");
        requestMessage.Headers.Authorization = await AuthHeaderProvider.GetHeaderAsync();

        using var response = await HttpClient.SendAsync(requestMessage);
        if (response.StatusCode is HttpStatusCode.Unauthorized or HttpStatusCode.Forbidden)
            return false;

        response.EnsureSuccessStatusCode();
        return true;
    }
}