using System.Diagnostics;
using System.Text;

namespace PlayerTrial.Trial;

/// <summary>What the trial found, written as it goes so a crash loses nothing.</summary>
internal sealed class Report
{
    private readonly Lock gate = new();
    private readonly string folder;

    public Report(string folder)
    {
        this.folder = Path.GetFullPath(folder);
        Directory.CreateDirectory(this.folder);
        File.WriteAllText(PathOf("report.md"), "| | Step | Result |\n| --- | --- | --- |\n");
    }

    public static double SinceStart => (DateTime.Now - Process.GetCurrentProcess().StartTime).TotalMilliseconds;

    public int Failures { get; private set; }

    public string PathOf(string file) => Path.Combine(folder, file);

    public void Note(string step, string result) => Write("·", step, result);

    public void Fail(string step, string result)
    {
        Failures++;
        Environment.ExitCode = 1;
        Write("FAILED", step, result);
    }

    public void Check(string step, bool isGood, string result)
    {
        if (isGood) Write("passed", step, result);
        else Fail(step, result);
    }

    public void MpvLog(string line)
    {
        lock (gate) File.AppendAllText(PathOf("mpv.log"), $"{SinceStart:0} {line}\n", Encoding.UTF8);
    }

    private void Write(string mark, string step, string result)
    {
        lock (gate) File.AppendAllText(PathOf("report.md"), $"| {mark} | {step} | {result.ReplaceLineEndings(" ")} |\n", Encoding.UTF8);
    }
}
