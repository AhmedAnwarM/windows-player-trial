using System.Globalization;
using Microsoft.UI.Xaml;
using PlayerTrial.Trial;
using Windows.ApplicationModel;
using Windows.Storage;

namespace CodeOnly;

/// <summary>What an installed package is like from inside: who it is, where its files go, and whether they outlive an update.</summary>
internal static partial class Steps
{
    private static async Task PackageAsync(MainWindow window, Report report)
    {
        window.AppWindow.MoveAndResize(Area);
        Screen.SetForegroundWindow(WinRT.Interop.WindowNative.GetWindowHandle(window));
        await Task.Delay(1500);
        var package = Package.Current;
        var version = package.Id.Version;
        report.Note("the package", $"{package.Id.FamilyName} {version.Major}.{version.Minor}.{version.Build}; {package.DisplayName}; {package.Id.Architecture}");
        report.Note("its folder", $"{AppContext.BaseDirectory}; now in {Environment.CurrentDirectory}");
        report.Check("files beside the program", Directory.Exists(Path.Combine(AppContext.BaseDirectory, "Fonts")), $"{Directory.GetFiles(AppContext.BaseDirectory).Length} files");

        var folder = Path.Combine(Environment.GetFolderPath(Environment.SpecialFolder.LocalApplicationData), "CodeOnlyTrial");
        Directory.CreateDirectory(folder);
        var file = Path.Combine(folder, "count.txt");
        var count = File.Exists(file) ? int.Parse(await File.ReadAllTextAsync(file), CultureInfo.InvariantCulture) + 1 : 1;
        await File.WriteAllTextAsync($"{file}.part", $"{count}");
        File.Move($"{file}.part", file, overwrite: true);
        var inside = Path.Combine(ApplicationData.Current.LocalCacheFolder.Path, "Local", "CodeOnlyTrial", "count.txt");
        report.Note("its own files", $"start {count}; asked for {file}; in the package's folder: {File.Exists(inside)} ({inside})");
        report.Check("an update keeps them", count == version.Build, $"start {count} of version {version.Build}");
        await PictureAsync(report, "170-package.png");
        await ShopAsync(window, report);
    }
}
