using Microsoft.UI.Xaml;
using Microsoft.UI.Xaml.Controls;
using Microsoft.UI.Xaml.Input;
using PlayerTrial.Trial;
using WinRT;

namespace CodeOnly;

/// <summary>Whether a click in the sidebar leaves the keyboard in the page's field, and how the keys go on from there.</summary>
internal static partial class Steps
{
    [DynamicWindowsRuntimeCast(typeof(FrameworkElement))]
    private static async Task FinderAsync(Report report)
    {
        foreach (var moment in Enum.GetValues<FinderWindow.Moment>())
        {
            var tried = new FinderWindow(FlowDirection.LeftToRight, moment);
            tried.AppWindow.MoveAndResize(Area);
            tried.Activate();
            Screen.SetForegroundWindow(WinRT.Interop.WindowNative.GetWindowHandle(tried));
            await Task.Delay(1200);
            foreach (var time in (string[])["first", "second"])
            {
                tried.Log.Clear();
                var (toX, toY) = Middle(tried, (FrameworkElement)tried.Sidebar.MenuItems[1]);
                await Screen.ClickAsync(toX, toY);
                await Task.Delay(700);
                report.Note($"asked for the keyboard: {moment}, {time} time", $"{(tried.Field.FocusState != FocusState.Unfocused ? "in the field" : "not there")}; {string.Join(", ", tried.Log)}");
                (toX, toY) = Middle(tried, (FrameworkElement)tried.Sidebar.MenuItems[0]);
                await Screen.ClickAsync(toX, toY);
                await Task.Delay(500);
            }
            tried.Close();
        }
        foreach (var direction in (FlowDirection[])[FlowDirection.LeftToRight, FlowDirection.RightToLeft])
        {
            var words = direction == FlowDirection.LeftToRight ? "" : ", right to left";
            var number = direction == FlowDirection.LeftToRight ? 90 : 95;
            var window = new FinderWindow(direction);
            window.AppWindow.MoveAndResize(Area);
            window.Activate();
            Screen.SetForegroundWindow(WinRT.Interop.WindowNative.GetWindowHandle(window));
            await Task.Delay(1500);
            var (x, y) = Middle(window, (FrameworkElement)window.Sidebar.MenuItems[1]);
            await Screen.ClickAsync(x, y);
            await Task.Delay(700);
            await PictureAsync(report, $"{number}-finder.png");
            report.Check($"a click in the sidebar, and the field has the keyboard{words}", window.Field.FocusState != FocusState.Unfocused, On());
            foreach (var letter in "ABC") await Screen.PressAsync(letter);
            await Task.Delay(300);
            report.Check($"typing goes into it{words}", window.Field.Text == "abc", $"\"{window.Field.Text}\", {window.Changes} changes");
            window.Keys.Clear();
            await Screen.PressAsync((char)Escape);
            await Task.Delay(200);
            report.Check($"Escape empties it first{words}", window.Field.Text.Length == 0 && window.Keys.Count == 0, $"\"{window.Field.Text}\", outside: {string.Join(", ", window.Keys)}");
            await Screen.PressAsync((char)Escape);
            await Task.Delay(200);
            report.Check($"and then goes on{words}", window.Keys is ["Escape"], string.Join(", ", window.Keys));

            report.Check($"tiles fill the page{words}", window.Columns > 1 && Math.Abs(Right() - window.Tiles.ActualWidth) < window.Columns, $"{window.Columns} columns, the last ends at {Right():0} of {window.Tiles.ActualWidth:0}");
            report.Check($"the end of the page is after them{words}", window.Scroller.ScrollableHeight > 300, $"{window.Scroller.ScrollableHeight:0}");

            await PressAsync(Down);
            report.Note($"down from the field{words}", On());
            window.Field.Focus(FocusState.Programmatic);
            await PressAsync(Tab);
            report.Check($"Tab goes to the first list{words}", ReferenceEquals(Holder(), window.Button(0)), On());
            (x, y) = Middle(window, window.Button(1));
            await Screen.ClickAsync(x, y);
            await Task.Delay(800);
            await PictureAsync(report, $"{number + 1}-finder-list.png");
            await PressAsync(Down);
            await PressAsync(Down);
            await Screen.PressAsync((char)Enter);
            await Task.Delay(600);
            report.Check($"a list that is long{words}", window.Chosen is "1" or "2" or "3", $"{window.Chosen}");
            report.Check($"the new button has the keyboard{words}", ReferenceEquals(Holder(), window.Button(1)), On());
            await PressAsync(Down);
            report.Note($"down from there{words}", On());
            await PressAsync(Down);
            report.Note($"and again{words}", On());
            await PictureAsync(report, $"{number + 2}-finder-chosen.png");

            window.AppWindow.Resize(new(620, 600));
            await Task.Delay(700);
            report.Check($"a narrower window has fewer{words}", Math.Abs(Right() - window.Tiles.ActualWidth) < window.Columns, $"{window.Columns} columns, the last ends at {Right():0} of {window.Tiles.ActualWidth:0}");
            await PictureAsync(report, $"{number + 3}-finder-narrow.png");
            window.Close();

            double Right()
            {
                if (window.Tiles.TryGetElement(window.Columns - 1) is not FrameworkElement tile) return 0;
                return tile.TransformToVisual(window.Tiles).TransformPoint(default).X + tile.ActualWidth;
            }

            object? Holder() => FocusManager.GetFocusedElement(window.Content.XamlRoot);

            [DynamicWindowsRuntimeCast(typeof(TextBox))]
            [DynamicWindowsRuntimeCast(typeof(DropDownButton))]
            [DynamicWindowsRuntimeCast(typeof(Button))]
            string On() => Holder() switch
            {
                TextBox => "the field",
                DropDownButton button => $"the list {button.Content}",
                Button button => $"the tile {button.Content}",
                var other => other?.GetType().Name ?? "nothing",
            };
        }
    }
}
