using System.Runtime.InteropServices;
using Microsoft.UI.Windowing;
using Microsoft.UI.Xaml;
using PlayerTrial.Trial;

namespace CodeOnly;

/// <summary>A screen mode for as long as something plays: what Windows offers, whether a full window follows it, and how it goes back.</summary>
internal static partial class Steps
{
    private static async Task RateAsync(Report report)
    {
        var window = new Window();
        window.Activate();
        window.AppWindow.SetPresenter(AppWindowPresenterKind.FullScreen);
        await Task.Delay(1500);
        var monitor = new MonitorName { Size = 104 };
        const uint nearest = 2;
        report.Check("the window's screen has a name", GetMonitorInfoW(MonitorFromWindow(WinRT.Interop.WindowNative.GetWindowHandle(window), nearest), ref monitor), Name(monitor));
        var name = Name(monitor);
        var mode = new TimedMode { Size = 220 };
        var offered = new List<string>();
        for (var place = 0u; EnumDisplaySettingsExW(name, place, ref mode, 0); place++) offered.Add($"{mode.Width}×{mode.Height} at {mode.Rate}, {mode.Bits} bits, flags {mode.Flags:X}");
        report.Note("offered", string.Join("; ", offered.Distinct()));
        EnumDisplaySettingsExW(name, uint.MaxValue, ref mode, 0);
        var first = mode;
        report.Note("now", $"{mode.Width}×{mode.Height} at {mode.Rate}; fields {mode.Fields:X}; the window {window.AppWindow.Size.Width}×{window.AppWindow.Size.Height}");

        const uint temporary = 4;
        const uint onlyTry = 2;
        report.Note("a rate that isn't there, only tried", $"{Change(name, first with { Rate = 53 }, onlyTry)}");
        report.Note("a rate that isn't there, temporary", $"{Change(name, first with { Rate = 53 }, temporary)}");
        report.Note("the same, temporary", $"{Change(name, first, temporary)}");
        report.Note("smaller, temporary", $"{Change(name, first with { Width = 800, Height = 600 }, temporary)}");
        await Task.Delay(2000);
        EnumDisplaySettingsExW(name, uint.MaxValue, ref mode, 0);
        report.Check("the screen and the full window follow", mode.Width == 800 && window.AppWindow.Size.Width == 800, $"{mode.Width}×{mode.Height}, the window {window.AppWindow.Size.Width}×{window.AppWindow.Size.Height}");
        report.Note("back", $"{ChangeBack(name, 0, 0, temporary, 0)}");
        await Task.Delay(2000);
        EnumDisplaySettingsExW(name, uint.MaxValue, ref mode, 0);
        report.Check("and go back", mode.Width == first.Width && window.AppWindow.Size.Width == first.Width, $"{mode.Width}×{mode.Height} at {mode.Rate}, the window {window.AppWindow.Size.Width}");
        // The program ends with it: the workflow says what the screen is then.
        report.Note("smaller again, and the program ends", $"{Change(name, first with { Width = 800, Height = 600 }, temporary)}");
        await Task.Delay(2000);
        static int Change(string name, TimedMode mode, uint how)
        {
            mode.Fields = 0x40000 | 0x80000 | 0x100000 | 0x400000;
            return ChangeDisplaySettingsExW(name, in mode, 0, how, 0);
        }
    }

    private static unsafe string Name(MonitorName monitor) => new(monitor.Device);

    /// <summary>Windows' DEVMODEW: only what is read here has a name.</summary>
    [StructLayout(LayoutKind.Explicit, Size = 220)]
    private record struct TimedMode
    {
        [FieldOffset(68)] public ushort Size;
        [FieldOffset(72)] public uint Fields;
        [FieldOffset(168)] public uint Bits;
        [FieldOffset(172)] public uint Width;
        [FieldOffset(176)] public uint Height;
        [FieldOffset(180)] public uint Flags;
        [FieldOffset(184)] public uint Rate;
    }

    /// <summary>Windows' MONITORINFOEXW.</summary>
    [StructLayout(LayoutKind.Explicit, Size = 104)]
    private unsafe struct MonitorName
    {
        [FieldOffset(0)] public uint Size;
        [FieldOffset(40)] public fixed char Device[32];
    }

    [LibraryImport("user32")]
    private static partial nint MonitorFromWindow(nint window, uint otherwise);

    [LibraryImport("user32")]
    [return: MarshalAs(UnmanagedType.Bool)]
    private static partial bool GetMonitorInfoW(nint monitor, ref MonitorName info);

    [LibraryImport("user32", StringMarshalling = StringMarshalling.Utf16)]
    [return: MarshalAs(UnmanagedType.Bool)]
    private static partial bool EnumDisplaySettingsExW(string device, uint place, ref TimedMode mode, uint flags);

    [LibraryImport("user32", StringMarshalling = StringMarshalling.Utf16)]
    private static partial int ChangeDisplaySettingsExW(string device, in TimedMode mode, nint window, uint how, nint more);

    [LibraryImport("user32", EntryPoint = "ChangeDisplaySettingsExW", StringMarshalling = StringMarshalling.Utf16)]
    private static partial int ChangeBack(string device, nint mode, nint window, uint how, nint more);
}
