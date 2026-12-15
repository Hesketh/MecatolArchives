using System.Net;
using System.Text.Json;

namespace Hesketh.MecatolArchives.API.Client.Clients;

/// <summary>
/// The API refused or could not complete a request. The message is suitable for showing to the user.
/// </summary>
public sealed class ApiException(string message, HttpStatusCode statusCode)
    : HttpRequestException(message, null, statusCode)
{
    internal static async Task<ApiException> CreateAsync(HttpResponseMessage response)
    {
        var message = response.StatusCode switch
        {
            HttpStatusCode.Unauthorized => "Your login has expired, please log in again",
            HttpStatusCode.Forbidden => "Your account does not have admin access",
            _ => await ReadMessageAsync(response) ?? $"The server returned an error ({(int)response.StatusCode})"
        };

        return new ApiException(message, response.StatusCode);
    }

    private static async Task<string?> ReadMessageAsync(HttpResponseMessage response)
    {
        // Details of unexpected errors are not meant for users
        if ((int)response.StatusCode >= 500)
            return null;

        var content = await response.Content.ReadAsStringAsync();
        if (response.Content.Headers.ContentType?.MediaType == "text/plain")
            return string.IsNullOrWhiteSpace(content) ? null : content;

        try
        {
            using var problem = JsonDocument.Parse(content);
            if (problem.RootElement.TryGetProperty("errors", out var errors))
            {
                return string.Join(". ", errors.EnumerateObject()
                    .SelectMany(x => x.Value.EnumerateArray())
                    .Select(x => x.GetString()?.TrimEnd('.')));
            }

            return problem.RootElement.TryGetProperty("title", out var title) ? title.GetString() : null;
        }
        catch (Exception exception) when (exception is JsonException or InvalidOperationException)
        {
            return null;
        }
    }
}
