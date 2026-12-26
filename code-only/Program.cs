using System.Runtime.InteropServices;
using Microsoft.UI.Dispatching;
using Microsoft.UI.Xaml;
using Microsoft.UI.Xaml.Controls;
using Microsoft.UI.Xaml.Markup;
using Microsoft.UI.Xaml.XamlTypeInfo;
using PlayerTrial.Trial;

namespace CodeOnly;

public static class Program
{
    [STAThread]
    public static int Main(string[] words)
    {
        if (words is ["--second"]) return Steps.Second();
        WinRT.ComWrappersSupport.InitializeComWrappers();
        Application.Start(start =>
        {
            SynchronizationContext.SetSynchronizationContext(new DispatcherQueueSynchronizationContext(DispatcherQueue.GetForCurrentThread()));
            _ = new App();
        });
        return Environment.ExitCode;
    }
}

/// <summary>An app without markup files. WinUI asks it about its controls' types, which the markup compiler would have answered.</summary>
public sealed partial class App : Application, IXamlMetadataProvider
{
    private readonly XamlControlsXamlMetaDataProvider _controls = new();
    private MainWindow? _window;

    private const uint ByName = 8;

    public static string Taken { get; private set; } = "";

    public static string Spoken { get; private set; } = "";

    public IXamlType GetXamlType(Type type) => _controls.GetXamlType(type);

    public IXamlType GetXamlType(string fullName) => _controls.GetXamlType(fullName);

    public XmlnsDefinition[] GetXmlnsDefinitions() => _controls.GetXmlnsDefinitions();

    [LibraryImport("kernel32", StringMarshalling = StringMarshalling.Utf16, SetLastError = true)]
    private static partial int SetProcessPreferredUILanguages(uint flags, string languages, out uint count);

    protected override void OnLaunched(LaunchActivatedEventArgs args)
    {
        var words = Environment.GetCommandLineArgs();
        var report = words is [_, "--trial", var folder, ..] ? new Report(folder) : null;
        report?.Note("window code reached", $"{Report.SinceStart:0} ms after the start");
        UnhandledException += (_, crash) => report?.Fail("unhandled error", $"{crash.Message} {crash.Exception}");
        try
        {
            // Before any control exists. Windows speaks English here.
            if (Environment.GetEnvironmentVariable("ONLY") == "life")
            {
                Microsoft.Windows.Globalization.ApplicationLanguages.PrimaryLanguageOverride = "ar";
                // The older controls take their words from the program's own languages instead.
                Taken = SetProcessPreferredUILanguages(ByName, "ar-SA\0\0", out var count) != 0 ? $"{count} taken" : $"error {Marshal.GetLastPInvokeError()}";
            }
            Spoken = Microsoft.Windows.Globalization.ApplicationLanguages.PrimaryLanguageOverride;
        }
        catch (Exception error)
        {
            Spoken = $"{error.GetType().Name} {error.HResult:X8}";
        }
        Resources.MergedDictionaries.Add(new XamlControlsResources());
        Resources.MergedDictionaries.Add(Look.Colours());
        _window = new MainWindow();
        _window.Activate();
        if (report is not null) _ = Steps.RunAsync(_window, report);
    }
}
