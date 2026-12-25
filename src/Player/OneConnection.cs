using System.Net;
using System.Net.Http.Headers;

namespace PlayerTrial.Player;

/// <summary>
/// A file or channel read over exactly one connection, ahead of what plays. mpv takes its bytes
/// from here and never opens a connection of its own. Moving outside what is held closes the
/// connection first and opens the next one after.
/// </summary>
internal sealed class OneConnection : IDisposable
{
    public const int Ahead = 8 << 20;

    /// <summary>MPV_ERROR_GENERIC.</summary>
    private const int Failed = -20;
    private const int KeptBehind = 1 << 20;

    private static readonly HttpClient Client = new(new SocketsHttpHandler
    {
        // A finished or abandoned answer closes its connection at once instead of being read to its end.
        PooledConnectionLifetime = TimeSpan.Zero,
        MaxResponseDrainSize = 0,
        MaxConnectionsPerServer = 1,
    })
    { Timeout = Timeout.InfiniteTimeSpan };

    /// <summary>Held while a connection is open, by every title: the next waits for the one before.</summary>
    private static readonly SemaphoreSlim OnlyOne = new(1, 1);

    private readonly Uri address;
    private readonly Lock gate = new();
    private readonly SemaphoreSlim arrived = new(0);
    private readonly SemaphoreSlim taken = new(0);
    private readonly byte[] ring = new byte[KeptBehind + Ahead];
    private readonly CancellationTokenSource gone = new();
    private CancellationTokenSource stop;
    private Task reading;

    // Places in the file: what is held is [first, last), and mpv is at position.
    private long first;
    private long last;
    private long position;
    private bool isAtEnd;
    private bool hasFailed;

    public OneConnection(Uri address)
    {
        this.address = address;
        stop = CancellationTokenSource.CreateLinkedTokenSource(gone.Token);
        reading = Task.Run(() => FillAsync(0, stop.Token));
        while (Size < 0 && !reading.IsCompleted && !gone.IsCancellationRequested) arrived.Wait(50);
        if (hasFailed) throw new IOException("The address could not be opened.");
    }

    /// <summary>The whole length, or below zero when the server doesn't say (a live channel).</summary>
    public long Size { get; private set; } = -1;

    /// <summary>How much is held ahead of what plays: what intro detection could listen to.</summary>
    public long HeldAhead
    {
        get
        {
            lock (gate) return last - position;
        }
    }

    public static OneConnection? Latest { get; private set; }

    public long Read(Span<byte> buffer)
    {
        Latest = this;
        while (true)
        {
            lock (gate)
            {
                var count = (int)Math.Min(buffer.Length, last - position);
                if (count > 0)
                {
                    var start = (int)(position % ring.Length);
                    var firstPart = Math.Min(count, ring.Length - start);
                    ring.AsSpan(start, firstPart).CopyTo(buffer);
                    ring.AsSpan(0, count - firstPart).CopyTo(buffer[firstPart..]);
                    position += count;
                    first = Math.Max(first, position - KeptBehind);
                    if (taken.CurrentCount == 0) taken.Release();
                    return count;
                }
                if (isAtEnd) return 0;
                if (hasFailed) return Failed;
            }
            if (gone.IsCancellationRequested) return Failed;
            arrived.Wait(100);
        }
    }

    public long Seek(long offset)
    {
        lock (gate)
        {
            if (offset >= first && offset <= last)
            {
                position = offset;
                if (taken.CurrentCount == 0) taken.Release();
                return offset;
            }
        }
        stop.Cancel();
        reading.Wait();
        if (gone.IsCancellationRequested) return Failed;
        first = last = position = offset;
        isAtEnd = hasFailed = false;
        stop = CancellationTokenSource.CreateLinkedTokenSource(gone.Token);
        reading = Task.Run(() => FillAsync(offset, stop.Token));
        return offset;
    }

    /// <summary>Wakes a read that waits for bytes: the person has moved on.</summary>
    public void Cancel() => gone.Cancel();

    public void Dispose()
    {
        gone.Cancel();
        reading.Wait();
    }

    private async Task FillAsync(long from, CancellationToken cancelled)
    {
        try
        {
            await OnlyOne.WaitAsync(cancelled);
        }
        catch (OperationCanceledException)
        {
            return;
        }
        try
        {
            using var request = new HttpRequestMessage(HttpMethod.Get, address);
            request.Headers.Range = new RangeHeaderValue(from, null);
            using var answer = await Client.SendAsync(request, HttpCompletionOption.ResponseHeadersRead, cancelled);
            if (answer.StatusCode == HttpStatusCode.RequestedRangeNotSatisfiable)
            {
                lock (gate) isAtEnd = true;
                return;
            }
            answer.EnsureSuccessStatusCode();
            Size = answer.Content.Headers.ContentRange?.Length ?? answer.Content.Headers.ContentLength ?? -2;
            arrived.Release();
            await using var body = await answer.Content.ReadAsStreamAsync(cancelled);
            var chunk = new byte[64 << 10];
            while (true)
            {
                var count = await body.ReadAsync(chunk, cancelled);
                if (count == 0) break;
                while (HeldAhead > Ahead - chunk.Length) await taken.WaitAsync(cancelled);
                lock (gate)
                {
                    var start = (int)(last % ring.Length);
                    var firstPart = Math.Min(count, ring.Length - start);
                    chunk.AsSpan(0, firstPart).CopyTo(ring.AsSpan(start));
                    chunk.AsSpan(firstPart, count - firstPart).CopyTo(ring);
                    last += count;
                    first = Math.Max(first, last - ring.Length);
                }
                arrived.Release();
            }
            lock (gate) isAtEnd = true;
        }
        catch (OperationCanceledException)
        {
        }
        catch (Exception problem) when (problem is HttpRequestException or IOException)
        {
            lock (gate) hasFailed = true;
        }
        finally
        {
            OnlyOne.Release();
        }
    }
}
