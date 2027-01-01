using System.IO;
using System.Text.Json;

namespace VectorCockpit;

// The one connection to the game, shared by the main window and its pop-outs.
internal sealed class GameLink(string directory, int port, string? testProfile, StarMapCover? map) : IDisposable
{
    readonly SavedLink saved = new(directory);
    Telemetry? session;

    internal string Mode { get; private set; } = "Demo";
    internal int Connection { get; private set; }
    internal bool Open => session != null;
    internal object? Catalog => session?.LastCatalog;

    internal event Action<string,int>? Changed;
    internal event Action<string,int>? Received;
    internal event Action<object>? Reported;
    internal event Action<int,int>? CatalogRead;

    void Change(string mode,int connection)
    {
        Mode=mode;
        Connection=connection;
        Changed?.Invoke(mode,connection);
    }

    internal void Report(string info = "", bool startup = false, bool stored = false) =>
        Reported?.Invoke(new { type="link", version=Updates.Current.ToString(3), saved=saved.Exists, buttons=saved.RememberedButtons, info, startup, stored, options=CounterKeys.Options,
            hints=startup?KeyHints.Read(testProfile):null });

    internal void Forget()
    {
        try { saved.Forget(); saved.SetButtons(false); Report("Saved link forgotten."); }
        catch(Exception ex) when(SavedLink.StorageFailure(ex)) { Report("Could not forget the saved link."); }
    }

    internal void Demo(int connection)
    {
        Dispose();
        Change("Demo",connection);
    }

    internal Task Inspect() => session?.InspectAsync() ?? Task.CompletedTask;

    // A tap meant for an earlier connection is dropped.
    internal Task Tap(int connection,string name,uint hold,bool suit) =>
        session!=null&&connection==Connection ? session.TriggerAsync(name,hold,suit) : Task.CompletedTask;

    internal async Task Connect(JsonElement m)
    {
        Dispose();
        var connection = m.GetProperty("connection").GetInt32();
        Change("Connecting",connection);
        void Send(object payload) => Received?.Invoke(JsonSerializer.Serialize(new { connection, payload }),connection);
        void Refuse(string message)
        {
            Change("Offline",connection);
            Send(new { type = "offline", message });
        }
        bool reuse = m.GetProperty("reuse").GetBoolean();
        bool remember = !reuse && m.GetProperty("remember").GetBoolean();
        bool restore = reuse && m.TryGetProperty("restore",out var auto) && auto.GetBoolean();
        bool controls = restore ? saved.RememberedButtons : m.GetProperty("controls").GetBoolean();
        bool persistButtons = controls && m.TryGetProperty("rememberButtons",out var persist) && persist.GetBoolean();
        string phrase;
        try { phrase = reuse ? saved.Read() : m.GetProperty("passphrase").GetString() ?? ""; }
        catch(Exception ex) when(SavedLink.StorageFailure(ex))
        {
            Refuse("Cannot read the saved link. Paste a new passphrase.");
            return;
        }
        if (phrase.Length is 0 or > 128 || phrase.Trim() != phrase || phrase.Any(c => c < 32 || c > 126))
        {
            Refuse("Invalid passphrase format.");
            return;
        }
        var next = session = new Telemetry(phrase, Send, port){
            Map=map,
            Journal=m.TryGetProperty("journal",out var journal) && journal.ValueKind==JsonValueKind.True
                ? new GameJournal(testProfile==null ? GameJournal.LivePath : Path.Combine(testProfile,"Game.log")) : null
        };
        if(controls&&ReadKeys(m) is {Valid:true} keys)next.Keys=keys;
        if(testProfile!=null)next.KeyTap=key=>"Test key "+key;
        next.CatalogRead += (count, counters) =>
        {
            if(session==next)CatalogRead?.Invoke(count,counters);
        };
        next.Connected += () =>
        {
            if(session != next) return;
            Change("Live",connection);
            if(restore||(!reuse&&!remember))return;
            try {
                if(remember)saved.Remember(phrase);
                saved.SetButtons(persistButtons);
                Report(persistButtons?"Saved link · game buttons remembered.":"Saved link · read-only on startup.",stored:true);
            }
            catch(Exception ex) when(SavedLink.StorageFailure(ex)) { Report("Connected, but Windows could not save the link."); }
        };
        await next.RunAsync(controls);
        if (session == next)
        {
            session = null;
            Change("Offline",connection);
            next.Dispose();
        }
    }

    static CounterKeys? ReadKeys(JsonElement m)
    {
        if(!m.TryGetProperty("keys",out var keys))return null;
        var power=keys.TryGetProperty("power",out var bindings) && bindings.ValueKind==JsonValueKind.Object
            ? bindings.Deserialize<Dictionary<string,string>>() : null;
        return new CounterKeys(keys.GetProperty("decoy").GetString()??"",keys.GetProperty("noise").GetString()??"",power);
    }

    public void Dispose()
    {
        session?.Dispose();
        session=null;
    }
}
