using System.IO;
using System.Net;
using System.Net.Sockets;
using System.Security.Cryptography;
using System.Text;
using System.Text.Json;
using System.Text.RegularExpressions;

namespace VectorCockpit;

// Serves the see-through stream overlay to an OBS Browser source on this PC. Off until switched on.
// Viewers must never learn where the player is, so this class does not pass readings on. It builds a new message
// from the short list in Clean. A reading that is not named there cannot reach the stream.
internal sealed class StreamOverlay : IDisposable
{
    internal const int DefaultPort = 2944;
    const int MaxConnections = 16;
    static readonly TimeSpan Stale = TimeSpan.FromSeconds(2);
    static readonly string Hidden = JsonSerializer.Serialize(new { live = false });

    record Settings(bool On, string Key, bool Ship, bool Speed, bool Alerts, bool Cover = true);

    readonly string path, ui;
    readonly int port;
    readonly StarMapCover map;
    readonly object gate = new();
    Settings settings = new(false, NewKey(), true, true, true);
    string latest = Hidden;
    DateTime shownAt;
    TaskCompletionSource next = Fresh();
    TcpListener? listener;
    CancellationTokenSource? running, viewers;
    string? problem;
    int connections, watching;
    bool disposed;

    internal event Action? Changed;
    internal string? Address { get; private set; }
    internal string? Link => Address == null ? null : $"http://{Address}/{settings.Key}/";

    internal StreamOverlay(string directory, string ui, int port = DefaultPort, StarMapCover? map = null)
    {
        this.map = map ?? new(() => [], _ => false, () => false, () => false, () => 0);
        path = Path.Combine(directory, "stream.json");
        this.ui = ui; this.port = port;
        try
        {
            if (File.Exists(path) && new FileInfo(path).Length < 4096 &&
                JsonSerializer.Deserialize<Settings>(File.ReadAllText(path)) is { Key: { Length: 32 } key } saved && key.All(char.IsAsciiHexDigit))
                settings = saved;
        }
        catch (Exception ex) when (ex is IOException or UnauthorizedAccessException or JsonException) { }
        if (settings.On) lock (gate) Start();
        this.map.Watching = settings.On && settings.Cover;
        this.map.Changed += Covered;
    }

    void Covered()
    {
        lock (gate) Wake();
        Changed?.Invoke();
    }

    static TaskCompletionSource Fresh() => new(TaskCreationOptions.RunContinuationsAsynchronously);
    static string NewKey() => Convert.ToHexString(RandomNumberGenerator.GetBytes(16));

    // ---- Switches used by the main window ----

    internal void Turn(bool on)
    {
        lock (gate)
        {
            if (disposed || on && listener != null) return;
            settings = settings with { On = on };
            Stop();
            problem = null;
            if (on) Start();
            Save();
        }
        if (!on) map.Clear();
        map.Watching = on && settings.Cover;
        Changed?.Invoke();
    }

    // The old link stops working at once, also in an OBS that is already showing it.
    internal void NewLink()
    {
        lock (gate)
        {
            settings = settings with { Key = NewKey() };
            viewers?.Cancel();
            viewers = running == null ? null : CancellationTokenSource.CreateLinkedTokenSource(running.Token);
            Save();
        }
        Changed?.Invoke();
    }

    internal void Choose(bool ship, bool speed, bool alerts, bool cover = true)
    {
        lock (gate)
        {
            settings = settings with { Ship = ship, Speed = speed, Alerts = alerts, Cover = cover };
            // The last message was built for the old choice.
            latest = Hidden;
            Wake();
            Save();
        }
        if (!cover) map.Forget();
        map.Watching = settings.On && cover;
        Changed?.Invoke();
    }

    internal void Cover(bool on) { if (on) map.Hold(); else map.Clear(); }

    internal object Status()
    {
        lock (gate)
            return new
            {
                type = "stream", on = settings.On, link = Link, problem,
                ship = settings.Ship, speed = settings.Speed, alerts = settings.Alerts, watching = watching > 0,
                cover = settings.Cover, covered = map.Showing, keys = map.Names
            };
    }

    // ---- What viewers can see ----

    // The cover is added last, so it also reaches OBS when no readings do.
    internal string Message()
    {
        lock (gate) return With(latest, map.Showing);
    }
    static string With(string values, string? cover) => cover == null ? values : values[..^1] + ",\"cover\":\"" + cover + "\"}";

    internal void Show(JsonElement values)
    {
        lock (gate)
        {
            if (listener == null) return;
            latest = JsonSerializer.Serialize(Clean(values, settings.Ship, settings.Speed, settings.Alerts));
            shownAt = DateTime.UtcNow;
            Wake();
        }
    }

    // The complete list of what can be sent. Each value is read, checked and written again here.
    internal static Dictionary<string, object?> Clean(JsonElement values, bool ship, bool speed, bool alerts)
    {
        var sent = new Dictionary<string, object?> { ["live"] = false };
        if (values.ValueKind != JsonValueKind.Object || !Flag("live", out var live) || !live) return sent;
        sent["live"] = true;

        if (Word("tint", 7) is { } tint && Regex.IsMatch(tint, @"\A#[0-9a-fA-F]{6}\z")) sent["tint"] = tint;
        if (ship)
        {
            Text("ship"); Text("maker");
            Whole("hull", 100); Whole("shields", 100); Whole("spool", 100); Whole("aim", 100);
            if (values.TryGetProperty("faces", out var f) && f.ValueKind == JsonValueKind.Array && f.GetArrayLength() is 1 or 2 or 4)
            {
                var sides = f.EnumerateArray().Select(n => (Ok: n.ValueKind == JsonValueKind.Null || Number(n, 0, 100) != null, Value: (int?)Number(n, 0, 100))).ToArray();
                if (sides.All(n => n.Ok)) sent["faces"] = sides.Select(n => n.Value).ToArray();
            }
            Lean("turn"); Lean("climb", 4); Lean("surge"); Lean("thrust");
            if (Flag("boosting", out var boosting)) sent["boosting"] = boosting;
            if (Flag("standby", out var standby)) sent["standby"] = standby;
            if (Word("phase", 8) is "align" or "travel") sent["phase"] = Word("phase", 8);
        }
        // Marks made-up numbers, so a test is never mistaken for flying.
        if (Flag("sample", out var sample) && sample) sent["sample"] = true;
        // Without a boost reading the panel still shows the speed.
        if (speed) { Whole("speed", 5000); sent["boost"] = null; Whole("boost", 100); }
        // An empty alert tells the page that alerts are on and nothing is wrong.
        if (alerts && values.TryGetProperty("alert", out var a) && a.ValueKind == JsonValueKind.String &&
            a.GetString() is "" or "hit" or "shields" or "hull" or "missile" or "incoming" or "jump") sent["alert"] = a.GetString();
        return sent;

        static double? Number(JsonElement n, double low, double high) =>
            n.ValueKind == JsonValueKind.Number && n.TryGetDouble(out var x) && x >= low && x <= high ? x : null;
        bool Flag(string name, out bool value)
        {
            value = values.TryGetProperty(name, out var v) && v.ValueKind == JsonValueKind.True;
            return value || values.TryGetProperty(name, out v) && v.ValueKind == JsonValueKind.False;
        }
        string? Word(string name, int length) =>
            values.TryGetProperty(name, out var v) && v.ValueKind == JsonValueKind.String && v.GetString() is { Length: > 0 } s && s.Length <= length ? s : null;
        void Text(string name)
        {
            if (Word(name, 40) is { } s && s.All(c => char.IsLetterOrDigit(c) || c is ' ' or '.' or '\'' or '-')) sent[name] = s;
        }
        void Whole(string name, int high)
        {
            if (values.TryGetProperty(name, out var v) && Number(v, 0, high) is { } n) sent[name] = (int)Math.Round(n);
        }
        // Rough steps for the climb, or speed and angle together would give the vertical speed.
        void Lean(string name, int steps = 100)
        {
            if (values.TryGetProperty(name, out var v) && Number(v, -1.25, 1.25) is { } n) sent[name] = Math.Round(n * steps) / steps;
        }
    }

    void Wake() { var waiting = next; next = Fresh(); waiting.TrySetResult(); }

    // ---- Listening, on this PC only ----

    void Start()
    {
        var made = new TcpListener(IPAddress.Loopback, port) { ExclusiveAddressUse = true };
        try { made.Start(8); }
        catch (SocketException)
        {
            made.Dispose();
            problem = $"Port {port} is in use by another program.";
            return;
        }
        listener = made;
        Address = made.LocalEndpoint.ToString();
        latest = Hidden;
        running = new();
        viewers = CancellationTokenSource.CreateLinkedTokenSource(running.Token);
        _ = Accept(made, Address!, running.Token);
    }

    void Stop()
    {
        running?.Cancel();
        running = viewers = null;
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
            if (Interlocked.Increment(ref connections) > MaxConnections)
            {
                Interlocked.Decrement(ref connections);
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

    async Task Serve(TcpClient client, string address, CancellationToken stop)
    {
        client.NoDelay = true;
        var stream = client.GetStream();
        using var limit = CancellationTokenSource.CreateLinkedTokenSource(stop);
        limit.CancelAfter(TimeSpan.FromSeconds(10));
        var request = await DeviceScreen.Read(stream, limit.Token).ConfigureAwait(false);
        Task Plain(string status) => DeviceScreen.Reply(stream, status, "text/plain; charset=utf-8", Encoding.UTF8.GetBytes(status), limit.Token);
        if (request == null) { await Plain("400 Bad Request"); return; }
        // A website open in the player's browser cannot reach this through a borrowed host name.
        if (!request.Headers.TryGetValue("Host", out var host) || host != address) { await Plain("421 Misdirected Request"); return; }
        if (request.Method != "GET") { await Plain("405 Method Not Allowed"); return; }
        string key;
        CancellationToken ended;
        lock (gate) { key = settings.Key; ended = viewers?.Token ?? new(true); }
        var asked = request.Path;
        if (asked.Length < 34 || asked[0] != '/' || asked[33] != '/' ||
            !CryptographicOperations.FixedTimeEquals(Encoding.Latin1.GetBytes(asked[1..33]), Encoding.Latin1.GetBytes(key))) { await Plain("404 Not Found"); return; }
        var name = asked[34..];
        if (name == "events") { await Stream(stream, ended); return; }
        var page = Path.Combine(ui, "stream.html");
        if (!File.Exists(page)) { await Plain("404 Not Found"); return; }
        var html = await File.ReadAllTextAsync(page, limit.Token).ConfigureAwait(false);
        if (name == "") { await DeviceScreen.Reply(stream, "200 OK", "text/html; charset=utf-8", Encoding.UTF8.GetBytes(html), limit.Token); return; }
        // Only the files the overlay page itself names.
        var type = Path.GetExtension(name) switch { ".js" => "text/javascript; charset=utf-8", ".css" => "text/css; charset=utf-8", _ => null };
        if (type == null || !Regex.Matches(html, "(?:src|href)=\"([a-z]+\\.(?:js|css))\"").Any(m => m.Groups[1].Value == name)) { await Plain("404 Not Found"); return; }
        await DeviceScreen.Reply(stream, "200 OK", type, await File.ReadAllBytesAsync(Path.Combine(ui, name), limit.Token).ConfigureAwait(false), limit.Token);
    }

    // Sends the newest values only. When the main window stops sending, viewers see nothing instead of old numbers.
    async Task Stream(NetworkStream stream, CancellationToken stop)
    {
        Interlocked.Increment(ref watching);
        Changed?.Invoke();
        try
        {
            await DeviceScreen.Write(stream, $"HTTP/1.1 200 OK\r\nContent-Type: text/event-stream\r\n{DeviceScreen.Safety}Connection: close\r\n\r\nretry: 2000\n\n", stop).ConfigureAwait(false);
            string? sent = null, over = null;
            while (true)
            {
                string now;
                Task waiting;
                lock (gate)
                {
                    if (DateTime.UtcNow - shownAt > Stale) latest = Hidden;
                    now = latest; waiting = next.Task;
                }
                var cover = map.Showing;
                await DeviceScreen.Write(stream, ReferenceEquals(now, sent) && cover == over ? "event: ping\ndata: 1\n\n" : $"data: {With(now, cover)}\n\n", stop).ConfigureAwait(false);
                sent = now; over = cover;
                await Task.WhenAny(waiting, Task.Delay(1000, stop)).ConfigureAwait(false);
                stop.ThrowIfCancellationRequested();
            }
        }
        finally
        {
            Interlocked.Decrement(ref watching);
            if (!disposed) Changed?.Invoke();
        }
    }

    void Save()
    {
        try
        {
            Directory.CreateDirectory(Path.GetDirectoryName(path)!);
            File.WriteAllText(path, JsonSerializer.Serialize(settings));
        }
        catch (Exception ex) when (ex is IOException or UnauthorizedAccessException) { problem = "Could not save the stream settings."; }
    }

    public void Dispose()
    {
        map.Changed -= Covered;
        lock (gate) { disposed = true; Stop(); }
    }
}
