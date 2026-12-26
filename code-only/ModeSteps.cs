using System.Runtime.InteropServices;
using Microsoft.UI.Xaml;
using Microsoft.UI.Xaml.Controls;
using Microsoft.UI.Xaml.Media;
using PlayerTrial.Trial;
using Windows.Graphics;

namespace CodeOnly;

/// <summary>How large the machine's screen can be made, and a whole window photographed without what lies behind it.</summary>
internal static partial class Steps
{
    private static async Task ModeAsync(Report report)
    {
        var mode = new Mode { Size = 220 };
        List<(uint Width, uint Height)> all = [];
        for (var place = 0u; EnumDisplaySettingsW(null, place, ref mode); place++) all.Add((mode.Width, mode.Height));
        EnumDisplaySettingsW(null, uint.MaxValue, ref mode);
        report.Note("the screen", $"{mode.Width}×{mode.Height}, {mode.Bits} bits; it can be {string.Join(", ", all.Distinct().Select(size => $"{size.Width}×{size.Height}"))}");
        var best = all.Where(size => size.Width <= 3840).DefaultIfEmpty().MaxBy(size => size.Width * size.Height);
        const uint widthAndHeight = 0x80000 | 0x100000;
        (mode.Width, mode.Height, mode.Fields) = (best.Width, best.Height, widthAndHeight);
        report.Note("made larger", $"{best.Width}×{best.Height}: {ChangeDisplaySettingsW(ref mode, 0)}");
        await Task.Delay(3000);

        var window = new Window { Title = "A whole window", Content = new Grid { Background = new SolidColorBrush(TripWindow.Page), Children = { new TextBlock { Text = "A whole window", HorizontalAlignment = HorizontalAlignment.Center, VerticalAlignment = VerticalAlignment.Center } } } };
        var handle = WinRT.Interop.WindowNative.GetWindowHandle(window);
        // No round corners, which show what is behind.
        var square = 1;
        report.Note("square corners", $"{DwmSetWindowAttribute(handle, 33, in square, 4):X}");
        window.AppWindow.MoveAndResize(new RectInt32(100, 40, 1600, 900));
        window.Activate();
        Screen.SetForegroundWindow(handle);
        await Task.Delay(1500);
        var area = new Edges();
        report.Note("its edges", $"{DwmGetWindowAttribute(handle, 9, ref area, 16):X}: {area.Left},{area.Top} to {area.Right},{area.Bottom}; scale {window.Content.XamlRoot.RasterizationScale}");
        await Screen.Take(new RectInt32(area.Left, area.Top, area.Right - area.Left, area.Bottom - area.Top)).SaveAsync(report.PathOf("190-window.png"));
        await Screen.Take(new RectInt32(0, 0, (int)best.Width, (int)best.Height)).SaveAsync(report.PathOf("191-screen.png"));
        window.Close();
    }

    /// <summary>Windows' DEVMODEW: only what is read here has a name.</summary>
    [StructLayout(LayoutKind.Explicit, Size = 220)]
    private struct Mode
    {
        [FieldOffset(68)] public ushort Size;
        [FieldOffset(72)] public uint Fields;
        [FieldOffset(168)] public uint Bits;
        [FieldOffset(172)] public uint Width;
        [FieldOffset(176)] public uint Height;
    }

    private struct Edges
    {
        public int Left, Top, Right, Bottom;
    }

    [LibraryImport("user32", StringMarshalling = StringMarshalling.Utf16)]
    [return: MarshalAs(UnmanagedType.Bool)]
    private static partial bool EnumDisplaySettingsW(string? device, uint place, ref Mode mode);

    [LibraryImport("user32")]
    private static partial int ChangeDisplaySettingsW(ref Mode mode, uint flags);

    [LibraryImport("dwmapi")]
    private static partial int DwmGetWindowAttribute(nint window, uint what, ref Edges value, int size);

    [LibraryImport("dwmapi")]
    private static partial int DwmSetWindowAttribute(nint window, uint what, in int value, int size);
}
