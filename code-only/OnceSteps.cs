using System.Diagnostics;
using System.Runtime.InteropServices;
using Microsoft.UI.Windowing;
using PlayerTrial.Trial;
using Windows.Graphics;

namespace CodeOnly;

/// <summary>A program that runs once: opened again, it brings its window forward and ends.</summary>
internal static partial class Steps
{
    public const int Handed = 5, Alone = 7;
    private const string Called = @"Local\CodeOnly.Called", Leaving = @"Local\CodeOnly.Leaving";

    /// <summary>What a second copy does. Its exit code says how it went.</summary>
    public static int Second()
    {
        for (var turn = 0; turn < 300; turn++)
        {
            using (var called = new EventWaitHandle(false, EventResetMode.AutoReset, Called, out var isFirst))
            {
                if (isFirst) return Alone;
                if (!EventWaitHandle.TryOpenExisting(Leaving, out var leaving))
                {
                    _ = AllowSetForegroundWindow(uint.MaxValue);
                    called.Set();
                    return Handed;
                }
                leaving.Dispose();
            }
            Thread.Sleep(50);
        }
        return 1;
    }

    [WinRT.DynamicWindowsRuntimeCast(typeof(OverlappedPresenter))]
    private static async Task OnceAsync(MainWindow window, Report report)
    {
        window.AppWindow.MoveAndResize(new RectInt32(20, 20, 960, 600));
        var handle = WinRT.Interop.WindowNative.GetWindowHandle(window);
        var called = new EventWaitHandle(false, EventResetMode.AutoReset, Called, out var isFirst);
        report.Check("the first copy is first", isFirst, "");
        var calls = 0;
        var wait = ThreadPool.RegisterWaitForSingleObject(called, (_, _) => window.DispatcherQueue.TryEnqueue(ComeForward), null, Timeout.Infinite, executeOnlyOnce: false);

        [WinRT.DynamicWindowsRuntimeCast(typeof(OverlappedPresenter))]
        void ComeForward()
        {
            calls++;
            if (window.AppWindow.Presenter is OverlappedPresenter { State: OverlappedPresenterState.Minimized } small) small.Restore();
            window.Activate();
            _ = SetForegroundWindow(handle);
        }

        for (var turn = 1; turn <= 2; turn++)
        {
            if (window.AppWindow.Presenter is OverlappedPresenter presenter) presenter.Minimize();
            await Task.Delay(1000);
            var before = GetForegroundWindow() == handle;
            var watch = Stopwatch.StartNew();
            using var second = Process.Start(new ProcessStartInfo(Environment.ProcessPath!, "--second") { UseShellExecute = false })!;
            await second.WaitForExitAsync();
            var took = watch.ElapsedMilliseconds;
            await Task.Delay(1000);
            var state = (window.AppWindow.Presenter as OverlappedPresenter)?.State;
            report.Check($"time {turn}: the second copy hands over and ends", second.ExitCode == Handed && calls == turn, $"exit {second.ExitCode} after {took} ms, {calls} calls");
            report.Check($"time {turn}: the window is back in front", state == OverlappedPresenterState.Restored && GetForegroundWindow() == handle, $"{state}, in front {GetForegroundWindow() == handle}, before {before}");
        }
        var leaving = new EventWaitHandle(true, EventResetMode.ManualReset, Leaving);
        using var next = Process.Start(new ProcessStartInfo(Environment.ProcessPath!, "--second") { UseShellExecute = false })!;
        await Task.Delay(1500);
        report.Check("a copy opened while this one leaves waits", !next.HasExited && calls == 2, $"{calls} calls");
        wait.Unregister(null);
        called.Dispose();
        leaving.Dispose();
        await Task.WhenAny(next.WaitForExitAsync(), Task.Delay(5000));
        report.Check("and starts anew once it is gone", next.HasExited && next.ExitCode == Alone, next.HasExited ? $"exit {next.ExitCode}" : "still waits");
    }

    [LibraryImport("user32")]
    private static partial int AllowSetForegroundWindow(uint process);

    [LibraryImport("user32")]
    private static partial int SetForegroundWindow(nint window);

    [LibraryImport("user32")]
    private static partial nint GetForegroundWindow();
}
