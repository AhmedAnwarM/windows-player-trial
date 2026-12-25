using Microsoft.UI.Windowing;
using Microsoft.UI.Xaml;
using Microsoft.UI.Xaml.Controls;
using Microsoft.UI.Xaml.Input;
using PlayerTrial.Player;
using PlayerTrial.Trial;
using Windows.System;

namespace PlayerTrial;

public sealed partial class MainWindow : Window
{
    private readonly Report? report;
    private Mpv? player;
    private PanelPicture? picture;

    internal MainWindow(Report? report)
    {
        this.report = report;
        InitializeComponent();
        ExtendsContentIntoTitleBar = true;
        Picture.Loaded += OnLoaded;
    }

    internal Mpv Player => player!;

    internal SwapChainPanel PicturePanel => Picture;

    internal Button Pause => PauseButton;

    internal Button FullScreen => FullScreenButton;

    internal Border ControlBar => Controls;

    /// <summary>The picture's size in the screen's own pixels.</summary>
    internal (int Width, int Height) PictureSize => (
        Math.Max(1, (int)Math.Round(Picture.ActualWidth * Picture.CompositionScaleX)),
        Math.Max(1, (int)Math.Round(Picture.ActualHeight * Picture.CompositionScaleY)));

    internal void ToggleFullScreen() =>
        AppWindow.SetPresenter(AppWindow.Presenter.Kind == AppWindowPresenterKind.FullScreen
            ? AppWindowPresenterKind.Default
            : AppWindowPresenterKind.FullScreen);

    /// <summary>Lets go of the picture before mpv closes: the panel must not draw a picture that is gone.</summary>
    internal async Task StopAsync()
    {
        picture?.Detach();
        await Player.QuitAsync();
    }

    private async void OnLoaded(object sender, RoutedEventArgs args)
    {
        try
        {
            await StartAsync();
        }
        catch (Exception problem) when (report is not null)
        {
            report.Fail("the player did not start", problem.ToString());
            Close();
        }
    }

    private async Task StartAsync()
    {
        report?.Note("window on screen", $"{Report.SinceStart:0} ms after the start");
        picture = new PanelPicture(Picture);
        // Read here: a control answers only on the window's thread.
        var size = PictureSize;
        player = await Task.Run(() => new Mpv(size, report is null ? null : report.MpvLog));
        report?.Note("mpv ready", $"{Report.SinceStart:0} ms after the start");
        var queue = DispatcherQueue;
        player.Changed += (name, value) => queue.TryEnqueue(() => OnChanged(name, value));
        player.Observe();
        if (report is not null) await new Steps(this, report).RunAsync();
    }

    private void OnChanged(string name, string? value)
    {
        switch (name)
        {
            case "display-swapchain":
                picture!.Attach(value is null ? 0 : nint.Parse(value));
                break;
            case "pause":
                PauseIcon.Symbol = value == "yes" ? Symbol.Play : Symbol.Pause;
                break;
            case "time-pos":
                if (double.TryParse(value, System.Globalization.CultureInfo.InvariantCulture, out var seconds)) Timeline.Value = seconds;
                break;
            case "hwdec-current":
                Status.Text = $"decoder: {value ?? "none"}";
                break;
        }
    }

    private void OnPictureSizeChanged(object sender, SizeChangedEventArgs args) => player?.Resize(PictureSize);

    private void OnScaleChanged(SwapChainPanel sender, object args)
    {
        picture?.Rescale();
        player?.Resize(PictureSize);
    }

    private void OnPause(object sender, RoutedEventArgs args) => Player.Command("cycle", "pause");

    private void OnForward(object sender, RoutedEventArgs args) => Player.Command("seek", "10");

    private void OnFullScreen(object sender, RoutedEventArgs args) => ToggleFullScreen();

    private void OnKeyDown(object sender, KeyRoutedEventArgs args)
    {
        args.Handled = true;
        switch (args.Key)
        {
            case VirtualKey.K: Player.Command("cycle", "pause"); break;
            case VirtualKey.L: Player.Command("seek", "10"); break;
            case VirtualKey.F: ToggleFullScreen(); break;
            default: args.Handled = false; break;
        }
    }
}
