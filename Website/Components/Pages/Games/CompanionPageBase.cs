using System.Net;
using Hesketh.MecatolArchives.API.Client.Clients;
using Hesketh.MecatolArchives.API.Data;
using Hesketh.MecatolArchives.Website.Helpers;
using Microsoft.AspNetCore.Components;
using MudBlazor;

namespace Hesketh.MecatolArchives.Website.Components.Pages.Games;

/// <summary>
/// A page that follows a game as it is played, and from which it can be changed
/// </summary>
public abstract class CompanionPageBase : ComponentBase, IDisposable
{
    private static readonly TimeSpan CheckInterval = TimeSpan.FromSeconds(2);

    private readonly CancellationTokenSource _closed = new();

    [Parameter] public Guid Link { get; set; }

    [Inject] protected CompanionClient CompanionClient { get; set; } = null!;
    [Inject] protected ISnackbar Snackbar { get; set; } = null!;

    protected Companion? Companion { get; private set; }
    protected CompanionState? State { get; private set; }
    protected CompanionTimes? Times { get; private set; }
    protected bool NotFound { get; private set; }
    protected bool Busy { get; private set; }
    protected Task Loading { get; private set; } = Task.CompletedTask;

    protected bool InProgress => Companion?.Status == PlayStatus.InProgress;

    public virtual void Dispose()
    {
        _closed.Cancel();
        _closed.Dispose();
        GC.SuppressFinalize(this);
    }

    protected override async Task OnInitializedAsync()
    {
        Loading = Snackbar.TryAsync(LoadAsync, "Could not load the game");
        await Loading;
    }

    /// <summary>
    /// Shows what others record soon after they do, for as long as the page is open
    /// </summary>
    protected async Task WatchAsync()
    {
        using var timer = new PeriodicTimer(CheckInterval);
        try
        {
            while (await timer.WaitForNextTickAsync(_closed.Token))
            {
                try
                {
                    if (Busy || NotFound || await CompanionClient.GetRevisionAsync(Link) == Companion?.Revision) continue;
                    await LoadAsync();
                }
                catch (ApiException exception) when (exception.StatusCode == HttpStatusCode.NotFound)
                {
                    NotFound = true;
                }
                catch (Exception exception) when (exception is ApiException or HttpRequestException or TaskCanceledException)
                {
                    // Tried again before long
                    continue;
                }

                StateHasChanged();
            }
        }
        catch (OperationCanceledException)
        {
            // The page has been closed
        }
    }

    protected async Task LoadAsync()
    {
        try
        {
            Show(await CompanionClient.GetAsync(Link));
        }
        catch (ApiException exception) when (exception.StatusCode == HttpStatusCode.NotFound)
        {
            NotFound = true;
        }
    }

    /// <param name="next">What to record, which is numbered here</param>
    protected async Task Act(CompanionEvent next)
    {
        // A second press can arrive before the buttons are disabled
        if (Busy || Companion == null) return;

        next = next with { Number = Companion.Events.Count + 1 };
        await ChangeAsync(async () => Show(await CompanionClient.AddAsync(Link, next)), "Could not record that");
    }

    protected async Task Undo()
    {
        if (Busy || Companion?.FindLastToUndo() is not { } last) return;

        await ChangeAsync(() => CompanionClient.UndoAsync(Link, last.Number), "Could not undo that");
    }

    private async Task ChangeAsync(Func<Task> action, string failureMessage)
    {
        Busy = true;
        StateHasChanged();
        await Snackbar.TryAsync(action, failureMessage);
        // Also after a failure, as that is most likely from somebody else having changed it
        await Snackbar.TryAsync(LoadAsync, "Could not refresh the game");
        Busy = false;
        StateHasChanged();
    }

    private void Show(Companion companion)
    {
        // An answer that was slow to arrive must not undo a later one
        if (companion.Revision < Companion?.Revision) return;

        Companion = companion;
        State = companion.Replay();
        Times = companion.MeasureTimes();
    }
}
