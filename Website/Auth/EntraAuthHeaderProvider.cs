using System.Net.Http.Headers;
using Hesketh.MecatolArchives.API.Client.Auth;
using Microsoft.AspNetCore.Authentication.OpenIdConnect;
using Microsoft.AspNetCore.Components.Authorization;
using Microsoft.Identity.Web;

namespace Hesketh.MecatolArchives.Website.Auth;

/// <summary>
/// Calls the API as the logged in user. The token is kept on the server and never sent to the browser.
/// </summary>
public sealed class EntraAuthHeaderProvider(
    ITokenAcquisition tokenAcquisition,
    AuthenticationStateProvider authenticationStateProvider,
    IConfiguration configuration) : IAuthHeaderProvider
{
    public async Task<AuthenticationHeaderValue> GetHeaderAsync()
    {
        // There is no HttpContext to read the user from once a page has become interactive
        var state = await authenticationStateProvider.GetAuthenticationStateAsync();

        var token = await tokenAcquisition.GetAccessTokenForUserAsync(
            [configuration[EntraSettings.ApiScopeKey]!],
            authenticationScheme: OpenIdConnectDefaults.AuthenticationScheme,
            user: state.User);

        return new AuthenticationHeaderValue("Bearer", token);
    }
}
