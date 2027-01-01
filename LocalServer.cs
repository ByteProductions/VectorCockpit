using System.IO;
using System.Net;
using System.Net.Sockets;
using System.Text;

namespace VectorCockpit;

// The small web server behind the phone screen and the stream overlay. It answers one request per connection
// and refuses callers that are not allowed, malformed requests and borrowed host names. What a page may see
// is decided by its owner.
internal sealed class LocalServer(int maxConnections, Func<IPAddress, bool> allowed, Func<Visit, Task> serve)
{
    const int HeaderLimit = 8192;
    TcpListener? listener;
    CancellationTokenSource? running;
    int connections;

    // Null while stopped.
    internal string? Address { get; private set; }
    internal CancellationToken Running => running?.Token ?? new(true);

    // Returns what went wrong, or null.
    internal string? Start(IPAddress ip, int port)
    {
        var made = new TcpListener(ip, port) { ExclusiveAddressUse = true };
        try { made.Start(16); }
        catch (SocketException)
        {
            made.Dispose();
            return $"Port {port} is in use by another program.";
        }
        listener = made;
        Address = made.LocalEndpoint.ToString();
        running = new();
        _ = Accept(made, Address!, running.Token);
        return null;
    }

    internal void Stop()
    {
        running?.Cancel();
        running = null;
        listener?.Dispose();
        listener = null;
        Address = null;
    }

    async Task Accept(TcpListener source, string address, CancellationToken stop)
    {
        while (!stop.IsCancellationRequested)
        {
            TcpClient client;
            try { client = await source.AcceptTcpClientAsync(stop).ConfigureAwait(false); }
            catch (Exception ex) when (ex is OperationCanceledException or ObjectDisposedException) { return; }
            catch (SocketException) { await Task.Delay(200, CancellationToken.None).ConfigureAwait(false); continue; }
            bool welcome = (client.Client.RemoteEndPoint as IPEndPoint)?.Address is { } from && allowed(from);
            if (!welcome || Interlocked.Increment(ref connections) > maxConnections)
            {
                if (welcome) Interlocked.Decrement(ref connections);
                client.Dispose();
                continue;
            }
            _ = Task.Run(async () =>
            {
                try { using (client) await Answer(client, address, stop).ConfigureAwait(false); }
                catch (Exception ex) when (ex is IOException or SocketException or OperationCanceledException or ObjectDisposedException or UnauthorizedAccessException) { }
                finally { Interlocked.Decrement(ref connections); }
            }, CancellationToken.None);
        }
    }

    async Task Answer(TcpClient client, string address, CancellationToken stop)
    {
        client.NoDelay = true;
        var stream = client.GetStream();
        using var limit = CancellationTokenSource.CreateLinkedTokenSource(stop);
        limit.CancelAfter(TimeSpan.FromSeconds(10));
        var request = await Read(stream, limit.Token).ConfigureAwait(false);
        var visit = new Visit(stream, request ?? new("", "", [], ""), address, limit.Token, stop);
        if (request == null) { await visit.Plain("400 Bad Request").ConfigureAwait(false); return; }
        // A page on another site cannot reach this one through a borrowed host name.
        if (!request.Headers.TryGetValue("Host", out var host) || host != address) { await visit.Plain("421 Misdirected Request").ConfigureAwait(false); return; }
        await serve(visit).ConfigureAwait(false);
    }

    static async Task<Request?> Read(NetworkStream stream, CancellationToken stop)
    {
        var buffer = new byte[HeaderLimit];
        int count = 0, end = -1;
        while (end < 0)
        {
            if (count == buffer.Length) return null;
            int n = await stream.ReadAsync(buffer.AsMemory(count), stop).ConfigureAwait(false);
            if (n == 0) return null;
            count += n;
            end = buffer.AsSpan(0, count).IndexOf("\r\n\r\n"u8);
        }
        var lines = Encoding.Latin1.GetString(buffer, 0, end).Split("\r\n");
        var first = lines[0].Split(' ');
        if (first.Length != 3 || !first[2].StartsWith("HTTP/1.", StringComparison.Ordinal)) return null;
        var headers = new Dictionary<string, string>(StringComparer.OrdinalIgnoreCase);
        foreach (var line in lines.Skip(1))
        {
            int colon = line.IndexOf(':');
            // Repeated headers are ambiguous, so the request is refused.
            if (colon < 1 || !headers.TryAdd(line[..colon], line[(colon + 1)..].Trim())) return null;
        }
        if (headers.ContainsKey("Transfer-Encoding")) return null;
        int length = 0;
        if (headers.TryGetValue("Content-Length", out var size) &&
            (!int.TryParse(size, System.Globalization.NumberStyles.None, null, out length) || length > 256)) return null;
        int start = end + 4;
        if (start + length > buffer.Length) return null;
        while (count < start + length)
        {
            int n = await stream.ReadAsync(buffer.AsMemory(count), stop).ConfigureAwait(false);
            if (n == 0) return null;
            count += n;
        }
        return new(first[0], first[1], headers, Encoding.Latin1.GetString(buffer, start, length));
    }

    // Only scripts and styles are served by name.
    internal static string? TypeOf(string? file) =>
        Path.GetExtension(file) switch { ".js" => "text/javascript; charset=utf-8", ".css" => "text/css; charset=utf-8", _ => null };
}

internal record Request(string Method, string Path, Dictionary<string, string> Headers, string Body);

// One accepted request and the ways to answer it. Limit ends a slow answer. Stop ends when the server does.
internal sealed record Visit(NetworkStream Stream, Request Request, string Address, CancellationToken Limit, CancellationToken Stop)
{
    const string Safety = "Cache-Control: no-store\r\nX-Content-Type-Options: nosniff\r\nReferrer-Policy: same-origin\r\nX-Frame-Options: DENY\r\nCross-Origin-Resource-Policy: same-origin\r\n";

    internal async Task Reply(string status, string type, byte[] body, string extra = "")
    {
        var head = $"HTTP/1.1 {status}\r\nContent-Type: {type}\r\nContent-Length: {body.Length}\r\n{extra}{Safety}Connection: close\r\n\r\n";
        await Stream.WriteAsync(Encoding.Latin1.GetBytes(head), Limit).ConfigureAwait(false);
        await Stream.WriteAsync(body, Limit).ConfigureAwait(false);
        await Stream.FlushAsync(Limit).ConfigureAwait(false);
    }

    internal Task Plain(string status) => Reply(status, "text/plain; charset=utf-8", Encoding.UTF8.GetBytes(status));

    // Keeps the connection open for a feed of events.
    internal Task StartEvents(CancellationToken stop) =>
        Write($"HTTP/1.1 200 OK\r\nContent-Type: text/event-stream\r\n{Safety}Connection: close\r\n\r\nretry: 2000\n\n", stop);

    internal async Task Write(string text, CancellationToken stop)
    {
        using var limit = CancellationTokenSource.CreateLinkedTokenSource(stop);
        limit.CancelAfter(TimeSpan.FromSeconds(8));
        await Stream.WriteAsync(Encoding.UTF8.GetBytes(text), limit.Token).ConfigureAwait(false);
    }
}
