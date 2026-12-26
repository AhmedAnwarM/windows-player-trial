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
    public static void Main()
    {
        WinRT.ComWrappersSupport.InitializeComWrappers();
        Application.Start(start =>
        {
            SynchronizationContext.SetSynchronizationContext(new DispatcherQueueSynchronizationContext(DispatcherQueue.GetForCurrentThread()));
            _ = new App();
        });
    }
}

/// <summary>An app without markup files. WinUI asks it about its controls' types, which the markup compiler would have answered.</summary>
public sealed partial class App : Application, IXamlMetadataProvider
{
    private readonly XamlControlsXamlMetaDataProvider _controls = new();
    private MainWindow? _window;

    public IXamlType GetXamlType(Type type) => _controls.GetXamlType(type);

    public IXamlType GetXamlType(string fullName) => _controls.GetXamlType(fullName);

    public XmlnsDefinition[] GetXmlnsDefinitions() => _controls.GetXmlnsDefinitions();

    protected override void OnLaunched(LaunchActivatedEventArgs args)
    {
        var words = Environment.GetCommandLineArgs();
        var report = words is [_, "--trial", var folder, ..] ? new Report(folder) : null;
        report?.Note("window code reached", $"{Report.SinceStart:0} ms after the start");
        UnhandledException += (_, crash) => report?.Fail("unhandled error", $"{crash.Message} {crash.Exception}");
        Resources.MergedDictionaries.Add(new XamlControlsResources());
        Resources.MergedDictionaries.Add(Look.Colours());
        SidebarWindow.Paint(Resources);
        _window = new MainWindow();
        _window.Activate();
        if (report is not null) _ = Steps.RunAsync(_window, report);
    }
}
