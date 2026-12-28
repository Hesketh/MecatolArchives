using System.Reflection;
using Android.Content;
using Android.Content.PM;
using Android.Graphics;
using Android.OS;
using Android.Views;
using Android.Webkit;

namespace Hesketh.MecatolArchives.AndroidTv;

/// <summary>
/// Shows the games in progress from the website, and the TV display of whichever is chosen. All of that is made by the
/// website, so this only needs an update when the app itself changes.
/// </summary>
[Activity(MainLauncher = true, Exported = true, LaunchMode = LaunchMode.SingleTask,
    Theme = "@android:style/Theme.Material.NoActionBar.Fullscreen",
    ConfigurationChanges = ConfigChanges.Orientation | ConfigChanges.ScreenSize | ConfigChanges.ScreenLayout
                           | ConfigChanges.SmallestScreenSize | ConfigChanges.Keyboard | ConfigChanges.KeyboardHidden
                           | ConfigChanges.Navigation | ConfigChanges.UiMode | ConfigChanges.Density)]
[IntentFilter([Intent.ActionMain], Categories = [Intent.CategoryLeanbackLauncher])]
public sealed class MainActivity : Activity
{
    private const string GamesPath = "/tv";
    private const long RetryMilliseconds = 10_000;

    private static readonly Uri Website = new(typeof(MainActivity).Assembly
        .GetCustomAttributes<AssemblyMetadataAttribute>().Single(x => x.Key == "WebsiteUrl").Value!);

    private readonly Handler _retry = new(Looper.MainLooper!);
    private WebView _web = null!;
    private TextView _message = null!;
    private bool _failed;
    private bool _stopped;

    protected override void OnCreate(Bundle? savedInstanceState)
    {
        base.OnCreate(savedInstanceState);

        _web = new WebView(this) { Focusable = true, FocusableInTouchMode = true };
        _web.SetBackgroundColor(Color.Black);
        _web.SetWebViewClient(new Client(this));
        var settings = _web.Settings;
        settings.JavaScriptEnabled = true;
        settings.DomStorageEnabled = true;
        // Nobody touches the remote during a game, so sounds have to play without that
        settings.MediaPlaybackRequiresUserGesture = false;
        settings.UseWideViewPort = true;
        // The TV display sizes everything by the screen, starting from a smaller size than is normally allowed
        settings.MinimumFontSize = 1;
        settings.MinimumLogicalFontSize = 1;
        settings.TextZoom = 100;

        _message = new TextView(this) { Gravity = GravityFlags.Center, TextSize = 24, Visibility = ViewStates.Gone };
        _message.SetTextColor(Color.White);
        _message.SetBackgroundColor(Color.Black);

        var root = new FrameLayout(this);
        root.AddView(_web);
        root.AddView(_message);
        SetContentView(root);

        _web.LoadUrl(new Uri(Website, GamesPath).AbsoluteUri);
        _web.RequestFocus();
    }

    protected override void OnStart()
    {
        base.OnStart();
        if (!_stopped) return;

        // The website forgets about pages that have not been in touch for a while, such as when the TV was off
        _stopped = false;
        _web.OnResume();
        Reload();
    }

    protected override void OnStop()
    {
        _stopped = true;
        _retry.RemoveCallbacksAndMessages(null);
        _web.OnPause();
        base.OnStop();
    }

    protected override void OnDestroy()
    {
        _retry.RemoveCallbacksAndMessages(null);
        (_web.Parent as ViewGroup)?.RemoveView(_web);
        _web.Destroy();
        base.OnDestroy();
    }

    public override bool DispatchKeyEvent(KeyEvent? e)
    {
        switch (e?.KeyCode)
        {
            case Keycode.Back or Keycode.ButtonB:
                if (e.Action == KeyEventActions.Up && !e.IsCanceled) GoBack();
                return true;
            // Pages only know the middle of a remote and the buttons of a gamepad as the enter key
            case Keycode.DpadCenter or Keycode.ButtonA:
                return base.DispatchKeyEvent(new KeyEvent(e.DownTime, e.EventTime, e.Action, Keycode.Enter, e.RepeatCount));
            default:
                return base.DispatchKeyEvent(e);
        }
    }

    /// <summary>
    /// From a game to the list, and from the list out of the app
    /// </summary>
    private void GoBack()
    {
        if (_failed || IsGames(_web.Url)) Finish();
        else if (_web.CanGoBack()) _web.GoBack();
        else _web.LoadUrl(new Uri(Website, GamesPath).AbsoluteUri);
    }

    private static bool IsGames(string? url)
    {
        return Uri.TryCreate(url, UriKind.Absolute, out var uri) && uri.AbsolutePath.TrimEnd('/') == GamesPath;
    }

    private void Reload()
    {
        _failed = false;
        _web.Reload();
    }

    private void ShowProblem(string problem)
    {
        _failed = true;
        _message.Text = $"{problem}\n\nTrying again";
        _message.Visibility = ViewStates.Visible;
        _retry.RemoveCallbacksAndMessages(null);
        if (!_stopped) _retry.PostDelayed(Reload, RetryMilliseconds);
    }

    private sealed class Client(MainActivity activity) : WebViewClient
    {
        // Nothing else could be left again with a remote
        public override bool ShouldOverrideUrlLoading(WebView? view, IWebResourceRequest? request)
        {
            return request?.Url?.Host != Website.Host;
        }

        // Also called when the website changes the page by itself, without loading another one
        public override void DoUpdateVisitedHistory(WebView? view, string? url, bool isReload)
        {
            base.DoUpdateVisitedHistory(view, url, isReload);
            // Nobody touches the remote during a game, but the list does not need to stay on
            if (view != null) view.KeepScreenOn = !IsGames(url);
        }

        public override void OnPageFinished(WebView? view, string? url)
        {
            base.OnPageFinished(view, url);
            // Also called after a problem
            if (!activity._failed) activity._message.Visibility = ViewStates.Gone;
        }

        public override void OnReceivedError(WebView? view, IWebResourceRequest? request, WebResourceError? error)
        {
            if (request?.IsForMainFrame == true) activity.ShowProblem($"{Website.Host} could not be reached");
        }

        public override void OnReceivedHttpError(WebView? view, IWebResourceRequest? request, WebResourceResponse? errorResponse)
        {
            if (request?.IsForMainFrame == true)
                activity.ShowProblem($"{Website.Host} is not working at the moment ({errorResponse?.StatusCode})");
        }

        // Android stops the page when there is too little memory, and would otherwise stop the app as well
        public override bool OnRenderProcessGone(WebView? view, RenderProcessGoneDetail? detail)
        {
            activity.Recreate();
            return true;
        }
    }
}
