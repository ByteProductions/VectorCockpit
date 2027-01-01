using System.IO;
using System.Net;
using System.Net.NetworkInformation;
using System.Net.Sockets;
using System.Security.Cryptography;
using System.Text;
using System.Text.Json;

namespace VectorCockpit;

// Shows the dash in the browser of the player's own phone, tablet or second PC on the home network.
// A paired device can also press the dash's game buttons. This class only passes a press on: the PC runs it
// through the same checks as its own buttons. Off until switched on. Each device is paired with a short-lived
// code shown on this PC. Traffic is plain HTTP and is accepted from private addresses only.
internal sealed class DeviceScreen : IDisposable
{
    internal const int DefaultPort = 2943;
    const int MaxDevices = 10, MaxConnections = 48, HeaderLimit = 8192;
    const string Letters = "ABCDEFGHJKMNPQRSTVWXYZ23456789";
    static readonly TimeSpan CodeLife = TimeSpan.FromMinutes(5);

    internal record Device(string Id, string Name, string Key, string Added);
    record Settings(bool On, Device[] Devices);
    record State(int Source, string Mode, int Connection, string? Frame, string? Actions, string? Notice, long Said);
    internal record Press(int Connection, string Name, uint Hold, bool Suit);

    readonly string path, ui;
    readonly IPAddress? testAddress;
    readonly int port;
    readonly object gate = new();
    readonly Dictionary<string, List<CancellationTokenSource>> open = new();
    Settings settings = new(false, []);
    State state = new(1, "Demo", 0, null, null, null, 0);
    string? keys;
    TaskCompletionSource next = Fresh();
    TcpListener? listener;
    CancellationTokenSource? running;
    string? code;
    DateTime codeEnds;
    int misses, connections;
    bool disposed;

    internal event Action? Changed;
    internal event Action<Press>? Pressed;
    internal string? Problem { get; private set; }
    internal string? Address { get; private set; }

    internal DeviceScreen(string directory, string ui, IPAddress? testAddress = null, int port = DefaultPort)
    {
        path = Path.Combine(directory, "devices.json");
        this.ui = ui; this.testAddress = testAddress; this.port = port;
        try
        {
            if (File.Exists(path) && new FileInfo(path).Length < 65536 &&
                JsonSerializer.Deserialize<Settings>(File.ReadAllText(path)) is { Devices: not null } saved)
                settings = saved with { Devices = saved.Devices.Where(d => d is { Id: not null, Name: not null, Key: not null }).Take(MaxDevices).ToArray() };
        }
        catch (Exception ex) when (ex is IOException or UnauthorizedAccessException or JsonException) { }
        NetworkChange.NetworkAddressChanged += NetworkMoved;
        if (settings.On) lock (gate) Start();
    }

    static TaskCompletionSource Fresh() => new(TaskCreationOptions.RunContinuationsAsynchronously);
    static string Hash(string token) => Convert.ToHexString(SHA256.HashData(Encoding.UTF8.GetBytes(token)));

    // ---- Switches used by the main window ----

    internal void Turn(bool on)
    {
        lock (gate)
        {
            if (disposed) return;
            settings = settings with { On = on };
            Stop();
            Problem = null;
            if (on) Start();
            Save();
        }
        Changed?.Invoke();
    }

    internal void Remove(string id)
    {
        lock (gate)
        {
            settings = settings with { Devices = settings.Devices.Where(d => d.Id != id).ToArray() };
            if (open.TryGetValue(id, out var streams)) foreach (var s in streams.ToArray()) s.Cancel();
            Save();
        }
        Changed?.Invoke();
    }

    // A code works only while the pairing window is open.
    internal void ShowCode(bool visible)
    {
        lock (gate)
        {
            if (!visible) { code = null; return; }
            if (code != null && DateTime.UtcNow < codeEnds - TimeSpan.FromMinutes(1)) return;
            code = RandomNumberGenerator.GetString(Letters, 8);
            codeEnds = DateTime.UtcNow + CodeLife;
            misses = 0;
        }
    }

    internal object Status()
    {
        lock (gate)
            return new
            {
                type = "devices", on = settings.On, address = Address, problem = Problem,
                code = listener == null ? null : code,
                full = settings.Devices.Length >= MaxDevices,
                devices = settings.Devices.Select(d => new { id = d.Id, name = d.Name, added = d.Added, online = open.ContainsKey(d.Id) }).ToArray()
            };
    }

    // ---- Readings to show ----

    internal void Source(string mode, int connection)
    {
        lock (gate) { state = new(state.Source + 1, mode, connection, null, null, null, state.Said); Wake(); }
    }

    // Only readings, the action list and the game's answers are forwarded. Link details stay on this PC.
    internal void Publish(string json, int connection)
    {
        bool Is(string type) => json.StartsWith($"{{\"connection\":{connection},\"payload\":{{\"type\":\"{type}\",", StringComparison.Ordinal);
        bool frame = Is("frame"), actions = Is("actions");
        if (!frame && !actions && !Is("notice")) return;
        lock (gate)
        {
            if (connection != state.Connection) return;
            state = frame ? state with { Frame = json } : actions ? state with { Actions = json } : state with { Notice = json, Said = state.Said + 1 };
            Wake();
        }
    }

    // The Flight buttons chosen on this PC. Only control names pass, so nothing else can ride along.
    internal void ShowKeys(IEnumerable<string?> names)
    {
        var list = names.Where(n => n is { Length: > 0 and <= 32 } && n.All(char.IsAsciiLetterOrDigit)).Distinct().Take(7).ToArray();
        lock (gate) { keys = JsonSerializer.Serialize(new { type = "flightKeys", keys = list }); Wake(); }
    }

    void Wake() { var waiting = next; next = Fresh(); waiting.TrySetResult(); }

    // ---- Listening ----

    static bool Private(IPAddress ip)
    {
        if (ip.AddressFamily != AddressFamily.InterNetwork) return false;
        var b = ip.GetAddressBytes();
        return b[0] == 10 || b[0] == 172 && b[1] is >= 16 and < 32 || b[0] == 192 && b[1] == 168;
    }

    // The Ethernet or Wi-Fi address that has a router. This leaves out VPNs and virtual switches.
    static IPAddress? HomeAddress()
    {
        try
        {
            return NetworkInterface.GetAllNetworkInterfaces()
                .Where(n => n.OperationalStatus == OperationalStatus.Up &&
                    n.NetworkInterfaceType is NetworkInterfaceType.Ethernet or NetworkInterfaceType.GigabitEthernet or NetworkInterfaceType.Wireless80211)
                .Select(n => n.GetIPProperties())
                .Where(p => p.GatewayAddresses.Any(g => Private(g.Address)))
                .SelectMany(p => p.UnicastAddresses).Select(a => a.Address).FirstOrDefault(Private);
        }
        catch (NetworkInformationException) { return null; }
    }

    void NetworkMoved(object? sender, EventArgs e)
    {
        lock (gate)
        {
            if (disposed || !settings.On || testAddress != null) return;
            var now = HomeAddress();
            if (listener != null && now is not null && Address == $"{now}:{port}") return;
            Stop();
            Problem = null;
            Start();
        }
        Changed?.Invoke();
    }

    void Start()
    {
        var ip = testAddress ?? HomeAddress();
        if (ip == null) { Problem = "No home network found. Connect this PC to your router or Wi-Fi."; return; }
        var made = new TcpListener(ip, port) { ExclusiveAddressUse = true };
        try { made.Start(16); }
        catch (SocketException)
        {
            made.Dispose();
            Problem = $"Port {port} is in use by another program.";
            return;
        }
        listener = made;
        Address = made.LocalEndpoint.ToString();
        running = new();
        _ = Accept(made, Address!, running.Token);
    }

    void Stop()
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
            var from = (client.Client.RemoteEndPoint as IPEndPoint)?.Address;
            bool allowed = from != null && (Private(from) || testAddress != null && IPAddress.IsLoopback(from));
            if (!allowed || Interlocked.Increment(ref connections) > MaxConnections)
            {
                if (allowed) Interlocked.Decrement(ref connections);
                client.Dispose();
                continue;
            }
            _ = Task.Run(async () =>
            {
                try { using (client) await Serve(client, address, stop).ConfigureAwait(false); }
                catch (Exception ex) when (ex is IOException or SocketException or OperationCanceledException or ObjectDisposedException or UnauthorizedAccessException) { }
                finally { Interlocked.Decrement(ref connections); }
            }, CancellationToken.None);
        }
    }

    // ---- One request per connection ----

    internal record Request(string Method, string Path, Dictionary<string, string> Headers, string Body);

    internal static async Task<Request?> Read(NetworkStream stream, CancellationToken stop)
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

    internal static async Task Reply(NetworkStream stream, string status, string type, byte[] body, CancellationToken stop, string extra = "")
    {
        var head = $"HTTP/1.1 {status}\r\nContent-Type: {type}\r\nContent-Length: {body.Length}\r\n{extra}{Safety}Connection: close\r\n\r\n";
        await stream.WriteAsync(Encoding.Latin1.GetBytes(head), stop).ConfigureAwait(false);
        await stream.WriteAsync(body, stop).ConfigureAwait(false);
        await stream.FlushAsync(stop).ConfigureAwait(false);
    }
    internal const string Safety = "Cache-Control: no-store\r\nX-Content-Type-Options: nosniff\r\nReferrer-Policy: same-origin\r\nX-Frame-Options: DENY\r\nCross-Origin-Resource-Policy: same-origin\r\n";

    async Task Serve(TcpClient client, string address, CancellationToken stop)
    {
        client.NoDelay = true;
        var stream = client.GetStream();
        using var limit = CancellationTokenSource.CreateLinkedTokenSource(stop);
        limit.CancelAfter(TimeSpan.FromSeconds(10));
        var request = await Read(stream, limit.Token).ConfigureAwait(false);
        Task Plain(string status) => Reply(stream, status, "text/plain; charset=utf-8", Encoding.UTF8.GetBytes(status), limit.Token);
        if (request == null) { await Plain("400 Bad Request"); return; }
        // A page on another site cannot reach this one through a borrowed host name.
        if (!request.Headers.TryGetValue("Host", out var host) || host != address) { await Plain("421 Misdirected Request"); return; }

        if (request.Method == "POST" && request.Path == "/pair")
        {
            if (request.Headers.TryGetValue("Origin", out var origin) && origin != "http://" + address) { await Plain("403 Forbidden"); return; }
            var typed = request.Body.StartsWith("code=", StringComparison.Ordinal) ? request.Body[5..] : "";
            var token = Pair(typed.Trim().ToUpperInvariant(), NameOf(request.Headers.GetValueOrDefault("User-Agent") ?? ""), out var why);
            if (token == null) { await PairPage(stream, "", why, limit.Token); return; }
            await Reply(stream, "303 See Other", "text/plain", [], limit.Token,
                $"Location: /\r\nSet-Cookie: vector={token}; Path=/; Max-Age=31536000; HttpOnly; SameSite=Strict\r\n");
            Changed?.Invoke();
            return;
        }
        if (request.Method == "POST" && request.Path == "/tap")
        {
            if (Known(request.Headers.GetValueOrDefault("Cookie") ?? "") == null) { await Plain("401 Unauthorized"); return; }
            // A browser always names the page a press came from. Only this dash may send one.
            if (request.Headers.GetValueOrDefault("Origin") != "http://" + address) { await Plain("403 Forbidden"); return; }
            if (request.Headers.GetValueOrDefault("Content-Type")?.Split(';')[0].Trim() != "application/json") { await Plain("415 Unsupported Media Type"); return; }
            if (ReadPress(request.Body) is not { } press) { await Plain("400 Bad Request"); return; }
            bool current;
            lock (gate) current = state.Mode == "Live" && state.Connection == press.Connection;
            if (!current) { await Plain("409 Conflict"); return; }
            Pressed?.Invoke(press);
            await Reply(stream, "204 No Content", "text/plain", [], limit.Token);
            return;
        }
        if (request.Method != "GET") { await Plain("405 Method Not Allowed"); return; }
        // The home screen icon and name hold nothing private, and phones fetch them without the cookie.
        if (request.Path == "/app.webmanifest")
        {
            await Reply(stream, "200 OK", "application/manifest+json", Encoding.UTF8.GetBytes(Manifest), limit.Token);
            return;
        }
        if (request.Path is "/icon-180.png" or "/icon-192.png" or "/icon-512.png")
        {
            await Reply(stream, "200 OK", "image/png", await File.ReadAllBytesAsync(Path.Combine(ui, request.Path[1..]), limit.Token).ConfigureAwait(false), limit.Token);
            return;
        }
        var device = Known(request.Headers.GetValueOrDefault("Cookie") ?? "");
        bool apple = NameOf(request.Headers.GetValueOrDefault("User-Agent") ?? "").StartsWith("iP", StringComparison.Ordinal);
        if (request.Path.StartsWith("/pair/", StringComparison.Ordinal))
        {
            // An Apple home screen icon keeps the address it was added from, so a connected device goes straight on.
            if (device != null) { await Reply(stream, "303 See Other", "text/plain", [], limit.Token, "Location: /\r\n"); return; }
            var given = request.Path[6..];
            await PairPage(stream, given.Length == 8 && given.All(Letters.Contains) ? given : "", "", limit.Token, apple);
            return;
        }
        if (device == null)
        {
            if (request.Path == "/") await PairPage(stream, "", "", limit.Token, apple); else await Plain("401 Unauthorized");
            return;
        }
        if (request.Path == "/events") { await Stream(stream, device, stop); return; }
        if (request.Path == "/")
        {
            var page = Page(await File.ReadAllTextAsync(Path.Combine(ui, "index.html"), limit.Token).ConfigureAwait(false));
            await Reply(stream, "200 OK", "text/html; charset=utf-8", Encoding.UTF8.GetBytes(page), limit.Token);
            return;
        }
        // Only names already in the ui folder match, so a path cannot leave it.
        var file = Directory.EnumerateFiles(ui).FirstOrDefault(f => "/" + Path.GetFileName(f) == request.Path);
        var type = Path.GetExtension(file) switch { ".js" => "text/javascript; charset=utf-8", ".css" => "text/css; charset=utf-8", _ => null };
        if (file == null || type == null) { await Plain("404 Not Found"); return; }
        await Reply(stream, "200 OK", type, await File.ReadAllBytesAsync(file, limit.Token).ConfigureAwait(false), limit.Token);
    }

    static Press? ReadPress(string body)
    {
        try
        {
            using var doc = JsonDocument.Parse(body);
            var m = doc.RootElement;
            if (m.ValueKind != JsonValueKind.Object || !m.TryGetProperty("connection", out var c) || c.ValueKind != JsonValueKind.Number || !c.TryGetInt32(out var connection) ||
                !m.TryGetProperty("name", out var n) || n.ValueKind != JsonValueKind.String || n.GetString() is not { Length: > 0 and <= 96 } name ||
                !name.All(x => char.IsAsciiLetterOrDigit(x) || x is '_' or '-' or '.')) return null;
            uint hold = 0;
            if (m.TryGetProperty("hold", out var h) && (h.ValueKind != JsonValueKind.Number || !h.TryGetUInt32(out hold) || hold > 10000)) return null;
            return new(connection, name, hold, m.TryGetProperty("suit", out var s) && s.ValueKind == JsonValueKind.True);
        }
        catch (JsonException) { return null; }
    }

    const string Manifest = """
        {"name":"Vector Cockpit","short_name":"Vector","id":"/","start_url":"/","scope":"/","display":"standalone","background_color":"#040b12","theme_color":"#040b12",
        "icons":[{"src":"/icon-192.png","sizes":"192x192","type":"image/png"},{"src":"/icon-512.png","sizes":"512x512","type":"image/png"}]}
        """;
    const string HomeScreen = """
        <link rel="apple-touch-icon" href="/icon-180.png"><link rel="icon" href="/icon-192.png"><meta name="theme-color" content="#040b12">
        <meta name="mobile-web-app-capable" content="yes"><meta name="apple-mobile-web-app-capable" content="yes">
        <meta name="apple-mobile-web-app-title" content="Vector"><meta name="apple-mobile-web-app-status-bar-style" content="black">

        """;

    // The same page as the desktop, plus the feed script. It can connect only back to this PC.
    internal static string Page(string html)
    {
        const string script = "<script defer src=\"flight.js\"></script>";
        int from = html.IndexOf("connect-src ", StringComparison.Ordinal), to = html.IndexOf("; base-uri", StringComparison.Ordinal);
        if (from < 0 || to < from || !html.Contains(script)) throw new IOException("The page does not match this version.");
        return (html[..from] + "connect-src 'self'; manifest-src 'self'" + html[to..])
            // Ship warnings are spoken on the PC only, so a device may not play sound at all.
            .Replace("media-src 'self'; ", "")
            .Replace(script, HomeScreen + "<link rel=\"manifest\" href=\"/app.webmanifest\">\n<link rel=\"stylesheet\" href=\"remote.css\">\n<script defer src=\"remote.js\"></script>\n" + script)
            .Replace("content=\"width=device-width,initial-scale=1\"", "content=\"width=device-width,initial-scale=1,viewport-fit=cover\"");
    }

    static Task PairPage(NetworkStream stream, string given, string problem, CancellationToken stop, bool apple = false)
    {
        // Both values come from fixed text or the code alphabet, never from the request as sent.
        var html = $$"""
            <!doctype html><html lang="en"><head><meta charset="utf-8"><meta name="viewport" content="width=device-width,initial-scale=1"><title>Vector Cockpit</title>{{HomeScreen}}
            <style>*{box-sizing:border-box}body{margin:0;min-height:100vh;display:grid;place-items:center;background:#040b12;color:#e6f3ff;font:17px system-ui,sans-serif;padding:24px}
            form{width:100%;max-width:360px}h1{font-size:22px;color:#66dafa;margin:0 0 12px}p{color:#96acbe;line-height:1.5;margin:0 0 18px}.bad{color:#ffbf64}.tip{border-left:3px solid #66dafa;padding-left:12px}@media(display-mode:standalone){.tip{display:none} }
            input,button{width:100%;height:54px;font:inherit;border-radius:4px;border:1px solid #2b5261;background:#0b1a25;color:inherit;margin-bottom:12px}
            input{text-align:center;letter-spacing:.3em;text-transform:uppercase;font-size:22px}button{background:#66dafa;color:#07151e;font-weight:600}</style></head><body>
            <form method="post" action="/pair"><h1>Vector Cockpit</h1>
            <p>{{(given.Length > 0 ? "Use the dash on this device? It shows your readings and can press ship buttons in the game." : "On your PC, open Display settings, then Phone or tablet. Scan the code there, or type it here.")}}</p>
            {{(problem.Length > 0 ? $"<p class=\"bad\">{problem}</p>" : "")}}
            <input name="code" value="{{given}}" maxlength="8" autocomplete="off" autocapitalize="characters" spellcheck="false" aria-label="Code" required><button>Connect this device</button>
            {{(apple ? "<p class=\"tip\"><b>Want it as an app?</b> Before you connect, tap Share, then Add to Home Screen. Open the new icon and connect there.</p>" : "")}}</form></body></html>
            """;
        return Reply(stream, problem.Length > 0 ? "403 Forbidden" : "200 OK", "text/html; charset=utf-8", Encoding.UTF8.GetBytes(html), stop,
            "Content-Security-Policy: default-src 'none'; style-src 'unsafe-inline'; img-src 'self'; form-action 'self'; base-uri 'none'; frame-ancestors 'none'\r\n");
    }

    string? Pair(string typed, string name, out string why)
    {
        why = "";
        bool changed = false;
        try
        {
            lock (gate)
            {
                if (code == null || DateTime.UtcNow >= codeEnds) { why = "No code is open. Open Phone or tablet on your PC for a new one."; return null; }
                if (!CryptographicOperations.FixedTimeEquals(Encoding.UTF8.GetBytes(typed), Encoding.UTF8.GetBytes(code)))
                {
                    why = "That code did not match. Check the code on your PC.";
                    if (++misses >= 10) { code = null; changed = true; }
                    return null;
                }
                if (settings.Devices.Length >= MaxDevices) { why = "Ten devices are already connected. Remove one on your PC."; return null; }
                code = null;
                var token = Convert.ToHexString(RandomNumberGenerator.GetBytes(32));
                // Only a hash is stored, so the saved file cannot be used to connect.
                settings = settings with { Devices = [.. settings.Devices, new(Guid.NewGuid().ToString("N"), name, Hash(token), DateTime.Now.ToString("yyyy-MM-dd"))] };
                Save();
                return token;
            }
        }
        finally { if (changed) Changed?.Invoke(); }
    }

    Device? Known(string cookies)
    {
        var token = cookies.Split(';').Select(c => c.Trim()).FirstOrDefault(c => c.StartsWith("vector=", StringComparison.Ordinal))?[7..];
        if (token is not { Length: 64 }) return null;
        var hash = Encoding.ASCII.GetBytes(Hash(token));
        lock (gate) return settings.Devices.FirstOrDefault(d => CryptographicOperations.FixedTimeEquals(hash, Encoding.UTF8.GetBytes(d.Key)));
    }

    internal static string NameOf(string agent) =>
        agent.Contains("iPhone") ? "iPhone" : agent.Contains("iPad") ? "iPad" :
        agent.Contains("Android") ? agent.Contains("Mobile") ? "Android phone" : "Android tablet" :
        agent.Contains("Windows") ? "Windows PC" : agent.Contains("Macintosh") ? "iPad or Mac" : agent.Contains("Linux") ? "Linux device" : "Device";

    // Sends the newest state. A slow device skips readings instead of falling behind.
    async Task Stream(NetworkStream stream, Device device, CancellationToken stop)
    {
        using var ended = CancellationTokenSource.CreateLinkedTokenSource(stop);
        lock (gate)
        {
            // It may have been removed since its cookie was checked.
            if (settings.Devices.All(d => d.Id != device.Id)) return;
            if (!open.TryGetValue(device.Id, out var streams)) open[device.Id] = streams = [];
            streams.Add(ended);
        }
        Changed?.Invoke();
        try
        {
            await Write(stream, $"HTTP/1.1 200 OK\r\nContent-Type: text/event-stream\r\n{Safety}Connection: close\r\n\r\nretry: 2000\n\n", ended.Token).ConfigureAwait(false);
            int source = 0;
            string? frame = null, actions = null, chosen = null;
            // Answers given before this device joined are not repeated to it.
            long said;
            lock (gate) said = state.Said;
            while (true)
            {
                State now;
                Task waiting;
                string? picked;
                lock (gate) { now = state; picked = keys; waiting = next.Task; }
                var text = new StringBuilder();
                if (now.Source != source)
                {
                    frame = actions = null;
                    text.Append("data: ").Append(JsonSerializer.Serialize(new { type = "source", mode = now.Mode, connection = now.Connection })).Append("\n\n");
                }
                void Add(string? item) { if (item != null) text.Append("data: ").Append(item).Append("\n\n"); }
                if (!ReferenceEquals(picked, chosen)) Add(picked);
                if (!ReferenceEquals(now.Actions, actions)) Add(now.Actions);
                if (!ReferenceEquals(now.Frame, frame)) Add(now.Frame);
                if (now.Said != said) Add(now.Notice);
                source = now.Source; actions = now.Actions; frame = now.Frame; said = now.Said; chosen = picked;
                if (text.Length == 0) text.Append("event: ping\ndata: 1\n\n");
                await Write(stream, text.ToString(), ended.Token).ConfigureAwait(false);
                await Task.WhenAny(waiting, Task.Delay(2000, ended.Token)).ConfigureAwait(false);
                ended.Token.ThrowIfCancellationRequested();
            }
        }
        finally
        {
            lock (gate)
                if (open.TryGetValue(device.Id, out var streams) && streams.Remove(ended) && streams.Count == 0) open.Remove(device.Id);
            if (!disposed) Changed?.Invoke();
        }
    }

    internal static async Task Write(NetworkStream stream, string text, CancellationToken stop)
    {
        using var limit = CancellationTokenSource.CreateLinkedTokenSource(stop);
        limit.CancelAfter(TimeSpan.FromSeconds(8));
        await stream.WriteAsync(Encoding.UTF8.GetBytes(text), limit.Token).ConfigureAwait(false);
    }

    void Save()
    {
        try
        {
            Directory.CreateDirectory(Path.GetDirectoryName(path)!);
            File.WriteAllText(path, JsonSerializer.Serialize(settings));
        }
        catch (Exception ex) when (ex is IOException or UnauthorizedAccessException) { Problem = "Could not save the device list."; }
    }

    public void Dispose()
    {
        NetworkChange.NetworkAddressChanged -= NetworkMoved;
        lock (gate) { disposed = true; code = null; Stop(); }
    }
}
