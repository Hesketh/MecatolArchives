using System.Security.Cryptography;
using Hesketh.MecatolArchives.API.Client.Clients;
using Microsoft.Net.Http.Headers;

namespace Hesketh.MecatolArchives.Website.Helpers;

public static class StrategyCardCueHelper
{
    public static string GetCue(int card)
    {
        return $"strategy-cards/{card}/cue";
    }

    /// <summary>
    /// Passes on the audio cues from the API, as browsers may not be able to reach it themselves
    /// </summary>
    public static void MapStrategyCardCues(this IEndpointRouteBuilder endpoints)
    {
        endpoints.MapGet("strategy-cards/{card:int}/cue", async (int card, StrategyCardClient client, HttpContext context) =>
        {
            // Browsers keep the cue but check that it has not been replaced
            context.Response.Headers.CacheControl = "no-cache";
            context.Response.Headers.XContentTypeOptions = "nosniff";

            var cue = await client.GetCueAsync(card, context.RequestAborted);
            if (cue == null)
                return Results.NotFound();

            var hash = Convert.ToHexString(SHA256.HashData(cue.Content));
            // Safari only plays audio that it can ask for in parts
            return Results.File(cue.Content, cue.ContentType, enableRangeProcessing: true,
                entityTag: new EntityTagHeaderValue($"\"{hash}\""));
        });
    }
}
