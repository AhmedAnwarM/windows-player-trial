using Microsoft.UI.Xaml;
using Microsoft.UI.Xaml.Input;
using PlayerTrial.Trial;
using Windows.System;
using WinRT;

namespace CodeOnly;

/// <summary>Whether a switch looks and works as told, a dialog takes digits without a button, and what opens a mail or web link.</summary>
internal static partial class Steps
{
    [DynamicWindowsRuntimeCast(typeof(FrameworkElement))]
    private static async Task PanelAsync(Report report)
    {
        foreach (var byCharacter in (bool[])[true, false])
        {
            var tried = new PanelWindow(FlowDirection.LeftToRight, byCharacter);
            tried.AppWindow.MoveAndResize(Area);
            tried.Activate();
            Screen.SetForegroundWindow(WinRT.Interop.WindowNative.GetWindowHandle(tried));
            await Task.Delay(1200);
            var (openX, openY) = Middle(tried, tried.Opener);
            await Screen.ClickAsync(openX, openY);
            await Task.Delay(800);
            foreach (var key in "1X23") await Screen.PressAsync(key);
            await Task.Delay(300);
            report.Note(
                byCharacter ? "a letter refused as a character" : "a letter refused as a key",
                $"in the field \"{tried.Digits?.Password}\", went through {string.Join(" ", tried.Seen.Select(text => $"\"{text}\""))}, heard {string.Concat(tried.Characters)}");
            tried.Close();
        }
        foreach (var direction in (FlowDirection[])[FlowDirection.LeftToRight, FlowDirection.RightToLeft])
        {
            var words = direction == FlowDirection.LeftToRight ? "" : ", right to left";
            var number = direction == FlowDirection.LeftToRight ? 100 : 105;
            var window = new PanelWindow(direction);
            window.AppWindow.MoveAndResize(Area);
            window.Activate();
            Screen.SetForegroundWindow(WinRT.Interop.WindowNative.GetWindowHandle(window));
            await Task.Delay(1200);
            var ends = window.Switch.TransformToVisual(window.Row).TransformPoint(default).X + window.Switch.ActualWidth;
            report.Check($"the switch ends where the row does{words}", Math.Abs(ends - window.Row.ActualWidth + 12) < 1, $"{window.Switch.ActualWidth:0} wide, ends at {ends:0} of {window.Row.ActualWidth:0}");
            await PictureAsync(report, $"{number}-panel.png");
            // The knob is at its other end.
            var (x, y) = Middle(window, window.Switch);
            await Screen.ClickAsync(x, y);
            await Task.Delay(600);
            report.Check($"a click turns it on{words}", window.Switch.IsOn && window.Toggles == 1, $"{window.Switch.IsOn}, {window.Toggles}");
            await PictureAsync(report, $"{number + 1}-panel-on.png");
            await Screen.PressAsync((char)0x20);
            await Task.Delay(400);
            report.Check($"Space turns it off{words}", !window.Switch.IsOn && window.Toggles == 2, $"{window.Switch.IsOn}, {window.Toggles}");
            await PressAsync(Tab);
            report.Check($"Tab goes on{words}", ReferenceEquals(Holder(), window.Opener), $"{Holder()?.GetType().Name}");

            await Screen.PressAsync((char)Enter);
            await Task.Delay(800);
            foreach (var key in "1X23") await Screen.PressAsync(key);
            await Task.Delay(200);
            await PictureAsync(report, $"{number + 2}-digits.png");
            await Screen.PressAsync('4');
            await Task.Delay(300);
            report.Check($"four digits are taken as they are typed{words}", window.Taken is ["1234"] && window.Digits?.Password == "", $"{string.Join(", ", window.Taken)}; \"{window.Said?.Text}\"");
            foreach (var key in "1234") await Screen.PressAsync(key);
            await Task.Delay(700);
            report.Check($"the same again closes it{words}", window.Taken is ["1234", "1234"] && window.Result is not null, $"{string.Join(", ", window.Taken)}; {window.Result}");
            report.Check($"the keyboard is back where it was{words}", ReferenceEquals(Holder(), window.Opener), $"{Holder()?.GetType().Name}");
            window.Close();

            object? Holder() => FocusManager.GetFocusedElement(window.Content.XamlRoot);
        }
        foreach (var link in (string[])["mailto:someone@example.com?subject=A&body=B", "https://example.com/"])
        {
            try
            {
                report.Note($"what opens {link.Split(':')[0]}", $"{await Launcher.QueryUriSupportAsync(new Uri(link), LaunchQuerySupportType.Uri)}");
            }
            catch (Exception error)
            {
                report.Note($"what opens {link.Split(':')[0]}", $"{error.GetType().Name} {error.HResult:X8}");
            }
        }
    }
}
