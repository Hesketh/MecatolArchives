using Microsoft.Identity.Web;
using MudBlazor;

namespace Hesketh.MecatolArchives.Website.Helpers;

public static class SnackbarExtensions
{
    /// <summary>
    /// Runs an action that calls the API and tells the user if it fails, as an unhandled exception would
    /// disconnect them from the page
    /// </summary>
    /// <returns>True if the action succeeded</returns>
    public static async Task<bool> TryAsync(this ISnackbar snackbar, Func<Task> action, string failureMessage)
    {
        try
        {
            await action();
            return true;
        }
        catch (API.Client.Clients.ApiException exception)
        {
            snackbar.Add($"{failureMessage}. {exception.Message}", Severity.Error);
        }
        catch (MicrosoftIdentityWebChallengeUserException)
        {
            snackbar.Add($"{failureMessage}. Your login has expired, please log in again", Severity.Error);
        }
        catch (Exception exception) when (exception is HttpRequestException or TaskCanceledException)
        {
            snackbar.Add($"{failureMessage}. The server could not be reached", Severity.Error);
        }

        return false;
    }
}
