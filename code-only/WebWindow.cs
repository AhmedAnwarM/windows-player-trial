using System.Net;
using System.Text;
using Microsoft.UI.Windowing;
using Microsoft.UI.Xaml;
using Microsoft.UI.Xaml.Controls;
using Microsoft.UI.Xaml.Media;
using Microsoft.Web.WebView2.Core;
using Windows.UI;

namespace CodeOnly;

/// <summary>A window with a web page in its middle, served by this program itself.</summary>
internal sealed partial class WebWindow : Window
{
    public static readonly Color Around = Color.FromArgb(255, 90, 20, 90);

    private readonly HttpListener _server = new();
    private string _opening = "";
    private string _from = "";

    public WebWindow()
    {
        Title = "Web";
        Web = new WebView2 { Margin = new Thickness(60) };
        Before = new Button { Content = "Before it" };
        Root = new Grid { Background = new SolidColorBrush(Around), Children = { Before, Web } };
        Before.VerticalAlignment = VerticalAlignment.Top;
        Content = Root;
        Root.KeyDown += (_, key) => Said.Add($"key {key.Key}");
        Root.AddHandler(UIElement.KeyDownEvent, new Microsoft.UI.Xaml.Input.KeyEventHandler((_, key) => Said.Add($"any key {key.Key}")), true);
        _server.Prefixes.Add($"{Address}/");
        _server.Start();
        _ = ServeAsync();
    }

    public static string Address => "http://127.0.0.1:18652";

    public WebView2 Web { get; }

    public Button Before { get; }

    public Grid Root { get; }

    /// <summary>What happened, in order.</summary>
    public List<string> Said { get; } = [];

    /// <summary>The Referer each request came with.</summary>
    public List<string> Asked { get; } = [];

    public async Task OpenAsync(string folder)
    {
        var options = new CoreWebView2EnvironmentOptions { AdditionalBrowserArguments = "--autoplay-policy=no-user-gesture-required" };
        await Web.EnsureCoreWebView2Async(await CoreWebView2Environment.CreateWithOptionsAsync("", folder, options));
        var core = Web.CoreWebView2;
        Web.NavigationCompleted += (_, end) => Said.Add($"loaded {end.IsSuccess} {end.HttpStatusCode} {end.WebErrorStatus}");
        core.AddWebResourceRequestedFilter("*", CoreWebView2WebResourceContext.Document, CoreWebView2WebResourceRequestSourceKinds.Document);
        core.WebResourceRequested += (_, request) =>
        {
            if (request.Request.Uri == _opening) request.Request.Headers.SetHeader("Referer", _from);
        };
        // The window hears no key while the page has the keyboard.
        await core.AddScriptToExecuteOnDocumentCreatedAsync("addEventListener('keydown', key => { if (key.key === 'Escape') chrome.webview.postMessage('escape'); });");
        core.WebMessageReceived += (_, message) => Said.Add($"message {message.WebMessageAsJson}");
        core.NewWindowRequested += (_, link) =>
        {
            link.Handled = true;
            Said.Add($"new window {link.Uri} {link.IsUserInitiated}");
        };
        core.NavigationStarting += (_, link) =>
        {
            // The program's own request counts as the person's too.
            if (!link.IsUserInitiated || link.Uri == _opening) return;
            link.Cancel = true;
            Said.Add($"link {link.Uri}");
        };
        core.ContainsFullScreenElementChanged += (_, _) =>
        {
            Said.Add($"full screen {core.ContainsFullScreenElement}");
            Web.Margin = new Thickness(core.ContainsFullScreenElement ? 0 : 60);
            AppWindow.SetPresenter(core.ContainsFullScreenElement ? AppWindowPresenterKind.FullScreen : AppWindowPresenterKind.Default);
        };
        core.ProcessFailed += (_, end) => Said.Add($"process {end.ProcessFailedKind}");
    }

    /// <summary>Opens a page here, naming who asks.</summary>
    public void Go(string page) => Open($"{Address}/{page}", "http://a.made.up.app");

    /// <summary>A Referer given with the navigation itself never arrives; one set in the event for the request does.</summary>
    public void Open(string address, string from)
    {
        (_opening, _from) = (address, from);
        Web.CoreWebView2.Navigate(address);
    }

    public async Task<string> AskAsync(string script) => await Web.ExecuteScriptAsync(script);

    public void Stop() => _server.Close();

    private async Task ServeAsync()
    {
        while (_server.IsListening)
        {
            try
            {
                var asked = await _server.GetContextAsync();
                Asked.Add($"{asked.Request.Url?.AbsolutePath} {asked.Request.Headers["Referer"]}");
                asked.Response.StatusCode = asked.Request.Url?.AbsolutePath is "/good" ? 200 : 404;
                asked.Response.ContentType = "text/html";
                var page = Encoding.UTF8.GetBytes("""
                    <!doctype html><body style="margin:0;background:#1e90c8;font:24px sans-serif">
                    <a id="new" href="/elsewhere" target="_blank" style="position:absolute;left:0;top:0;width:200px;height:100px;background:#c83c3c">New window</a>
                    <a id="same" href="/elsewhere" style="position:absolute;left:220px;top:0;width:200px;height:100px;background:#3ca050">Same window</a>
                    <button id="full" onclick="document.body.requestFullscreen()" style="position:absolute;left:0;top:120px;width:200px;height:100px">Full screen</button>
                    <script>
                    window.keys = [];
                    document.addEventListener("keydown", key => keys.push(key.key));
                    window.sound = new AudioContext().state;
                    </script>
                    """);
                await asked.Response.OutputStream.WriteAsync(page);
                asked.Response.Close();
            }
            catch (Exception error) when (error is HttpListenerException or ObjectDisposedException)
            {
                return;
            }
        }
    }
}
