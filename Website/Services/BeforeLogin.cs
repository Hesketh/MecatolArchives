namespace Hesketh.MecatolArchives.Website.Services;

/// <summary>
/// Logging in loads the site again, which loses anything that has not been saved. Pages with such work register
/// here to put it aside first.
/// </summary>
public sealed class BeforeLogin(ILogger<BeforeLogin> logger)
{
    private readonly List<Func<Task>> _actions = [];

    public void Add(Func<Task> action)
    {
        _actions.Add(action);
    }

    public void Remove(Func<Task> action)
    {
        _actions.Remove(action);
    }

    public async Task RunAsync()
    {
        foreach (var action in _actions.ToList())
        {
            try
            {
                await action();
            }
            catch (Exception exception)
            {
                // Logging in is still wanted
                logger.LogWarning(exception, "Could not put work aside before logging in");
            }
        }
    }
}
