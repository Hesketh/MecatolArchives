using System.Net.Http.Headers;
using System.Security.Claims;
using System.Text;
using System.Text.Encodings.Web;
using Microsoft.AspNetCore.Authentication;
using Microsoft.Extensions.Options;

namespace Hesketh.MecatolArchives.API.Auth;

public class BasicAuthenticationHandler : AuthenticationHandler<AuthenticationSchemeOptions>
{
    private readonly IBasicAuthenticationService _authenticationService;

    public BasicAuthenticationHandler(
        IBasicAuthenticationService authenticationService,
        IOptionsMonitor<AuthenticationSchemeOptions> options,
        ILoggerFactory logger,
        UrlEncoder encoder) :
        base(options, logger, encoder)
    {
        _authenticationService = authenticationService;
    }

    protected override Task<AuthenticateResult> HandleAuthenticateAsync()
    {
        var authorizationHeader = Request.Headers.Authorization.ToString();
        if (string.IsNullOrEmpty(authorizationHeader))
            return Task.FromResult(AuthenticateResult.NoResult());

        if (!TryReadCredentials(authorizationHeader, out var username, out var password))
            return Task.FromResult(AuthenticateResult.Fail("Invalid Authorization Header"));

        if (!_authenticationService.Authenticate(username, password))
            return Task.FromResult(AuthenticateResult.Fail("Invalid Credentials"));

        var claims = new[] { new Claim("name", username), new Claim(ClaimTypes.Role, "Admin") };
        var identity = new ClaimsIdentity(claims, "Basic");
        var claimsPrincipal = new ClaimsPrincipal(identity);
        return Task.FromResult(
            AuthenticateResult.Success(new AuthenticationTicket(claimsPrincipal, Scheme.Name)));
    }

    // Only called when an endpoint requires authentication, so public endpoints are not affected
    protected override Task HandleChallengeAsync(AuthenticationProperties properties)
    {
        Response.StatusCode = StatusCodes.Status401Unauthorized;
        Response.Headers.WWWAuthenticate = "Basic realm=\"Mecatol Archives\", charset=\"UTF-8\"";
        return Task.CompletedTask;
    }

    private static bool TryReadCredentials(string authorizationHeader, out string username, out string password)
    {
        username = string.Empty;
        password = string.Empty;

        if (!AuthenticationHeaderValue.TryParse(authorizationHeader, out var header)
            || !"Basic".Equals(header.Scheme, StringComparison.OrdinalIgnoreCase)
            || string.IsNullOrEmpty(header.Parameter))
            return false;

        var buffer = new byte[header.Parameter.Length];
        if (!Convert.TryFromBase64String(header.Parameter, buffer, out var length))
            return false;

        // Only the first colon is a separator, any others are part of the password
        var credentials = Encoding.UTF8.GetString(buffer, 0, length);
        var separator = credentials.IndexOf(':');
        if (separator < 0)
            return false;

        username = credentials[..separator];
        password = credentials[(separator + 1)..];
        return true;
    }
}
