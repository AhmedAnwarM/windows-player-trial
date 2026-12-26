using System.Net;
using System.Net.Sockets;
using System.Text;

namespace PlayerTrial.Trial;

/// <summary>
/// A provider's server in miniature, on this machine only. It knows how many connections are open
/// at the same moment, which is what a provider counts. <c>/stall</c> answers and then sends nothing.
/// </summary>
internal sealed class TestServer
{
    private readonly string folder = Path.Combine(AppContext.BaseDirectory, "media");
    private readonly TcpListener listener = new(IPAddress.Loopback, 0);
    private readonly List<Socket> open = [];

    public TestServer()
    {
        listener.Start();
        new Thread(Listen) { IsBackground = true, Name = "test server" }.Start();
    }

    public int Total { get; private set; }

    public int MostAtOnce { get; private set; }

    /// <summary>The address mpv is given: it goes through the program's one connection.</summary>
    public string Address(string file) => $"one://127.0.0.1:{((IPEndPoint)listener.LocalEndpoint).Port}/{file}";

    public int OpenNow()
    {
        lock (open)
        {
            open.RemoveAll(IsClosed);
            return open.Count;
        }
    }

    private static bool IsClosed(Socket socket)
    {
        try
        {
            return socket.Poll(0, SelectMode.SelectRead) && socket.Available == 0;
        }
        catch (Exception problem) when (problem is SocketException or ObjectDisposedException)
        {
            return true;
        }
    }

    private void Listen()
    {
        while (true)
        {
            var socket = listener.AcceptSocket();
            lock (open)
            {
                open.RemoveAll(IsClosed);
                open.Add(socket);
                Total++;
                MostAtOnce = Math.Max(MostAtOnce, open.Count);
            }
            new Thread(() => Answer(socket)) { IsBackground = true }.Start();
        }
    }

    private void Answer(Socket socket)
    {
        try
        {
            using var stream = new NetworkStream(socket, ownsSocket: true);
            using var lines = new StreamReader(stream, Encoding.ASCII, leaveOpen: true);
            var path = lines.ReadLine()!.Split(' ')[1].TrimStart('/');
            long from = 0;
            while (lines.ReadLine() is { Length: > 0 } line)
            {
                if (line.StartsWith("Range: bytes=", StringComparison.OrdinalIgnoreCase)) from = long.Parse(line[13..].TrimEnd('-'));
            }
            if (path == "stall")
            {
                Send(stream, "200 OK", ["Content-Length: 1000000"]);
                while (!IsClosed(socket)) Thread.Sleep(50);
                return;
            }
            var file = new FileInfo(Path.Combine(folder, path.Replace("..", "", StringComparison.Ordinal)));
            if (!file.Exists)
            {
                Send(stream, "404 Not Found", ["Content-Length: 0"]);
                return;
            }
            if (from >= file.Length)
            {
                Send(stream, "416 Range Not Satisfiable", ["Content-Length: 0"]);
                return;
            }
            Send(stream, "206 Partial Content", [$"Content-Length: {file.Length - from}", $"Content-Range: bytes {from}-{file.Length - 1}/{file.Length}"]);
            using var source = file.OpenRead();
            source.Position = from;
            var chunk = new byte[64 << 10];
            for (int count; (count = source.Read(chunk)) > 0;)
            {
                stream.Write(chunk, 0, count);
                Thread.Sleep(15); // About 4 MB a second, so a connection stays open while it plays.
            }
        }
        catch (Exception problem) when (problem is IOException or SocketException or ObjectDisposedException)
        {
            // The player left: that is what the count is for.
        }
    }

    private static void Send(Stream stream, string status, string[] headers) =>
        stream.Write(Encoding.ASCII.GetBytes($"HTTP/1.1 {status}\r\n{string.Join("\r\n", headers)}\r\nConnection: close\r\n\r\n"));
}
