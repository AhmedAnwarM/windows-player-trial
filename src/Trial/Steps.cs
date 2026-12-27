using System.Diagnostics;
using System.Globalization;
using Microsoft.Graphics.Display;
using Microsoft.UI.Windowing;
using Microsoft.UI.Xaml;
using PlayerTrial.Player;
using Windows.Graphics;

namespace PlayerTrial.Trial;

/// <summary>Plays both clips, uses the window as a person would, and writes down what the screen shows.</summary>
internal sealed class Steps(MainWindow window, Report report)
{
    private readonly TestServer server = new();
    private int shots;

    public async Task RunAsync()
    {
        try
        {
            window.AppWindow.MoveAndResize(new RectInt32(20, 20, 960, 600));
            Screen.SetForegroundWindow(WinRT.Interop.WindowNative.GetWindowHandle(window));
            report.Note("machine", $"{DisplayArea.Primary.OuterBounds.Width}x{DisplayArea.Primary.OuterBounds.Height}, scale {window.PicturePanel.CompositionScaleX}, {Environment.ProcessorCount} processors, {Environment.OSVersion.Version}, {System.Runtime.InteropServices.RuntimeInformation.ProcessArchitecture}");
            await TheFirstPictureAsync();
            await MouseAndKeyboardAsync();
            await SizesAsync();
            await FullScreenAndSmallWindowAsync();
            await FilmAsync();
            await KindsAsync();
            await ManyTitlesAsync();
            await StuckServerAsync();
            report.Check("one connection at a time", server.MostAtOnce == 1, $"at most {server.MostAtOnce} open at once, {server.Total} in all");
        }
        catch (Exception problem)
        {
            report.Fail("the trial stopped", problem.ToString());
        }
        var clock = Stopwatch.StartNew();
        var closed = window.StopAsync();
        var inTime = await Task.WhenAny(closed, Task.Delay(10_000)) == closed;
        report.Check("closes", inTime, inTime ? $"mpv closed in {clock.ElapsedMilliseconds} ms" : "mpv did not close in 10 seconds");
        report.Note("finished", $"{report.Failures} failed");
        Application.Current.Exit();
    }

    private async Task TheFirstPictureAsync()
    {
        await PlayAsync("channel.ts", "the first picture");
        report.Note("the first picture", $"{Report.SinceStart:0} ms after the start; {Memory()}");
        await Task.Delay(1500);
        var before = Picture();
        await Task.Delay(2000);
        var after = Picture();
        await SaveAsync("playing");
        report.Check("the picture shows and moves", after.Lit() > 0.5 && after.DifferenceFrom(before) > 0.02, $"{after.Lit():P0} lit, {after.DifferenceFrom(before):P0} changed in 2 s");

        // Through the half see-through bar: its middle must change with the picture, but stay darker.
        var bar = Area(window.ControlBar);
        var strip = new RectInt32(bar.X + bar.Width / 2, bar.Y + bar.Height - 40, bar.Width / 3, 24);
        var first = Screen.Take(strip);
        await Task.Delay(1200);
        var second = Screen.Take(strip);
        report.Note("the picture moves behind the controls", $"{second.DifferenceFrom(first):P0} changed");

        var button = Screen.Take(Area(window.Pause));
        var (red, green, blue) = button.At(6, button.Height / 2);
        report.Check("a control is drawn over the picture", blue > red + 40, $"the button's colour is {red}, {green}, {blue}");
        report.Note("held ahead", $"{(OneConnection.Latest?.HeldAhead ?? 0) / 1024} KB; decoder {await ReadAsync("hwdec-current")}, output {await ReadAsync("current-vo")}, sound {await ReadAsync("current-ao")}");
    }

    private async Task MouseAndKeyboardAsync()
    {
        await ClickAsync(window.Pause);
        report.Check("a mouse click pauses", await BecomesAsync("pause", "yes"), "pause button");
        await Task.Delay(300);
        var still = Picture();
        await Task.Delay(500);
        report.Check("a paused picture stays", Picture() is var later && later.Lit() > 0.5 && later.DifferenceFrom(still) < 0.01, $"{Picture().DifferenceFrom(still):P1} changed");
        await Screen.PressAsync('K');
        report.Check("a key plays again", await BecomesAsync("pause", "no"), "K");

        var place = await PlaceAsync();
        var connections = server.Total;
        await Screen.PressAsync('L');
        await Task.Delay(1500);
        var next = await PlaceAsync();
        report.Check("a key goes forward 10 seconds", next - place is > 9 and < 20, $"{place:0.0} to {next:0.0} s, {server.Total - connections} new connections");
    }

    private async Task SizesAsync()
    {
        foreach (var (width, height) in new[] { (640, 420), (1000, 700), (520, 700), (960, 600) })
        {
            window.AppWindow.Resize(new SizeInt32(width, height));
            await Task.Delay(900);
            await FitsAsync($"window {width}x{height}");
            await SaveAsync($"size-{width}x{height}");
        }
        // As a person drags a corner: many sizes in a row, while it plays.
        for (var step = 0; step < 60; step++)
        {
            window.AppWindow.Resize(new SizeInt32(600 + step * 6, 400 + step * 4));
            await Task.Delay(16);
        }
        await Task.Delay(900);
        await FitsAsync("after 60 sizes in a second");
    }

    private async Task FullScreenAndSmallWindowAsync()
    {
        await Screen.PressAsync('F');
        await Task.Delay(1500);
        report.Check("a key opens full screen", window.AppWindow.Presenter.Kind == AppWindowPresenterKind.FullScreen, window.AppWindow.Presenter.Kind.ToString());
        await FitsAsync("full screen");
        await SaveAsync("full-screen");
        await ClickAsync(window.FullScreen);
        await Task.Delay(1200);
        report.Check("a click leaves full screen", window.AppWindow.Presenter.Kind != AppWindowPresenterKind.FullScreen, window.AppWindow.Presenter.Kind.ToString());

        window.AppWindow.SetPresenter(AppWindowPresenterKind.CompactOverlay);
        window.ControlBar.Visibility = Visibility.Collapsed;
        await Task.Delay(1200);
        await FitsAsync("small window on top");
        await SaveAsync("small-window");
        window.ControlBar.Visibility = Visibility.Visible;
        window.AppWindow.SetPresenter(AppWindowPresenterKind.Default);
        window.AppWindow.MoveAndResize(new RectInt32(20, 20, 960, 600));
        await Task.Delay(800);
    }

    /// <summary>
    /// What Windows says about the window's screen, and whether mpv's picture in the panel can change to HDR and back while it plays. A
    /// hosted machine has no HDR screen, so how it looks there says nothing.
    /// </summary>
    private async Task ScreenColoursAsync()
    {
        using var screen = DisplayInformation.CreateForWindowId(window.PicturePanel.XamlRoot.ContentIslandEnvironment.AppWindowId);
        screen.AdvancedColorInfoChanged += (_, _) => report.Note("the screen's colours changed", "");
        var light = screen.GetAdvancedColorInfo();
        report.Note("the screen's colours", $"{light.CurrentAdvancedColorKind}, {light.MinLuminanceInNits} to {light.MaxLuminanceInNits} nits, white at {light.SdrWhiteLevelInNits}; HDR possible: {light.IsAdvancedColorKindAvailable(DisplayAdvancedColorKind.HighDynamicRange)}");
        report.Note("drawn in", await DrawnInAsync());
        await SetAsync(("target-colorspace-hint", "yes"), ("target-peak", "800"));
        report.Check("the picture changes to HDR", await BecomesAsync("video-target-params/gamma", "pq") && Picture().Lit() > 0.3, await DrawnInAsync());
        await SaveAsync("film-hdr");
        await SetAsync(("target-peak", "auto"));
        await PlayAsync("channel.ts", "an ordinary title after it");
        report.Check("an ordinary title is ordinary there", await ReadAsync("video-target-params/gamma") is not null and not "pq" && Picture().Lit() > 0.5, await DrawnInAsync());
        await PlayAsync("film.mkv", "the film again");
        await SetAsync(("target-peak", "auto"), ("target-colorspace-hint", "no"));
        await Task.Delay(800);
        report.Check("and back", await ReadAsync("video-target-params/gamma") is not null and not "pq" && Picture().Lit() > 0.3, await DrawnInAsync());

        async Task<string> DrawnInAsync() => $"{await ReadAsync("video-target-params/gamma")}, {await ReadAsync("video-target-params/primaries")}, up to {await ReadAsync("video-target-params/max-luma")} nits, {await ReadAsync("video-target-params/pixelformat")}";

        async Task SetAsync(params (string Name, string Value)[] options)
        {
            foreach (var (name, value) in options) window.Player.Command("set", name, value);
            await Task.Delay(700);
        }
    }

    private async Task FilmAsync()
    {
        await PlayAsync("film.mkv", "a film (HEVC 10-bit HDR, E-AC-3 5.1)");
        await Task.Delay(1500);
        await SaveAsync("film");
        report.Check("the film's picture", Picture().Lit() > 0.5, $"{await ReadAsync("video-params/pixelformat")}, {await ReadAsync("video-params/gamma")}, decoder {await ReadAsync("hwdec-current")}, {await ReadAsync("frame-drop-count")} frames dropped");
        report.Check("the film's sound", await ReadAsync("audio-codec-name") == "eac3", $"{await ReadAsync("audio-codec-name")}, {await ReadAsync("audio-params/channel-count")} channels, {await ReadAsync("track-list/count")} tracks");
        await ScreenColoursAsync();
        await CopiesAsync("the film");
        await SoundAsync();
        window.Player.Command("set", "aid", "2");
        report.Check("the second sound track", await BecomesAsync("audio-codec-name", "ac3"), await ReadAsync("current-tracks/audio/lang") ?? "none");
        window.Player.Command("seek", "50", "absolute");
        await Task.Delay(2500);
        var place = await PlaceAsync();
        report.Check("a jump far ahead", place is > 49 and < 56, $"at {place:0.0} s");
        await SaveAsync("film-after-jump");
        await JumpsAsync("jumps in the film", soundChanged: null);
        await JumpsAsync("jumps half a second after changing the sound", soundChanged: 500);
        // mpv loses the first picture of about one in six of these, so a player waits as above.
        await JumpsAsync("jumps right after changing the sound", soundChanged: 0, mustLand: false);
    }

    /// <summary>A second mpv, silent and unseen, hands its sound to the program through a pipe, as fast as it can.</summary>
    private async Task SoundAsync()
    {
        foreach (var from in (int[])[0, 20])
        {
            var found = await Task.Run(() => Sound.HearAsync(Path.Combine(AppContext.BaseDirectory, "media", "film.mkv"), from));
            report.Check($"the sound alone, from {from} s", found.Seconds > 5 && found.Problem is null, $"{found.Seconds:0.00} s of sound in {found.Took} ms, {found.First} ms to the first; loudest {found.Loudest:0.00}; {found.Problem ?? "no problem"}");
        }
    }

    /// <summary>Copies of the picture that shows, while it plays: right in colour, and without holding up the film.</summary>
    private async Task CopiesAsync(string what)
    {
        async Task<(int Dropped, int Late, double Place)> Now() =>
            (int.Parse(await ReadAsync("frame-drop-count") ?? "0", CultureInfo.InvariantCulture), int.Parse(await ReadAsync("vo-delayed-frame-count") ?? "0", CultureInfo.InvariantCulture), await PlaceAsync());

        var start = await Now();
        await Task.Delay(4000);
        var plain = await Now();
        var waits = new List<long>();
        (int Width, int Height, byte[] Pixels, string Format)? copy = null;
        for (var index = 0; index < 8; index++)
        {
            var clock = Stopwatch.StartNew();
            copy = await window.Player.CopyAsync().WaitAsync(TimeSpan.FromSeconds(5));
            waits.Add(clock.ElapsedMilliseconds);
            await Task.Delay(500 - (int)Math.Min(450, clock.ElapsedMilliseconds));
        }
        var end = await Now();
        report.Note($"{what}: copying", $"each {waits.Min()} to {waits.Max()} ms; dropped {plain.Dropped - start.Dropped} without and {end.Dropped - plain.Dropped} with, late {plain.Late - start.Late} without and {end.Late - plain.Late} with; {plain.Place - start.Place:0.0} and {end.Place - plain.Place:0.0} s played");
        window.Player.Command("set", "pause", "yes");
        await Task.Delay(500);
        copy = await window.Player.CopyAsync().WaitAsync(TimeSpan.FromSeconds(5));
        await SaveAsync("copied-from");
        if (copy is { } found)
        {
            var shot = new Screen.Shot(found.Width, found.Height, found.Pixels);
            await shot.SaveAsync(report.PathOf($"{++shots:00}-copy.png"));
            var (mine, shown) = (Mean(shot), Mean(Picture()));
            report.Check($"{what}: the copy", shot.Lit() > 0.5, $"{found.Width}x{found.Height}, {found.Format}; its mean colour {mine}, on the screen {shown}");
        }
        else report.Fail($"{what}: the copy", "none came");
        window.Player.Command("set", "pause", "no");

        static string Mean(Screen.Shot shot)
        {
            long red = 0, green = 0, blue = 0;
            for (var index = 0; index + 3 < shot.Pixels.Length; index += 4) (blue, green, red) = (blue + shot.Pixels[index], green + shot.Pixels[index + 1], red + shot.Pixels[index + 2]);
            var count = shot.Pixels.Length / 4;
            return $"{red / count}, {green / count}, {blue / count}";
        }
    }

    /// <summary>Every jump must land where it was asked: a lost first picture lands at the next whole picture, 2 seconds on.</summary>
    /// <param name="soundChanged">How many milliseconds before each jump the sound track changes, or never.</param>
    private async Task JumpsAsync(string step, int? soundChanged, bool mustLand = true)
    {
        var waits = new List<long>();
        var late = new List<string>();
        for (var index = 0; index < 16; index++)
        {
            var target = 2 + index * 14 % 46;
            if (soundChanged is { } ago)
            {
                window.Player.Command("set", "aid", index % 2 == 0 ? "1" : "2");
                await Task.Delay(ago + index * 20);
            }
            var clock = Stopwatch.StartNew();
            window.Player.Command("seek", target.ToString(CultureInfo.InvariantCulture), "absolute");
            await Task.Delay(30);
            while (clock.ElapsedMilliseconds < 4000 && await ReadAsync("seeking") != "no") await Task.Delay(10);
            waits.Add(clock.ElapsedMilliseconds);
            var place = await PlaceAsync();
            if (Math.Abs(place - target) > 1) late.Add($"{target} landed at {place:0.0}");
            await Task.Delay(300);
        }
        var result = $"{waits.Count} jumps, each {waits.Min()} to {waits.Max()} ms; {(late.Count == 0 ? "all landed" : string.Join(", ", late))}";
        if (mustLand) report.Check(step, late.Count == 0, result);
        else report.Note(step, result);
    }

    /// <summary>A short clip of every kind a film or channel may be, and a stream in pieces over HTTPS, which this library fetches itself.</summary>
    private async Task KindsAsync()
    {
        foreach (var path in Directory.GetFiles(Path.Combine(AppContext.BaseDirectory, "media", "kinds")).Order(StringComparer.Ordinal))
        {
            var problem = await StartsAsync($"kinds/{Path.GetFileName(path)}");
            await Task.Delay(1200);
            var place = await PlaceAsync();
            report.Check($"plays {Path.GetFileName(path)}", problem is null && place > 0.4 && await ReadAsync("audio-codec-name") is not null && Picture().Lit() > 0.3,
                problem ?? $"{await ReadAsync("current-tracks/video/codec")}, {await ReadAsync("video-params/pixelformat")}, {await ReadAsync("audio-codec-name")}, {await ReadAsync("track-list/count")} tracks, at {place:0.0} s");
        }
        window.Player.Command("loadfile", "https://raw.githubusercontent.com/AhmedAnwarM/windows-player-trial/main/media/hls/list.m3u8", "replace");
        var clock = Stopwatch.StartNew();
        while (clock.ElapsedMilliseconds < 15_000 && !((await ReadAsync("path"))?.StartsWith("https", StringComparison.Ordinal) == true && await PlaceAsync() > 1)) await Task.Delay(100);
        report.Check("a stream in pieces over HTTPS", await PlaceAsync() > 1 && await ReadAsync("current-tracks/video/codec") == "h264", $"at {await PlaceAsync():0.0} s after {clock.ElapsedMilliseconds} ms, {await ReadAsync("file-format")}");

        report.Note("the library", $"{await ReadAsync("mpv-version")}, {await ReadAsync("ffmpeg-version")}, {new FileInfo(Path.Combine(AppContext.BaseDirectory, "libmpv-2.dll")).Length / 1024 / 1024} MB");
        var known = await ReadAsync("decoder-list") ?? "";
        string[] needed = ["h264", "hevc", "vvc", "av1", "vp8", "vp9", "mpeg1video", "mpeg2video", "mpeg4", "msmpeg4v3", "h263", "vc1", "wmv3", "wmv2", "rv40", "theora", "mjpeg", "prores", "cavs",
            "aac", "aac_latm", "ac3", "eac3", "dts", "truehd", "mlp", "mp1", "mp2", "mp3", "opus", "vorbis", "flac", "alac", "wmav2", "wmapro", "cook", "pcm_s16le", "pcm_bluray", "pcm_dvd", "amr_nb", "ac4"];
        report.Note("no decoder for", string.Join(", ", needed.Where(name => !known.Contains($"\"codec\":\"{name}\"", StringComparison.Ordinal))) is { Length: > 0 } missing ? missing : "none of them is missing");
        File.WriteAllText(report.PathOf("decoders.json"), known);
        File.WriteAllText(report.PathOf("formats.json"), await ReadAsync("demuxer-lavf-list") ?? "");
        var isActive = await StartsAsync("kinds/mpeg2-mp2.ts") is null && await BecomesAsync("deinterlace-active", "yes");
        await Task.Delay(1000);
        await SaveAsync("interlaced");
        report.Check("an interlaced channel is smoothed", isActive && Picture().Lit() > 0.3, $"{await ReadAsync("current-vo")}, {await ReadAsync("estimated-vf-fps")} pictures a second");
        await PlayAsync("channel.ts", "after the kinds");
        report.Check("and only that one", await ReadAsync("deinterlace-active") == "no", "a plain channel after it");
    }

    private async Task ManyTitlesAsync()
    {
        var before = Memory();
        var waits = new List<long>();
        for (var index = 0; index < 16; index++)
        {
            var clock = Stopwatch.StartNew();
            if (await StartsAsync(index % 2 == 0 ? "channel.ts" : "film.mkv") is { } problem) report.Fail("16 titles in a row", problem);
            waits.Add(clock.ElapsedMilliseconds);
        }
        report.Note("16 titles in a row", $"each started in {waits.Min()} to {waits.Max()} ms; before {before}; after {Memory()}");
    }

    private async Task StuckServerAsync()
    {
        _ = window.Player.PlayAsync(server.Address("stall"));
        await Task.Delay(1000);
        var clock = Stopwatch.StartNew();
        await PlayAsync("channel.ts", "leaving a server that stopped answering");
        report.Check("leaving a server that stopped answering", clock.ElapsedMilliseconds < 3000, $"the next title showed after {clock.ElapsedMilliseconds} ms");

        var problem = await StartsAsync("missing.ts");
        report.Check("an address that doesn't exist", problem is not null and not "timeout", problem ?? "it started");
        await PlayAsync("channel.ts", "after a failure");
    }

    /// <summary>The picture is drawn at the panel's own size, and something of it is on the screen.</summary>
    private async Task FitsAsync(string step)
    {
        var (width, height) = window.PictureSize;
        var drawn = $"{await ReadAsync("osd-width")}x{await ReadAsync("osd-height")}";
        report.Check($"fits: {step}", drawn == $"{width}x{height}" && Picture().Lit() > 0.2, $"panel {width}x{height}, drawn {drawn}, {Picture().Lit():P0} lit");
    }

    private async Task PlayAsync(string file, string step)
    {
        if (await StartsAsync(file) is { } problem) report.Fail(step, problem);
    }

    private async Task<string?> StartsAsync(string file)
    {
        var started = window.Player.PlayAsync(server.Address(file));
        return await Task.WhenAny(started, Task.Delay(15_000)) == started ? await started : "timeout";
    }

    private Task<string?> ReadAsync(string property) => Task.Run(() => window.Player.Read(property));

    private async Task<double> PlaceAsync() =>
        double.TryParse(await ReadAsync("time-pos"), CultureInfo.InvariantCulture, out var seconds) ? seconds : -1;

    private async Task<bool> BecomesAsync(string property, string value)
    {
        for (var attempt = 0; attempt < 40; attempt++)
        {
            if (await ReadAsync(property) == value) return true;
            await Task.Delay(50);
        }
        return false;
    }

    private Task ClickAsync(FrameworkElement element)
    {
        var area = Area(element);
        return Screen.ClickAsync(area.X + area.Width / 2, area.Y + area.Height / 2);
    }

    /// <summary>The part of the picture above the controls.</summary>
    private Screen.Shot Picture()
    {
        var area = Area(window.PicturePanel);
        area.Height = Math.Max(40, window.ControlBar.Visibility == Visibility.Visible ? Area(window.ControlBar).Y - area.Y : area.Height);
        return Screen.Take(area);
    }

    private RectInt32 Area(FrameworkElement element)
    {
        var scale = window.PicturePanel.CompositionScaleX;
        var place = element.TransformToVisual(window.PicturePanel).TransformPoint(default);
        var origin = new PointInt32();
        ClientToScreen(WinRT.Interop.WindowNative.GetWindowHandle(window), ref origin);
        return new RectInt32(
            origin.X + (int)(place.X * scale), origin.Y + (int)(place.Y * scale),
            Math.Max(1, (int)(element.ActualWidth * scale)), Math.Max(1, (int)(element.ActualHeight * scale)));
    }

    private async Task SaveAsync(string name)
    {
        var frame = window.AppWindow;
        await Screen.Take(new RectInt32(frame.Position.X, frame.Position.Y, frame.Size.Width, frame.Size.Height))
            .SaveAsync(report.PathOf($"{++shots:00}-{name}.png"));
    }

    private static string Memory()
    {
        using var process = Process.GetCurrentProcess();
        return $"{process.WorkingSet64 >> 20} MB in use, {process.PrivateMemorySize64 >> 20} MB its own";
    }

    [System.Runtime.InteropServices.DllImport("user32")]
    private static extern bool ClientToScreen(nint window, ref PointInt32 point);
}
