using System.Runtime.CompilerServices;
using System.Runtime.InteropServices;
using Microsoft.UI.Input;
using Microsoft.UI.Xaml;
using Microsoft.UI.Xaml.Controls;
using Microsoft.UI.Xaml.Input;
using Microsoft.UI.Xaml.Media;
using Microsoft.UI.Xaml.Media.Animation;
using Windows.Media;
using Windows.UI;

namespace CodeOnly;

/// <summary>A dark stage that takes the keyboard, with a line one can drag, a button, and a row that slides up from under the edge.</summary>
internal sealed unsafe partial class StageWindow : Window
{
    public static readonly Color Raised = Color.FromArgb(255, 40, 60, 90);
    public static readonly Color Lit = Color.FromArgb(255, 220, 120, 40);

    private readonly TranslateTransform _place = new() { Y = 160 };
    private GCHandle _self;

    public StageWindow(FlowDirection direction)
    {
        Title = "Stage";
        Line = new Border { Height = 48, Margin = new Thickness(80, 0, 80, 120), VerticalAlignment = VerticalAlignment.Bottom, Background = new SolidColorBrush(Raised), FlowDirection = FlowDirection.LeftToRight };
        var isHeld = false;
        Line.PointerPressed += (_, press) =>
        {
            isHeld = Line.CapturePointer(press.Pointer);
            press.Handled = true;
            Did.Add("held");
        };
        Line.PointerMoved += (_, move) =>
        {
            if (isHeld) Share = move.GetCurrentPoint(Line).Position.X / Line.ActualWidth;
        };
        Line.PointerReleased += (_, press) =>
        {
            isHeld = false;
            Line.ReleasePointerCapture(press.Pointer);
            press.Handled = true;
            Did.Add("let go");
        };
        Line.PointerCaptureLost += (_, _) =>
        {
            if (isHeld) Did.Add("lost");
        };
        Line.Tapped += (_, tap) => tap.Handled = true;
        Line.DoubleTapped += (_, tap) => tap.Handled = true;
        Press = new Button { Content = "Press", AllowFocusOnInteraction = false, HorizontalAlignment = HorizontalAlignment.Center, VerticalAlignment = VerticalAlignment.Top, Margin = new Thickness(60) };
        Press.Click += (_, _) => Did.Add("button");
        // Its click also arrives at what it lies on, as a tap.
        Press.Tapped += (_, tap) => tap.Handled = true;
        Press.DoubleTapped += (_, tap) => tap.Handled = true;
        Under = new Border { Height = 200, VerticalAlignment = VerticalAlignment.Bottom, Background = new SolidColorBrush(Lit), RenderTransform = _place };
        Level = new Slider { Width = 200, Value = 50, HorizontalAlignment = HorizontalAlignment.Left, VerticalAlignment = VerticalAlignment.Top, Margin = new Thickness(40) };
        foreach (var theme in (string[])["Light", "Default"])
        {
            Level.Resources.ThemeDictionaries[theme] = new ResourceDictionary
            {
                ["SliderTrackValueFill"] = new SolidColorBrush(Lit),
                ["SliderTrackFill"] = new SolidColorBrush(Raised),
                ["SliderThumbBackground"] = new SolidColorBrush(Lit),
            };
        }
        Level.Resources.ThemeDictionaries["HighContrast"] = new ResourceDictionary();
        Stage = new Ground
        {
            IsTabStop = true,
            UseSystemFocusVisuals = false,
            HorizontalContentAlignment = HorizontalAlignment.Stretch,
            VerticalContentAlignment = VerticalAlignment.Stretch,
            FlowDirection = direction,
            Content = new Grid
            {
                Background = new SolidColorBrush(Color.FromArgb(255, 0, 0, 0)),
                RequestedTheme = ElementTheme.Dark,
                Children = { new SwapChainPanel(), Line, Press, Level, Under },
            },
        };
        Stage.Tapped += (_, _) => Did.Add("tap");
        Stage.DoubleTapped += (_, _) => Did.Add("double");
        Stage.PointerMoved += (_, move) => Moves += move.Pointer.PointerDeviceType == Microsoft.UI.Input.PointerDeviceType.Mouse ? 1 : 0;
        Stage.PointerWheelChanged += (_, turn) => Did.Add($"wheel {turn.GetCurrentPoint(Stage).Properties.MouseWheelDelta}");
        Stage.KeyDown += (_, key) => Did.Add($"{key.Key} down");
        Stage.KeyUp += (_, key) => Did.Add($"{key.Key} up");
        Content = Stage;
    }

    public Ground Stage { get; }

    public Border Line { get; }

    public Button Press { get; }

    public Slider Level { get; }

    public Border Under { get; }

    public double Share { get; private set; } = -1;

    public int Moves { get; set; }

    public List<string> Did { get; } = [];

    public double Height => _place.Y;

    /// <summary>Up or down, and what it ends at becomes the value itself.</summary>
    public void Slide(double height)
    {
        var change = new DoubleAnimation { From = _place.Y, To = height, Duration = new Duration(TimeSpan.FromMilliseconds(300)), EasingFunction = new CubicEase() };
        Storyboard.SetTarget(change, _place);
        Storyboard.SetTargetProperty(change, "Y");
        var board = new Storyboard { Children = { change } };
        board.Completed += (_, _) =>
        {
            _place.SetValue(TranslateTransform.YProperty, height);
            board.Stop();
            Did.Add("slid");
        };
        board.Begin();
    }

    public void Put(double height) => _place.Y = height;

    // The media keys

    public SystemMediaTransportControls? Media { get; private set; }

    public void TakeMedia()
    {
        Media = SystemMediaTransportControlsInterop.GetForWindow(WinRT.Interop.WindowNative.GetWindowHandle(this));
        (Media.IsEnabled, Media.IsPlayEnabled, Media.IsPauseEnabled) = (true, true, true);
        Media.ButtonPressed += (_, press) =>
        {
            var key = press.Button;
            DispatcherQueue.TryEnqueue(() => Did.Add($"media {key}"));
        };
        Media.PlaybackStatus = MediaPlaybackStatus.Playing;
        Media.DisplayUpdater.Type = MediaPlaybackType.Video;
        (Media.DisplayUpdater.VideoProperties.Title, Media.DisplayUpdater.VideoProperties.Subtitle) = ("A clip", "A line");
        Media.DisplayUpdater.Update();
        Media.UpdateTimelineProperties(new SystemMediaTransportControlsTimelineProperties { EndTime = TimeSpan.FromMinutes(10), MaxSeekTime = TimeSpan.FromMinutes(10), Position = TimeSpan.FromMinutes(1) });
    }

    // Sleep

    [StructLayout(LayoutKind.Sequential)]
    private struct Subscription
    {
        public delegate* unmanaged[Stdcall]<nint, uint, nint, uint> Callback;
        public nint Context;
    }

    /// <summary>Whether Windows will say when it sleeps, and takes it back.</summary>
    public (uint Asked, uint Undone) AskForSleep()
    {
        _self = GCHandle.Alloc(this);
        var wanted = new Subscription { Callback = &Told, Context = GCHandle.ToIntPtr(_self) };
        var asked = PowerRegisterSuspendResumeNotification(2, &wanted, out var notices);
        var undone = PowerUnregisterSuspendResumeNotification(notices);
        _self.Free();
        return (asked, undone);
    }

    [UnmanagedCallersOnly(CallConvs = [typeof(CallConvStdcall)])]
    private static uint Told(nint context, uint what, nint details) => 0;

    [LibraryImport("powrprof")]
    private static partial uint PowerRegisterSuspendResumeNotification(uint flags, Subscription* recipient, out nint registration);

    [LibraryImport("powrprof")]
    private static partial uint PowerUnregisterSuspendResumeNotification(nint registration);
}

/// <summary>What the stage lies on. It can take the pointer away.</summary>
internal sealed unsafe partial class Ground : ContentControl
{
    /// <summary>Windows' own number of a pointer with nothing in it.</summary>
    public static nint Blank { get; } = MakeBlank();

    public void ShowPointer(bool isShown) => ProtectedCursor = isShown ? null : Cursor(Blank);

    public void ShowCross() => ProtectedCursor = InputSystemCursor.Create(InputSystemCursorShape.Cross);

    /// <summary>One that was closed before it was used.</summary>
    public void ShowClosed()
    {
        var cursor = InputSystemCursor.Create(InputSystemCursorShape.Arrow);
        ProtectedCursor = cursor;
        cursor.Dispose();
    }

    /// <summary>A click beside anything that takes the keyboard would send it out of the stage.</summary>
    public void KeepKeyboard() => AddHandler(PointerPressedEvent, new PointerEventHandler((_, _) => DispatcherQueue.TryEnqueue(() => Focus(FocusState.Programmatic))), true);

    /// <summary>IInputCursorStaticsInterop, of Microsoft.UI.Input.InputCursor.Interop.h: one method after IInspectable's.</summary>
    private static InputCursor Cursor(nint handle)
    {
        using var maker = WinRT.ActivationFactory.Get("Microsoft.UI.Input.InputCursor", new Guid("ac6f5065-90c4-46ce-beb7-05e138e54117"));
        nint made;
        Marshal.ThrowExceptionForHR(((delegate* unmanaged[Stdcall]<nint, nint, nint*, int>)(*(void***)maker.ThisPtr)[6])(maker.ThisPtr, handle, &made));
        try
        {
            return InputCursor.FromAbi(made);
        }
        finally
        {
            Marshal.Release(made);
        }
    }

    private static nint MakeBlank()
    {
        const int side = 32;
        Span<byte> keep = stackalloc byte[side * side / 8];
        Span<byte> paint = stackalloc byte[side * side / 8];
        keep.Fill(0xFF);
        paint.Clear();
        fixed (byte* kept = keep, painted = paint) return CreateCursor(0, 0, 0, side, side, kept, painted);
    }

    [LibraryImport("user32", SetLastError = true)]
    private static partial nint CreateCursor(nint program, int x, int y, int width, int height, byte* keep, byte* paint);
}
