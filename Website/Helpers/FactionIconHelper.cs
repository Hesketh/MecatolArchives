using System.Security.Cryptography;
using Hesketh.MecatolArchives.API.Client.Clients;
using Microsoft.Net.Http.Headers;

namespace Hesketh.MecatolArchives.Website.Helpers;

public static class FactionIconHelper
{
    private const string UnknownIcon = "factions/Unknown.png";

    public static string GetFactionIcon(Guid? factionIdentifier)
    {
        return factionIdentifier == null ? UnknownIcon : $"factions/{factionIdentifier}/icon";
    }

    /// <summary>
    /// Passes on the icons from the API, as browsers may not be able to reach it themselves
    /// </summary>
    public static void MapFactionIcons(this IEndpointRouteBuilder endpoints)
    {
        endpoints.MapGet("factions/{identifier:guid}/icon", async (Guid identifier, FactionClient client,
            IWebHostEnvironment environment, HttpContext context) =>
        {
            // Browsers keep the icon but check that it has not been replaced
            context.Response.Headers.CacheControl = "no-cache";
            context.Response.Headers.XContentTypeOptions = "nosniff";

            var icon = await client.GetIconAsync(identifier, context.RequestAborted);
            if (icon == null)
                return Results.File(environment.WebRootFileProvider.GetFileInfo(UnknownIcon).PhysicalPath!, "image/png");

            var hash = Convert.ToHexString(SHA256.HashData(icon.Content));
            return Results.File(icon.Content, icon.ContentType, entityTag: new EntityTagHeaderValue($"\"{hash}\""));
        });
    }
}
