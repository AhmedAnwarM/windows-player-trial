using System.Diagnostics;
using System.IO.Pipes;
using System.Runtime.InteropServices;
using PlayerTrial.Player;

namespace PlayerTrial.Trial;

/// <summary>Reads a file's sound as numbers with an mpv of its own.</summary>
internal static class Sound
{
    private const int Rate = 12_000;

    public static async Task<(double Seconds, long Took, long First, float Loudest, string? Problem)> HearAsync(string file, int from)
    {
        var name = $"trial-{Guid.NewGuid():N}";
        using var pipe = new NamedPipeServerStream(name, PipeDirection.In, 1, PipeTransmissionMode.Byte, PipeOptions.Asynchronous);
        var clock = Stopwatch.StartNew();
        string? problem = null;
        var mpv = Start(name, from);
        var ended = Task.Run(() => problem = WaitForEnd(mpv));
        if (Load(mpv, file) is { } refused) return (0, 0, 0, 0, refused);
        long samples = 0, first = 0;
        var loudest = 0f;
        using var giveUp = new CancellationTokenSource(TimeSpan.FromSeconds(30));
        try
        {
            await pipe.WaitForConnectionAsync(giveUp.Token);
            var piece = new byte[48_000];
            while (await pipe.ReadAtLeastAsync(piece, piece.Length, throwOnEndOfStream: false, giveUp.Token) is > 0 and var count)
            {
                if (samples == 0) first = clock.ElapsedMilliseconds;
                foreach (var sample in MemoryMarshal.Cast<byte, float>(piece.AsSpan(0, count / 4 * 4))) loudest = Math.Max(loudest, Math.Abs(sample));
                samples += count / 4;
            }
        }
        catch (OperationCanceledException)
        {
            return ((double)samples / Rate, clock.ElapsedMilliseconds, first, loudest, "it never ended");
        }
        var took = clock.ElapsedMilliseconds;
        await ended;
        return ((double)samples / Rate, took, first, loudest, problem);
    }

    private static unsafe nint Start(string pipe, int from)
    {
        var mpv = MpvNative.mpv_create();
        foreach (var (option, value) in new[]
        {
            ("config", "no"), ("terminal", "no"), ("idle", "yes"), ("vid", "no"), ("sid", "no"), ("vo", "null"), ("hr-seek", "yes"), ("start", $"{from}"),
            ("ao", "pcm"), ("ao-pcm-waveheader", "no"), ("ao-pcm-file", $@"\\.\pipe\{pipe}"),
            ("af", $"lavfi=[aresample={Rate}:async=1:first_pts={from * Rate},aformat=sample_fmts=flt:channel_layouts=mono]"),
        })
        {
            if (MpvNative.mpv_set_option_string(mpv, option, value) < 0) throw new InvalidOperationException($"mpv doesn't know {option}");
        }
        MpvNative.mpv_initialize(mpv);
        return mpv;
    }

    private static unsafe string? Load(nint mpv, string file) => MpvNative.mpv_command_async(mpv, 0, ["loadfile", file, null]) < 0 ? "not loaded" : null;

    private static unsafe string? WaitForEnd(nint mpv)
    {
        while (true)
        {
            var next = MpvNative.mpv_wait_event(mpv, 30);
            if (next->Id is not (MpvNative.EventEndFile or MpvNative.EventNone)) continue;
            var problem = next->Id == MpvNative.EventNone ? "nothing happened for 30 seconds"
                : ((MpvNative.EventEnd*)next->Data)->Error < 0 ? Marshal.PtrToStringUTF8(MpvNative.mpv_error_string(((MpvNative.EventEnd*)next->Data)->Error)) : null;
            MpvNative.mpv_terminate_destroy(mpv);
            return problem;
        }
    }
}
