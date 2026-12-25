using System.Runtime.InteropServices;
using System.Runtime.InteropServices.WindowsRuntime;
using Windows.Graphics;
using Windows.Graphics.Imaging;
using Windows.Storage.Streams;

namespace PlayerTrial.Trial;

/// <summary>What a person has: eyes on the screen, a mouse and a keyboard. Nothing here asks the window anything.</summary>
internal static partial class Screen
{
    /// <summary>A piece of the screen as it is shown, four bytes a pixel (blue, green, red, unused).</summary>
    public sealed record Shot(int Width, int Height, byte[] Pixels)
    {
        public (byte Red, byte Green, byte Blue) At(int x, int y)
        {
            var index = (y * Width + x) * 4;
            return (Pixels[index + 2], Pixels[index + 1], Pixels[index]);
        }

        /// <summary>The share of pixels that differ clearly from another shot of the same place.</summary>
        public double DifferenceFrom(Shot other)
        {
            var changed = 0;
            for (var index = 0; index < Pixels.Length; index += 4)
            {
                if (Math.Abs(Pixels[index] - other.Pixels[index]) + Math.Abs(Pixels[index + 1] - other.Pixels[index + 1])
                    + Math.Abs(Pixels[index + 2] - other.Pixels[index + 2]) > 48) changed++;
            }
            return changed / (Pixels.Length / 4.0);
        }

        /// <summary>The share of pixels that aren't nearly black.</summary>
        public double Lit()
        {
            var lit = 0;
            for (var index = 0; index < Pixels.Length; index += 4)
                if (Pixels[index] + Pixels[index + 1] + Pixels[index + 2] > 60) lit++;
            return lit / (Pixels.Length / 4.0);
        }

        public async Task SaveAsync(string path)
        {
            using var memory = new InMemoryRandomAccessStream();
            var encoder = await BitmapEncoder.CreateAsync(BitmapEncoder.PngEncoderId, memory);
            encoder.SetPixelData(BitmapPixelFormat.Bgra8, BitmapAlphaMode.Ignore, (uint)Width, (uint)Height, 96, 96, Pixels);
            await encoder.FlushAsync();
            var bytes = new byte[memory.Size];
            memory.Seek(0);
            await memory.ReadAsync(bytes.AsBuffer(), (uint)bytes.Length, InputStreamOptions.None);
            await File.WriteAllBytesAsync(path, bytes);
        }
    }

    public static unsafe Shot Take(RectInt32 area)
    {
        var screen = GetDC(0);
        var memory = CreateCompatibleDC(screen);
        var bitmap = CreateCompatibleBitmap(screen, area.Width, area.Height);
        var before = SelectObject(memory, bitmap);
        const uint copy = 0x00CC0020;
        BitBlt(memory, 0, 0, area.Width, area.Height, screen, area.X, area.Y, copy);
        SelectObject(memory, before);
        var pixels = new byte[area.Width * area.Height * 4];
        var header = new BitmapHeader { Size = 40, Width = area.Width, Height = -area.Height, Planes = 1, BitCount = 32 };
        fixed (byte* target = pixels) GetDIBits(memory, bitmap, 0, (uint)area.Height, target, &header, 0);
        DeleteObject(bitmap);
        DeleteDC(memory);
        _ = ReleaseDC(0, screen);
        return new Shot(area.Width, area.Height, pixels);
    }

    public static async Task ClickAsync(int x, int y)
    {
        SetCursorPos(x, y);
        await Task.Delay(150);
        const uint down = 0x0002;
        const uint up = 0x0004;
        mouse_event(down, 0, 0, 0, 0);
        await Task.Delay(60);
        mouse_event(up, 0, 0, 0, 0);
    }

    public static async Task PressAsync(char key)
    {
        const uint up = 0x0002;
        keybd_event((byte)char.ToUpperInvariant(key), 0, 0, 0);
        await Task.Delay(60);
        keybd_event((byte)char.ToUpperInvariant(key), 0, up, 0);
    }

    [LibraryImport("user32")]
    [return: MarshalAs(UnmanagedType.Bool)]
    public static partial bool SetForegroundWindow(nint window);

    [StructLayout(LayoutKind.Sequential)]
    private struct BitmapHeader
    {
        public uint Size;
        public int Width;
        public int Height;
        public ushort Planes;
        public ushort BitCount;
        public uint Compression;
        public uint SizeImage;
        public int XPelsPerMeter;
        public int YPelsPerMeter;
        public uint ColoursUsed;
        public uint ColoursImportant;
    }

    [LibraryImport("user32")]
    private static partial nint GetDC(nint window);

    [LibraryImport("user32")]
    private static partial int ReleaseDC(nint window, nint context);

    [LibraryImport("user32")]
    [return: MarshalAs(UnmanagedType.Bool)]
    private static partial bool SetCursorPos(int x, int y);

    [LibraryImport("user32")]
    private static partial void mouse_event(uint flags, int x, int y, uint data, nuint extra);

    [LibraryImport("user32")]
    private static partial void keybd_event(byte key, byte scan, uint flags, nuint extra);

    [LibraryImport("gdi32")]
    private static partial nint CreateCompatibleDC(nint context);

    [LibraryImport("gdi32")]
    private static partial nint CreateCompatibleBitmap(nint context, int width, int height);

    [LibraryImport("gdi32")]
    private static partial nint SelectObject(nint context, nint item);

    [LibraryImport("gdi32")]
    [return: MarshalAs(UnmanagedType.Bool)]
    private static partial bool DeleteObject(nint item);

    [LibraryImport("gdi32")]
    [return: MarshalAs(UnmanagedType.Bool)]
    private static partial bool DeleteDC(nint context);

    [LibraryImport("gdi32")]
    [return: MarshalAs(UnmanagedType.Bool)]
    private static partial bool BitBlt(nint target, int x, int y, int width, int height, nint source, int sourceX, int sourceY, uint operation);

    [LibraryImport("gdi32")]
    private static unsafe partial int GetDIBits(nint context, nint bitmap, uint start, uint lines, byte* bits, BitmapHeader* header, uint usage);
}
