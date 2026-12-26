using System.Runtime.InteropServices;
using Microsoft.UI.Xaml;
using Microsoft.UI.Xaml.Controls;
using Microsoft.UI.Xaml.Input;
using Microsoft.UI.Xaml.Media;
using PlayerTrial.Trial;
using Windows.Gaming.Input;
using Windows.Graphics;
using Windows.UI.Input.Preview.Injection;
using WinRT;

namespace CodeOnly;

/// <summary>What a window hears of a game controller by itself, and what it can ask Windows for.</summary>
internal static partial class Steps
{
    [DynamicWindowsRuntimeCast(typeof(Button))]
    private static async Task PadAsync(Report report)
    {
        var heard = new List<string>();
        var presses = new List<string>();
        var grid = new Grid { HorizontalAlignment = HorizontalAlignment.Center, VerticalAlignment = VerticalAlignment.Center, ColumnSpacing = 12, RowSpacing = 12, XYFocusKeyboardNavigation = XYFocusKeyboardNavigationMode.Enabled };
        for (var place = 0; place < 9; place++)
        {
            var name = $"{place / 3},{place % 3}";
            var button = new Button { Content = name, Width = 120, Height = 80 };
            button.Click += (_, _) => presses.Add(name);
            if (place < 3)
            {
                grid.RowDefinitions.Add(new RowDefinition { Height = GridLength.Auto });
                grid.ColumnDefinitions.Add(new ColumnDefinition { Width = GridLength.Auto });
            }
            Grid.SetRow(button, place / 3);
            Grid.SetColumn(button, place % 3);
            grid.Children.Add(button);
        }
        var page = new Grid { Background = new SolidColorBrush(TripWindow.Page), Children = { grid } };
        page.AddHandler(UIElement.KeyDownEvent, new KeyEventHandler((_, key) => heard.Add($"{key.Key}{(key.KeyStatus.WasKeyDown ? " again" : "")}")), handledEventsToo: true);
        var window = new Window { Content = page };
        window.AppWindow.MoveAndResize(Area);
        window.Activate();
        Screen.SetForegroundWindow(WinRT.Interop.WindowNative.GetWindowHandle(window));
        await Task.Delay(1200);
        grid.Children[4].Focus(FocusState.Keyboard);
        await Task.Delay(300);
        string On() => (FocusManager.GetFocusedElement(page.XamlRoot) as Button)?.Content as string ?? "nothing";

        // The keys we could send ourselves instead: they go to the window in front.
        Send(0x27, 1);
        await Task.Delay(300);
        Send(0x0D, 1);
        await Task.Delay(300);
        report.Check("our own keys move and press", On() == "1,2" && presses is ["1,2"], $"on {On()}, pressed {string.Join(" ", presses)}; heard {string.Join(", ", heard)}");
        heard.Clear();
        Send(0x25, 3);
        await Task.Delay(300);
        report.Note("a held key of our own", string.Join(", ", heard));
        Send(0x09, 1, 0x10);
        await Task.Delay(300);
        report.Note("Shift and Tab of our own", $"on {On()}; heard {string.Join(", ", heard)}");

        var added = 0;
        Gamepad.GamepadAdded += (_, _) => Interlocked.Increment(ref added);
        report.Note("controllers before", $"{Gamepad.Gamepads.Count}");
        InputInjector? hand = null;
        try
        {
            hand = InputInjector.TryCreate();
            hand?.InitializeGamepadInjection();
        }
        catch (Exception error)
        {
            report.Note("a pretend controller", $"{error.GetType().Name} {error.HResult:X8} {error.Message}");
            hand = null;
        }
        if (hand is null)
        {
            report.Fail("a pretend controller", "none could be made");
            window.Close();
            return;
        }
        await Task.Delay(1500);
        report.Note("controllers now", $"{Gamepad.Gamepads.Count}, told {added} times");
        grid.Children[4].Focus(FocusState.Keyboard);
        await Task.Delay(300);
        foreach (var button in (GamepadButtons[])[GamepadButtons.DPadRight, GamepadButtons.A, GamepadButtons.B, GamepadButtons.X, GamepadButtons.Y, GamepadButtons.Menu, GamepadButtons.View, GamepadButtons.LeftShoulder, GamepadButtons.RightShoulder])
        {
            heard.Clear();
            presses.Clear();
            await PushAsync(new InjectedInputGamepadInfo { Buttons = button }, $"{button}");
        }
        heard.Clear();
        presses.Clear();
        await PushAsync(new InjectedInputGamepadInfo { LeftThumbstickX = 1 }, "the left stick to the right");
        await PushAsync(new InjectedInputGamepadInfo { RightTrigger = 1 }, "the right trigger");

        // Another window in front: a controller must not move ours.
        var other = new Window { Content = new Grid() };
        other.Activate();
        Screen.SetForegroundWindow(WinRT.Interop.WindowNative.GetWindowHandle(other));
        await Task.Delay(800);
        heard.Clear();
        await PushAsync(new InjectedInputGamepadInfo { Buttons = GamepadButtons.DPadLeft }, "behind another window");
        other.Close();
        hand.UninitializeGamepadInjection();
        await Task.Delay(800);
        report.Note("controllers after", $"{Gamepad.Gamepads.Count}");
        window.Close();

        async Task PushAsync(InjectedInputGamepadInfo what, string name)
        {
            hand.InjectGamepadInput(what);
            await Task.Delay(700);
            var read = Gamepad.Gamepads.Count == 0 ? "none to ask" : Gamepad.Gamepads[0].GetCurrentReading() is var now ? $"{now.Buttons}, {now.LeftThumbstickX:0.0}, {now.RightTrigger:0.0}" : "";
            hand.InjectGamepadInput(new InjectedInputGamepadInfo());
            await Task.Delay(200);
            report.Note(name, $"keys heard: {(heard.Count == 0 ? "none" : string.Join(", ", heard))}; asked: {read}; on {On()}, pressed {presses.Count}");
        }
    }

    /// <summary>Presses a key as the keyboard would, several times before letting go, with another held.</summary>
    private static void Send(ushort key, int times, ushort held = 0)
    {
        if (held != 0) keybd_event((byte)held, 0, 0, 0);
        for (var time = 0; time < times; time++) keybd_event((byte)key, 0, 0, 0);
        keybd_event((byte)key, 0, 2, 0);
        if (held != 0) keybd_event((byte)held, 0, 2, 0);
    }

    [LibraryImport("user32")]
    private static partial void keybd_event(byte key, byte scan, uint flags, nint extra);
}
