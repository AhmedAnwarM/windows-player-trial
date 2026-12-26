using System.Runtime.CompilerServices;
using System.Runtime.InteropServices;
using Microsoft.UI.Windowing;
using Microsoft.UI.Xaml;
using Microsoft.UI.Xaml.Automation;
using Microsoft.UI.Xaml.Controls;
using Microsoft.UI.Xaml.Media;
using PlayerTrial.Trial;
using WinRT;

namespace CodeOnly;

/// <summary>Whether a window hears that it is minimised, that Windows shuts down, and in which language the controls speak.</summary>
internal static partial class Steps
{
    private const uint AsksToEnd = 0x11, Ends = 0x16;

    private static readonly List<string> Heard = [];

    private static async Task LifeAsync(Report report)
    {
        var toggle = new ToggleSwitch { IsOn = true };
        var bar = new TitleBar { Title = "Life", IsBackButtonVisible = true, IsPaneToggleButtonVisible = true };
        var password = new PasswordBox { PasswordRevealMode = PasswordRevealMode.Peek };
        var number = new NumberBox { SpinButtonPlacementMode = NumberBoxSpinButtonPlacementMode.Inline };
        var root = new StackPanel { Children = { bar, toggle, password, number } };
        var window = new Window { Content = root, ExtendsContentIntoTitleBar = true };
        window.SetTitleBar(bar);
        window.VisibilityChanged += (_, change) => Heard.Add(change.Visible ? "visible" : "hidden");
        window.AppWindow.MoveAndResize(Area);
        window.Activate();
        await Task.Delay(1500);
        List<string> names = [];
        Collect(root, names);
        report.Note("the language", $"{App.Spoken}; {App.Taken}; {System.Globalization.CultureInfo.CurrentUICulture.Name}; {string.Join(", ", Microsoft.Windows.Globalization.ApplicationLanguages.Languages)}");
        report.Note("the controls' own words", string.Join(" | ", names.Distinct()));
        report.Check("the controls speak it", names.Exists(name => name.Any(letter => letter is >= 'ء' and <= 'ي')), $"{toggle.OnContent}");
        report.Check("the older ones too", !names.Contains("On") && !names.Contains("Show Password"), "");
        await PictureAsync(report, "110-language.png");

        report.Note("heard at the start", string.Join(", ", Heard));
        Heard.Clear();
        var presenter = window.AppWindow.Presenter.As<OverlappedPresenter>();
        presenter.Minimize();
        await Task.Delay(800);
        report.Check("minimised, the window says it is hidden", Heard is ["hidden"] && !window.Visible, $"{string.Join(", ", Heard)}; {window.Visible}");
        Heard.Clear();
        presenter.Restore();
        await Task.Delay(800);
        report.Check("restored, it is visible again", Heard is ["visible"] && window.Visible, $"{string.Join(", ", Heard)}; {window.Visible}");

        var handle = WinRT.Interop.WindowNative.GetWindowHandle(window);
        report.Check("it can listen to Windows' messages", Listen(handle), "");
        report.Check("nothing stands in the way of shutting down", SendMessageW(handle, AsksToEnd, 0, unchecked((nint)0x80000000)) == 1, "");
        SendMessageW(handle, Ends, 1, unchecked((nint)0x80000000));
        report.Check("it hears that Windows shuts down", Heard.Contains("ends"), string.Join(", ", Heard));
        await Task.Delay(300);
        report.Check("and goes on until it is closed", Leave(handle), "");
        window.Close();
    }

    [DynamicWindowsRuntimeCast(typeof(TextBlock))]
    private static void Collect(DependencyObject place, List<string> names)
    {
        if (AutomationProperties.GetName(place) is { Length: > 0 } name) names.Add(name);
        if (place is TextBlock { Text.Length: > 0 } text) names.Add(text.Text);
        for (var child = 0; child < VisualTreeHelper.GetChildrenCount(place); child++) Collect(VisualTreeHelper.GetChild(place, child), names);
    }

    private static unsafe bool Listen(nint window) => SetWindowSubclass(window, &Told, 1, 0) != 0;

    private static unsafe bool Leave(nint window) => RemoveWindowSubclass(window, &Told, 1) != 0;

    [UnmanagedCallersOnly(CallConvs = [typeof(CallConvStdcall)])]
    private static nint Told(nint window, uint message, nint word, nint more, nuint id, nuint about)
    {
        if (message == Ends && word != 0) Heard.Add("ends");
        return DefSubclassProc(window, message, word, more);
    }

    [LibraryImport("comctl32")]
    private static unsafe partial int SetWindowSubclass(nint window, delegate* unmanaged[Stdcall]<nint, uint, nint, nint, nuint, nuint, nint> told, nuint id, nuint about);

    [LibraryImport("comctl32")]
    private static unsafe partial int RemoveWindowSubclass(nint window, delegate* unmanaged[Stdcall]<nint, uint, nint, nint, nuint, nuint, nint> told, nuint id);

    [LibraryImport("comctl32")]
    private static partial nint DefSubclassProc(nint window, uint message, nint word, nint more);

    [LibraryImport("user32")]
    private static partial nint SendMessageW(nint window, uint message, nint word, nint more);
}
