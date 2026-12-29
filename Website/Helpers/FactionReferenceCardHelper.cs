using System.Security.Cryptography;
using Hesketh.MecatolArchives.API.Client.Clients;
using Microsoft.Net.Http.Headers;

namespace Hesketh.MecatolArchives.Website.Helpers;

public static class FactionReferenceCardHelper
{
    public static string GetFactionReferenceCard(Guid factionIdentifier)
    {
        return $"factions/{factionIdentifier}/reference-card";
    }

    /// <summary>
    /// Passes on the reference cards from the API, as browsers may not be able to reach it themselves
    /// </summary>
    public static void MapFactionReferenceCards(this IEndpointRouteBuilder endpoints)
    {
        endpoints.MapGet("factions/{identifier:guid}/reference-card", async (Guid identifier, FactionClient client,
            HttpContext context) =>
        {
            // Browsers keep the card but check that it has not been replaced
            context.Response.Headers.CacheControl = "no-cache";
            context.Response.Headers.XContentTypeOptions = "nosniff";

            var card = await client.GetReferenceCardAsync(identifier, context.RequestAborted);
            if (card == null) return Results.NotFound();

            var hash = Convert.ToHexString(SHA256.HashData(card.Content));
            return Results.File(card.Content, card.ContentType, entityTag: new EntityTagHeaderValue($"\"{hash}\""));
        });
    }
}
