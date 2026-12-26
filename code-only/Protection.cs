using System.Runtime.InteropServices;
using System.Security.Cryptography;

namespace CodeOnly;

/// <summary>Windows' data protection, called directly.</summary>
internal static partial class Protection
{
    private const uint NeverAsk = 0x1;

    public static byte[] Protect(byte[] data) => Convert(data, true);

    public static byte[] Unprotect(byte[] data) => Convert(data, false);

    private static unsafe byte[] Convert(byte[] data, bool isProtecting)
    {
        var bytes = data.Length == 0 ? new byte[1] : data;
        fixed (byte* start = bytes)
        {
            var given = new Blob { Size = (uint)data.Length, Data = start };
            var made = default(Blob);
            var isDone = isProtecting
                ? CryptProtectData(&given, null, null, null, null, NeverAsk, &made)
                : CryptUnprotectData(&given, null, null, null, null, NeverAsk, &made);
            if (!isDone) throw new CryptographicException(Marshal.GetLastPInvokeError());
            try
            {
                return new Span<byte>(made.Data, (int)made.Size).ToArray();
            }
            finally
            {
                LocalFree(made.Data);
            }
        }
    }

    [StructLayout(LayoutKind.Sequential)]
    private unsafe struct Blob
    {
        public uint Size;
        public byte* Data;
    }

    [LibraryImport("crypt32", SetLastError = true)]
    [DefaultDllImportSearchPaths(DllImportSearchPath.System32)]
    [return: MarshalAs(UnmanagedType.Bool)]
    private static unsafe partial bool CryptProtectData(Blob* data, char* description, Blob* entropy, void* reserved, void* prompt, uint flags, Blob* result);

    [LibraryImport("crypt32", SetLastError = true)]
    [DefaultDllImportSearchPaths(DllImportSearchPath.System32)]
    [return: MarshalAs(UnmanagedType.Bool)]
    private static unsafe partial bool CryptUnprotectData(Blob* data, char** description, Blob* entropy, void* reserved, void* prompt, uint flags, Blob* result);

    [LibraryImport("kernel32")]
    [DefaultDllImportSearchPaths(DllImportSearchPath.System32)]
    private static unsafe partial void* LocalFree(void* memory);
}
