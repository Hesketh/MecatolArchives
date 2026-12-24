using System.Net;
using Hesketh.MecatolArchives.API.Client.Clients;
using Microsoft.AspNetCore.Components.Authorization;
using Microsoft.Identity.Web;

namespace Hesketh.MecatolArchives.Website.Helpers;

public static class PlayImageHelper
{
    public static string GetPlayImage(Guid playIdentifier, Guid identifier)
    {
        return $"games/{playIdentifier}/images/{identifier}";
    }

    /// <summary>
    /// Passes on the pictures from the API, using the token of the logged in user so that the API decides
    /// who can see them
    /// </summary>
    public static void MapPlayImages(this IEndpointRouteBuilder endpoints)
    {
        endpoints.MapGet("games/{playIdentifier:guid}/images/{identifier:guid}", async (Guid playIdentifier,
            Guid identifier, HttpContext context, IServiceProvider services) =>
        {
            // Not to be kept, so they cannot be seen on a shared computer after logging out
            context.Response.Headers.CacheControl = "private, no-store";
            context.Response.Headers.XContentTypeOptions = "nosniff";

            // Outside of a page, the user has to be given to the client's header provider
            var authentication = services.GetRequiredService<AuthenticationStateProvider>();
            ((IHostEnvironmentAuthenticationStateProvider)authentication).SetAuthenticationState(
                Task.FromResult(new AuthenticationState(context.User)));

            try
            {
                var (content, contentType) = await services.GetRequiredService<PlayImageClient>()
                    .GetContentAsync(playIdentifier, identifier, context.RequestAborted);
                return Results.File(content, contentType);
            }
            catch (ApiException exception) when (exception.StatusCode is HttpStatusCode.Unauthorized
                                                     or HttpStatusCode.Forbidden or HttpStatusCode.NotFound)
            {
                return Results.StatusCode((int)exception.StatusCode);
            }
            catch (MicrosoftIdentityWebChallengeUserException)
            {
                return Results.StatusCode(StatusCodes.Status401Unauthorized);
            }
        }).RequireAuthorization();
    }
}
