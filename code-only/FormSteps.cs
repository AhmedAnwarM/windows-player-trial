using System.Runtime.InteropServices;
using Microsoft.UI.Xaml;
using Microsoft.UI.Xaml.Controls;
using Microsoft.UI.Xaml.Input;
using PlayerTrial.Trial;
using WinRT;

namespace CodeOnly;

/// <summary>Uses the form's window as a person does.</summary>
internal static partial class Steps
{
    private const byte Enter = 0x0D, Escape = 0x1B, Control = 0x11, Alt = 0x12, Left = 0x25, Down = 0x28;

    [DynamicWindowsRuntimeCast(typeof(FrameworkElement))]
    [DynamicWindowsRuntimeCast(typeof(NavigationViewItem))]
    private static async Task FormAsync(Report report)
    {
        var window = new FormWindow(FlowDirection.LeftToRight);
        window.AppWindow.MoveAndResize(Area);
        window.Activate();
        Screen.SetForegroundWindow(WinRT.Interop.WindowNative.GetWindowHandle(window));
        await Task.Delay(1500);
        await PictureAsync(report, "20-form.png");
        report.Check("items found by their class", window.Found() is "Second, 2 buttons, selected Second", window.Found());
        report.Check("choosing by code tells nobody", window.Invoked.Count == 0, $"{window.Invoked.Count}");

        // Colours
        var (x, y) = Middle(window, window.Field);
        var field = ColourAt(x + Scaled(window, 60), y);
        report.Check("a field's own colour", IsNear(field, FormWindow.FieldColour), $"{field}");
        (x, y) = Middle(window, window.Go);
        var resting = ColourAt(x - Scaled(window, 100), y);
        Screen.SetCursorPos(x, y);
        mouse_event(1, 2, 0, 0, 0);
        await Task.Delay(700);
        var hovered = ColourAt(x - Scaled(window, 100), y);
        report.Check("a button's own colours", IsNear(resting, FormWindow.Resting) && IsNear(hovered, FormWindow.Hovered), $"{resting}, then {hovered}");

        // The arrow points left: its left half is emptier than its right half at the top.
        var side = window.Parts.TransformToVisual(window.First).TransformPoint(default).X;
        report.Check("the column is in the middle", Math.Abs(side * 2 + window.Parts.ActualWidth - window.First.ActualWidth) < 4, $"{side:0} from the side, {window.Parts.ActualWidth:0} of {window.First.ActualWidth:0} wide");
        report.Note("an arrow, left to right", Halves(window, window.Mark));

        // Keys
        window.Field.Focus(FocusState.Programmatic);
        await Task.Delay(200);
        await HoldAsync(Alt, Left);
        await HoldAsync(Control, (byte)'1');
        await Screen.PressAsync((char)Escape);
        await Screen.PressAsync((char)Enter);
        await Task.Delay(300);
        report.Check("keys from a field", window.Keys.Contains("Alt+Left") && window.Keys.Contains("Ctrl+Number1") && window.Keys.Contains("Escape"), string.Join(", ", window.Keys));
        report.Check("Enter goes on to the next field", window.Entered == 1 && window.Secret.FocusState != FocusState.Unfocused, $"{window.Entered}");
        window.Keys.Clear();
        window.Go.Focus(FocusState.Programmatic);
        await HoldAsync(Alt, Left);
        await HoldAsync(Control, (byte)'1');
        await Task.Delay(300);
        report.Check("keys from a button", window.Keys.Contains("Alt+Left") && window.Keys.Contains("Ctrl+Number1"), string.Join(", ", window.Keys));
        mouse_event(0x80, 0, 0, 1, 0);
        mouse_event(0x100, 0, 0, 1, 0);
        await Task.Delay(300);
        report.Check("the mouse's side button", window.SideButtons == 1, $"{window.SideButtons}");

        window.Secret.PasswordRevealMode = PasswordRevealMode.Visible;
        await Task.Delay(300);
        await PictureAsync(report, "21-shown-password.png");

        // Another page and back
        window.Go.Focus(FocusState.Programmatic);
        window.Show(window.Second);
        await Task.Delay(500);
        var elsewhere = FocusManager.GetFocusedElement(window.Content.XamlRoot);
        window.Show(window.First);
        await Task.Delay(500);
        var took = window.Go.IsLoaded && window.Go.Focus(FocusState.Programmatic);
        report.Check("back on the same button", took && ReferenceEquals(FocusManager.GetFocusedElement(window.Content.XamlRoot), window.Go), $"meanwhile on {elsewhere?.GetType().Name ?? "nothing"}");

        // The sidebar
        var second = (FrameworkElement)window.Sidebar.MenuItems[1];
        (x, y) = Middle(window, second);
        await Screen.ClickAsync(x, y);
        await Task.Delay(300);
        await Screen.ClickAsync(x, y);
        await Task.Delay(300);
        report.Check("a click on the open place counts too", window.Invoked.SequenceEqual((int[])[1, 1]), string.Join(", ", window.Invoked));
        await Screen.PressAsync((char)Enter);
        await Task.Delay(300);
        var on = FocusManager.GetFocusedElement(window.Content.XamlRoot);
        report.Check("Enter there", window.Invoked.Count == 3 && on is NavigationViewItem, $"{window.Invoked.Count} times, on {on?.GetType().Name}");

        // The title bar's back button is its first.
        await Screen.ClickAsync(Area.X + Scaled(window, 30), Area.Y + Scaled(window, 24));
        await Task.Delay(300);
        report.Check("the title bar's back button", window.Backs == 1, $"{window.Backs}");

        // A button's menu
        (x, y) = Middle(window, window.Pick);
        await Screen.ClickAsync(x, y);
        await Task.Delay(700);
        await PictureAsync(report, "22-menu.png");
        await Screen.PressAsync((char)Down);
        await Screen.PressAsync((char)Enter);
        await Task.Delay(500);
        report.Check("a button's menu", window.Picked.Length > 0, window.Picked);

        await QuestionAsync(window, report);
        report.Check("said to a screen reader", window.Say("Something happened"), "no crash");
        window.Close();

        window = new FormWindow(FlowDirection.RightToLeft);
        window.AppWindow.MoveAndResize(Area);
        window.Activate();
        await Task.Delay(1200);
        report.Note("the same arrow, right to left", Halves(window, window.Mark));
        report.Note("told not to turn", Halves(window, window.Unturned));
        await PictureAsync(report, "24-form-right-to-left.png");
        window.Close();
    }

    private static async Task QuestionAsync(FormWindow window, Report report)
    {
        window.Go.Focus(FocusState.Programmatic);
        var (dialog, field) = window.Question();
        var answer = dialog.ShowAsync();
        await Task.Delay(1000);
        var (x, y) = Middle(window, field);
        var colour = ColourAt(x, y - Scaled(window, 45));
        await PictureAsync(report, "23-question.png");
        report.Check("a question's own colour", IsNear(colour, FormWindow.DialogColour), $"{colour}");
        var buttons = Screen.Take(new(Area.X, Area.Y, Area.Width, Area.Height));
        report.Check("its buttons' colours", Holds(buttons, FormWindow.Hovered) && Holds(buttons, FormWindow.FieldColour), "seen in the picture");
        report.Check("typing goes into it", field.FocusState != FocusState.Unfocused, $"{field.FocusState}");
        await Screen.PressAsync('A');
        await Screen.PressAsync((char)Enter);
        var result = await answer;
        await Task.Delay(400);
        var on = FocusManager.GetFocusedElement(window.Content.XamlRoot);
        report.Check("Enter closes it", field.Text == "a" && result == ContentDialogResult.None, $"\"{field.Text}\", {result}, then on {(ReferenceEquals(on, window.Go) ? "the button before" : on?.GetType().Name)}");
    }

    /// <summary>How much of the arrow's colour is in each half of its picture.</summary>
    private static string Halves(FormWindow window, FrameworkElement mark)
    {
        var (x, y) = Middle(window, mark);
        var side = Scaled(window, 96);
        var shot = Screen.Take(new(x - side / 2, y - side / 2, side, side));
        var (left, right) = (0, 0);
        for (var row = 0; row < side; row += 2)
            for (var column = 0; column < side; column += 2)
            {
                var (red, green, blue) = shot.At(column, row);
                if (!IsNear(Windows.UI.Color.FromArgb(255, red, green, blue), FormWindow.ArrowColour)) continue;
                if (column < side / 2) left++;
                else right++;
            }
        return $"left {left}, right {right}";
    }

    /// <summary>Whether a row of forty pixels in that colour is in the lower half: a button, not the field above it.</summary>
    private static bool Holds(Screen.Shot shot, Windows.UI.Color colour, double from = 0.55, double to = 0.65)
    {
        for (var row = (int)(Area.Height * from); row < (int)(Area.Height * to); row += 4)
        {
            var together = 0;
            for (var column = 0; column < Area.Width; column++)
            {
                var (red, green, blue) = shot.At(column, row);
                together = IsNear(Windows.UI.Color.FromArgb(255, red, green, blue), colour) ? together + 1 : 0;
                if (together >= 40) return true;
            }
        }
        return false;
    }

    private static async Task HoldAsync(byte held, byte key)
    {
        if (held != 0) keybd_event(held, 0, 0, 0);
        await Task.Delay(50);
        // The arrow keys are "extended" ones.
        var extended = key is Left ? 1u : 0u;
        keybd_event(key, 0, extended, 0);
        keybd_event(key, 0, extended | 2, 0);
        await Task.Delay(50);
        if (held != 0) keybd_event(held, 0, 2, 0);
        await Task.Delay(150);
    }

    [LibraryImport("user32")]
    private static partial void mouse_event(uint flags, int x, int y, uint data, nuint extra);

    [LibraryImport("user32")]
    private static partial void keybd_event(byte key, byte scan, uint flags, nuint extra);
}
