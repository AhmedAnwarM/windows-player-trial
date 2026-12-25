using System.Runtime.CompilerServices;
using System.Runtime.InteropServices;
using static PlayerTrial.Player.MpvNative;

namespace PlayerTrial.Player;

/// <summary>
/// One mpv that stays for the program's life: a new title is loaded into it, so its picture and
/// its window never have to be made again. Nothing here waits for mpv on the window's thread.
/// </summary>
internal sealed unsafe class Mpv
{
    /// <summary>Addresses that start with this are read through <see cref="OneConnection"/>.</summary>
    public const string Scheme = "one";

    private static readonly string[] Watched = ["display-swapchain", "pause", "time-pos", "hwdec-current"];

    private readonly nint handle;
    private readonly Action<string>? log;
    private readonly TaskCompletionSource closed = new(TaskCreationOptions.RunContinuationsAsynchronously);
    private TaskCompletionSource<string?> started = new(TaskCreationOptions.RunContinuationsAsynchronously);

    public Mpv((int Width, int Height) size, Action<string>? log)
    {
        this.log = log;
        handle = mpv_create();
        if (handle == 0) throw new InvalidOperationException("mpv could not be created");
        foreach (var (name, value) in new[]
        {
            ("vo", "gpu-next"), ("gpu-api", "d3d11"), ("gpu-context", "d3d11"),
            ("d3d11-output-mode", "composition"), ("d3d11-composition-size", $"{size.Width}x{size.Height}"),
            ("hwdec", "auto-safe"), ("ao", "wasapi,null"),
            // The picture stays while nothing plays, and between two titles.
            ("force-window", "immediate"), ("idle", "yes"), ("keep-open", "yes"),
            // Windows' controls and our keys, not mpv's.
            ("input-default-bindings", "no"),
        })
        {
            Check(mpv_set_option_string(handle, name, value), name);
        }
        // Only a build with scripts knows these, and may not be one.
        foreach (var name in new[] { "osc", "ytdl", "load-scripts" }) _ = mpv_set_option_string(handle, name, "no");
        if (log is not null) Check(mpv_request_log_messages(handle, "v"), "log");
        Check(mpv_stream_cb_add_ro(handle, Scheme, 0, &Open), "stream");
        Check(mpv_initialize(handle), "start");
        new Thread(ReadEvents) { IsBackground = true, Name = "mpv events" }.Start();
    }

    /// <summary>A watched property's new value, on mpv's thread.</summary>
    public event Action<string, string?>? Changed;

    public void Observe()
    {
        foreach (var name in Watched) Check(mpv_observe_property(handle, 0, name, FormatString), name);
    }

    public void Command(params string[] words) => Check(mpv_command_async(handle, 0, [.. words, null]), words[0]);

    public void Resize((int Width, int Height) size) => Command("set", "d3d11-composition-size", $"{size.Width}x{size.Height}");

    /// <summary>Plays an address, and answers once its first picture shows: <c>null</c>, or what went wrong.</summary>
    public Task<string?> PlayAsync(string address)
    {
        started = new(TaskCreationOptions.RunContinuationsAsynchronously);
        Command("loadfile", address);
        return started.Task;
    }

    /// <summary>Waits for mpv, so never on the window's thread.</summary>
    public string? Read(string property)
    {
        var text = mpv_get_property_string(handle, property);
        var value = Marshal.PtrToStringUTF8((nint)text);
        mpv_free(text);
        return value;
    }

    public Task QuitAsync()
    {
        Command("quit");
        return closed.Task;
    }

    private void ReadEvents()
    {
        while (true)
        {
            var next = mpv_wait_event(handle, -1);
            switch (next->Id)
            {
                case EventShutdown:
                    mpv_terminate_destroy(handle);
                    closed.SetResult();
                    return;
                case EventPropertyChange:
                    var property = (EventProperty*)next->Data;
                    var value = property->Format == FormatString ? Marshal.PtrToStringUTF8(*(nint*)property->Data) : null;
                    Changed?.Invoke(Marshal.PtrToStringUTF8((nint)property->Name)!, value);
                    break;
                case EventPlaybackRestart:
                    started.TrySetResult(null);
                    break;
                case EventEndFile when ((EventEnd*)next->Data)->Error < 0:
                    started.TrySetResult(Marshal.PtrToStringUTF8(mpv_error_string(((EventEnd*)next->Data)->Error)));
                    break;
                case EventLogMessage:
                    var line = (EventLog*)next->Data;
                    log?.Invoke($"[{Marshal.PtrToStringUTF8((nint)line->Prefix)}] {Marshal.PtrToStringUTF8((nint)line->Text)?.TrimEnd()}");
                    break;
            }
        }
    }

    private static void Check(int result, string what)
    {
        if (result < 0) throw new InvalidOperationException($"mpv, {what}: {Marshal.PtrToStringUTF8(mpv_error_string(result))}");
    }

    // mpv calls these on its own threads. The cookie is the connection.

    private static OneConnection Of(nint cookie) => (OneConnection)GCHandle.FromIntPtr(cookie).Target!;

    [UnmanagedCallersOnly(CallConvs = [typeof(CallConvCdecl)])]
    private static int Open(nint userdata, byte* address, StreamInfo* info)
    {
        try
        {
            var text = Marshal.PtrToStringUTF8((nint)address)!;
            var connection = new OneConnection(new Uri(string.Concat("http", text.AsSpan(Scheme.Length))));
            info->Cookie = GCHandle.ToIntPtr(GCHandle.Alloc(connection));
            info->Read = &ReadBytes;
            info->Seek = &SeekTo;
            info->Size = &SizeOf;
            info->Close = &Close;
            info->Cancel = &Cancel;
            return 0;
        }
        catch (Exception)
        {
            return LoadingFailed;
        }
    }

    [UnmanagedCallersOnly(CallConvs = [typeof(CallConvCdecl)])]
    private static long ReadBytes(nint cookie, byte* buffer, ulong count) =>
        Of(cookie).Read(new Span<byte>(buffer, (int)Math.Min(count, int.MaxValue)));

    [UnmanagedCallersOnly(CallConvs = [typeof(CallConvCdecl)])]
    private static long SeekTo(nint cookie, long offset) => Of(cookie).Seek(offset);

    [UnmanagedCallersOnly(CallConvs = [typeof(CallConvCdecl)])]
    private static long SizeOf(nint cookie) => Of(cookie).Size;

    [UnmanagedCallersOnly(CallConvs = [typeof(CallConvCdecl)])]
    private static void Cancel(nint cookie) => Of(cookie).Cancel();

    [UnmanagedCallersOnly(CallConvs = [typeof(CallConvCdecl)])]
    private static void Close(nint cookie)
    {
        Of(cookie).Dispose();
        GCHandle.FromIntPtr(cookie).Free();
    }
}
