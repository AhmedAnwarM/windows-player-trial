using Microsoft.UI.Xaml;
using PlayerTrial.Trial;

namespace PlayerTrial;

public partial class App : Application
{
    private MainWindow? window;

    public App() => InitializeComponent();

    /// <summary><c>PlayerTrial.exe</c> opens a player; <c>PlayerTrial.exe --trial folder</c> runs the trial and writes its report there.</summary>
    protected override void OnLaunched(LaunchActivatedEventArgs args)
    {
        var words = Environment.GetCommandLineArgs();
        var report = words is [_, "--trial", var folder, ..] ? new Report(folder) : null;
        report?.Note("window code reached", $"{Report.SinceStart:0} ms after the start");
        UnhandledException += (_, crash) => report?.Fail("unhandled error", $"{crash.Message} {crash.Exception}");
        DebugSettings.XamlResourceReferenceFailed += (_, missing) => report?.Fail("a missing resource", missing.Message);
        window = new MainWindow(report);
        window.Activate();
    }
}
