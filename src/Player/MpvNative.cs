using System.Runtime.InteropServices;

namespace PlayerTrial.Player;

/// <summary>The part of mpv's client.h and stream_cb.h the trial uses.</summary>
internal static unsafe partial class MpvNative
{
    public const int FormatNone = 0;
    public const int FormatString = 1;

    public const int FormatNumber = 4;
    public const int FormatMap = 8;
    public const int FormatBytes = 9;

    public const int EventNone = 0;
    public const int EventCommandReply = 5;
    public const int EventShutdown = 1;
    public const int EventLogMessage = 2;
    public const int EventEndFile = 7;
    public const int EventFileLoaded = 8;
    public const int EventPlaybackRestart = 21;
    public const int EventPropertyChange = 22;

    /// <summary>MPV_ERROR_LOADING_FAILED: what a stream answers when it can't be opened.</summary>
    public const int LoadingFailed = -13;

    private const string Library = "libmpv-2";

    [StructLayout(LayoutKind.Sequential)]
    public struct Event
    {
        public int Id;
        public int Error;
        public ulong ReplyUserdata;
        public void* Data;
    }

    [StructLayout(LayoutKind.Sequential)]
    public struct EventProperty
    {
        public byte* Name;
        public int Format;
        public void* Data;
    }

    [StructLayout(LayoutKind.Sequential)]
    public struct EventLog
    {
        public byte* Prefix;
        public byte* Level;
        public byte* Text;
        public int LogLevel;
    }

    [StructLayout(LayoutKind.Sequential)]
    public struct EventEnd
    {
        public int Reason;
        public int Error;
    }

    [StructLayout(LayoutKind.Explicit)]
    public struct Node
    {
        [FieldOffset(0)]
        public long Number;

        [FieldOffset(0)]
        public byte* Text;

        [FieldOffset(0)]
        public NodeList* List;

        [FieldOffset(0)]
        public Bytes* Bytes;

        [FieldOffset(8)]
        public int Format;
    }

    [StructLayout(LayoutKind.Sequential)]
    public struct NodeList
    {
        public int Count;
        public Node* Values;
        public byte** Names;
    }

    [StructLayout(LayoutKind.Sequential)]
    public struct Bytes
    {
        public byte* Data;
        public nuint Count;
    }

    [StructLayout(LayoutKind.Sequential)]
    public struct StreamInfo
    {
        public nint Cookie;
        public delegate* unmanaged[Cdecl]<nint, byte*, ulong, long> Read;
        public delegate* unmanaged[Cdecl]<nint, long, long> Seek;
        public delegate* unmanaged[Cdecl]<nint, long> Size;
        public delegate* unmanaged[Cdecl]<nint, void> Close;
        public delegate* unmanaged[Cdecl]<nint, void> Cancel;
    }

    [LibraryImport(Library)]
    public static partial nint mpv_create();

    [LibraryImport(Library)]
    public static partial int mpv_initialize(nint handle);

    [LibraryImport(Library)]
    public static partial void mpv_terminate_destroy(nint handle);

    [LibraryImport(Library, StringMarshalling = StringMarshalling.Utf8)]
    public static partial int mpv_set_option_string(nint handle, string name, string value);

    [LibraryImport(Library, StringMarshalling = StringMarshalling.Utf8)]
    public static partial int mpv_observe_property(nint handle, ulong userdata, string name, int format);

    [LibraryImport(Library, StringMarshalling = StringMarshalling.Utf8)]
    public static partial byte* mpv_get_property_string(nint handle, string name);

    [LibraryImport(Library)]
    public static partial void mpv_free(void* data);

    [LibraryImport(Library, StringMarshalling = StringMarshalling.Utf8)]
    public static partial int mpv_command_async(nint handle, ulong userdata, string?[] args);

    [LibraryImport(Library, StringMarshalling = StringMarshalling.Utf8)]
    public static partial int mpv_request_log_messages(nint handle, string level);

    [LibraryImport(Library)]
    public static partial Event* mpv_wait_event(nint handle, double timeout);

    [LibraryImport(Library)]
    public static partial nint mpv_error_string(int error);

    [LibraryImport(Library, StringMarshalling = StringMarshalling.Utf8)]
    public static partial int mpv_stream_cb_add_ro(
        nint handle, string protocol, nint userdata, delegate* unmanaged[Cdecl]<nint, byte*, StreamInfo*, int> open);
}
