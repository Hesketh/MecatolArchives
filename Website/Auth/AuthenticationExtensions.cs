using Hesketh.MecatolArchives.API.Client.Auth;
using Microsoft.AspNetCore.Authentication;
using Microsoft.AspNetCore.Authentication.Cookies;
using Microsoft.AspNetCore.Authentication.OpenIdConnect;
using Microsoft.AspNetCore.Mvc;
using Microsoft.Identity.Web;

namespace Hesketh.MecatolArchives.Website.Auth;

public static class AuthenticationExtensions
{
    public const string LoginPath = "/auth/login";
    public const string LogoutPath = "/auth/logout";
    public const string LoginFailedPath = "/auth/failed";

    public static IServiceCollection AddEntraAuthentication(this IServiceCollection services,
        IConfiguration configuration)
    {
        var entra = configuration.GetEntraSection();

        services.AddAuthentication(OpenIdConnectDefaults.AuthenticationScheme)
            .AddMicrosoftIdentityWebApp(entra)
            .EnableTokenAcquisitionToCallDownstreamApi([configuration[EntraSettings.ApiScopeKey]!])
            .AddInMemoryTokenCaches();

        services.Configure<CookieAuthenticationOptions>(CookieAuthenticationDefaults.AuthenticationScheme, options =>
        {
            options.Cookie.SecurePolicy = CookieSecurePolicy.Always;
            options.Events.OnValidatePrincipal = LogoutWhenTokenUnavailable;
        });

        services.Configure<OpenIdConnectOptions>(OpenIdConnectDefaults.AuthenticationScheme, options =>
        {
            options.Events.OnRemoteFailure = context =>
            {
                context.HttpContext.RequestServices.GetRequiredService<ILoggerFactory>()
                    .CreateLogger(typeof(AuthenticationExtensions))
                    .LogWarning(context.Failure, "Login failed");
                context.Response.Redirect(context.Request.PathBase + LoginFailedPath);
                context.HandleResponse();
                return Task.CompletedTask;
            };
        });

        services.AddAuthorization();
        services.AddCascadingAuthenticationState();
        services.AddTransient<IAuthHeaderProvider, EntraAuthHeaderProvider>();

        return services;
    }

    public static void MapAuthenticationEndpoints(this IEndpointRouteBuilder endpoints)
    {
        endpoints.MapGet(LoginPath, (string? returnUrl) =>
            TypedResults.Challenge(GetProperties(returnUrl), [OpenIdConnectDefaults.AuthenticationScheme]));

        // Must be a form post so that it is covered by the antiforgery check
        endpoints.MapPost(LogoutPath, ([FromForm] string? returnUrl) =>
            TypedResults.SignOut(GetProperties(returnUrl),
                [CookieAuthenticationDefaults.AuthenticationScheme, OpenIdConnectDefaults.AuthenticationScheme]));
    }

    /// <summary>
    /// Only paths within this site are allowed, so that a link to the login page cannot
    /// be used to send people to another site afterwards.
    /// </summary>
    public static string GetLocalReturnUrl(string? returnUrl)
    {
        var isLocal = !string.IsNullOrEmpty(returnUrl)
                      && returnUrl[0] == '/'
                      && (returnUrl.Length == 1 || (returnUrl[1] != '/' && returnUrl[1] != '\\'))
                      && !returnUrl.Any(char.IsControl);
        return isLocal ? returnUrl! : "/";
    }

    private static AuthenticationProperties GetProperties(string? returnUrl)
    {
        return new AuthenticationProperties { RedirectUri = GetLocalReturnUrl(returnUrl) };
    }

    /// <summary>
    /// Tokens are held in memory, so after a restart the browser can still have a valid cookie when
    /// the server has no token. Ending the session shows the user as logged out, rather than leaving
    /// them apparently logged in with every change failing.
    /// </summary>
    private static async Task LogoutWhenTokenUnavailable(CookieValidatePrincipalContext context)
    {
        var services = context.HttpContext.RequestServices;
        try
        {
            await services.GetRequiredService<ITokenAcquisition>().GetAccessTokenForUserAsync(
                [services.GetRequiredService<IConfiguration>()[EntraSettings.ApiScopeKey]!],
                authenticationScheme: OpenIdConnectDefaults.AuthenticationScheme,
                user: context.Principal);
        }
        catch (MicrosoftIdentityWebChallengeUserException)
        {
            context.RejectPrincipal();
            await context.HttpContext.SignOutAsync(CookieAuthenticationDefaults.AuthenticationScheme);
        }
        catch (Exception exception)
        {
            // For example Microsoft being unreachable, the public pages should still work
            services.GetRequiredService<ILoggerFactory>()
                .CreateLogger(typeof(AuthenticationExtensions))
                .LogError(exception, "Could not get an API token for the current user");
        }
    }
}
