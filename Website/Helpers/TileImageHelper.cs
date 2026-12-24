using System.Security.Cryptography;
using Hesketh.MecatolArchives.API.Client.Clients;
using Microsoft.Net.Http.Headers;

namespace Hesketh.MecatolArchives.Website.Helpers;

public static class TileImageHelper
{
    public static string GetTileImage(string number)
    {
        return $"tiles/{Uri.EscapeDataString(number)}/image";
    }

    /// <summary>
    /// Passes on the tiles from the API, as browsers may not be able to reach it themselves
    /// </summary>
    public static void MapTileImages(this IEndpointRouteBuilder endpoints)
    {
        endpoints.MapGet("tiles/{number}/image", async (string number, TileClient client, HttpContext context) =>
        {
            context.Response.Headers.XContentTypeOptions = "nosniff";

            var image = await client.GetImageAsync(number, context.RequestAborted);
            if (image == null)
                return Results.NotFound();

            // Tiles rarely change, so browsers show the copy that they have and check for a newer one in the background.
            // Set only now, so that a tile not yet uploaded is not remembered as missing.
            context.Response.Headers.CacheControl = "public, max-age=3600, stale-while-revalidate=604800";

            var hash = Convert.ToHexString(SHA256.HashData(image.Content));
            return Results.File(image.Content, image.ContentType, entityTag: new EntityTagHeaderValue($"\"{hash}\""));
        });
    }
}
