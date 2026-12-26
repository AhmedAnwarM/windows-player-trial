using Microsoft.UI.Xaml;
using Microsoft.Web.WebView2.Core;
using PlayerTrial.Trial;

namespace CodeOnly;

/// <summary>A web page inside the window: its request's own header, links that leave it, full screen, sound, and who hears Escape.</summary>
internal static partial class Steps
{
    private const byte F11 = 0x7A;

    private static async Task WebAsync(Report report)
    {
        try
        {
            report.Note("the web view's version", CoreWebView2Environment.GetAvailableBrowserVersionString());
        }
        catch (Exception error)
        {
            report.Note("no web view here", $"{error.GetType().Name} {error.HResult:X8}");
            return;
        }
        var window = new WebWindow();
        window.AppWindow.MoveAndResize(Area);
        window.Activate();
        Screen.SetForegroundWindow(WinRT.Interop.WindowNative.GetWindowHandle(window));
        await Task.Delay(800);
        var folder = report.PathOf("../web");
        var watch = System.Diagnostics.Stopwatch.StartNew();
        await window.OpenAsync(Path.GetFullPath(folder));
        report.Check("its files are where they were asked to be", Directory.Exists(folder), $"{watch.ElapsedMilliseconds} ms to start");
        window.Go("good");
        await SaidAsync(window, "loaded");
        await Task.Delay(500);
        await PictureAsync(report, "50-web.png");
        report.Check("a page", window.Said.Contains("loaded True 200 Unknown"), string.Join(", ", window.Said));
        report.Check("asked with its own Referer", window.Asked.Any(asked => asked.StartsWith("/good http://a.made.up.app", StringComparison.Ordinal)), string.Join(", ", window.Asked));
        await NamesAsync(window, report);
        report.Check("sound without a click", await window.AskAsync("window.sound") == "\"running\"", await window.AskAsync("window.sound"));

        var (x, y) = Middle(window, window.Web);
        var (left, top) = (x - Scaled(window, window.Web.ActualWidth / 2), y - Scaled(window, window.Web.ActualHeight / 2));
        window.Said.Clear();
        await Screen.ClickAsync(left + 60, top + 50);
        await Task.Delay(600);
        report.Check("a link to a new window", window.Said.Any(said => said.StartsWith("new window", StringComparison.Ordinal)), string.Join(", ", window.Said));
        window.Said.Clear();
        await Screen.ClickAsync(left + Scaled(window, 300), top + 50);
        await Task.Delay(600);
        report.Check("a link in the page", window.Said.Contains($"link {WebWindow.Address}/elsewhere") && !window.Asked.Any(asked => asked.StartsWith("/elsewhere", StringComparison.Ordinal)), $"{string.Join(", ", window.Said)}; asked {string.Join(", ", window.Asked)}");

        window.Said.Clear();
        report.Note("the keyboard is on", On(window));
        await PressAsync(Escape);
        await PressAsync(F11);
        await Task.Delay(400);
        report.Note("Escape and F11 in the page", $"the window: {string.Join(", ", window.Said)}; the page: {await window.AskAsync("window.keys")}");

        window.Said.Clear();
        await Screen.ClickAsync(left + 60, top + Scaled(window, 170));
        await Task.Delay(1500);
        await PictureAsync(report, "51-web-full.png");
        report.Check("full screen", window.Said.Contains("full screen True") && window.AppWindow.Presenter.Kind == Microsoft.UI.Windowing.AppWindowPresenterKind.FullScreen, $"{string.Join(", ", window.Said)}; the page is {window.Web.ActualWidth:0} by {window.Web.ActualHeight:0}");
        await PressAsync(Escape);
        await Task.Delay(1200);
        report.Check("Escape leaves it", window.Said.Contains("full screen False"), string.Join(", ", window.Said));
        await PictureAsync(report, "52-web-after.png");

        window.Said.Clear();
        window.Before.Focus(FocusState.Keyboard);
        await PressAsync(Escape);
        await Task.Delay(300);
        report.Note("Escape outside the page", string.Join(", ", window.Said));
        await PressAsync(0x09);
        await Task.Delay(300);
        report.Note("Tab from the button", $"{On(window)}, in the page {await window.AskAsync("document.activeElement.id")}");

        window.Said.Clear();
        window.Go("missing");
        await SaidAsync(window, "loaded");
        report.Check("a page that isn't there", window.Said.Any(said => said.StartsWith("loaded", StringComparison.Ordinal) && said.Contains("404")), string.Join(", ", window.Said));
        window.Stop();
        window.Said.Clear();
        window.Go("good");
        await SaidAsync(window, "loaded");
        report.Check("a server that doesn't answer", window.Said.Any(said => said.StartsWith("loaded False", StringComparison.Ordinal)), string.Join(", ", window.Said));
        await VideoAsync(window, report);
        window.Web.Close();
        await Task.Delay(300);
        window.Close();
    }

    /// <summary>Who the page is told is asking, for a safe address and through the other way to say it.</summary>
    private static async Task NamesAsync(WebWindow window, Report report)
    {
        window.Asked.Clear();
        window.Said.Clear();
        window.Go("good", "https://a.made.up.app");
        await SaidAsync(window, "loaded");
        report.Note("named with https, to a page without", $"{string.Join(", ", window.Asked)}; the page says {await window.AskAsync("document.referrer")}");
        window.Asked.Clear();
        window.Said.Clear();
        window.OpenNamed($"{WebWindow.Address}/good?named", "http://a.made.up.app");
        await SaidAsync(window, "loaded");
        report.Note("named through the event", $"{string.Join(", ", window.Asked)}; the page says {await window.AskAsync("document.referrer")}");
    }

    /// <summary>YouTube's own example video in its own player.</summary>
    private static async Task VideoAsync(WebWindow window, Report report)
    {
        window.Said.Clear();
        window.Open("https://www.youtube-nocookie.com/embed/M7lc1UVf-VE?autoplay=1&playsinline=1&rel=0", "https://a.made.up.app");
        await SaidAsync(window, "loaded");
        await Task.Delay(6000);
        await PictureAsync(report, "53-video.png");
        report.Note("a video", $"{string.Join(", ", window.Said)}; named {await window.AskAsync("document.referrer")}; it says {await window.AskAsync("(document.querySelector('.ytp-error')?.innerText ?? 'no error') + ', at ' + document.querySelector('video')?.currentTime + ', paused ' + document.querySelector('video')?.paused")}");
    }

    private static async Task SaidAsync(WebWindow window, string word)
    {
        for (var wait = 0; wait < 100 && !window.Said.Any(said => said.StartsWith(word, StringComparison.Ordinal)); wait++) await Task.Delay(100);
    }
}
