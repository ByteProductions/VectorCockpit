using System.Runtime.InteropServices;

namespace VectorCockpit;

// Decides when the stream is covered. The game does not say that its star map is open, so this watches the map's own
// key while the game is in front. When it cannot be sure the map is closed, the cover stays until it is cleared.
// It reads the state of the map key, Escape, F1 and the modifiers only. Nothing is recorded and no input is changed.
internal sealed class StarMapCover : IDisposable
{
    const int Escape = 27, F1 = 112;
    // The map takes a moment to leave the screen.
    const int Leaving = 1000;

    readonly Func<int[]> keys;
    readonly Func<int, bool> tapped;
    readonly Func<bool> front, modified;
    readonly Func<long> clock;
    readonly object gate = new();
    bool open, sure, held, asked;
    long leaves;
    string? shown;
    Thread? watching;
    volatile bool stopped;

    internal event Action? Changed;
    // "map", "hold" when covered by hand, or null.
    internal string? Showing { get { lock (gate) return shown; } }

    internal StarMapCover(Func<int[]> keys, Func<int, bool> tapped, Func<bool> front, Func<bool> modified, Func<long> clock)
    {
        this.keys = keys; this.tapped = tapped; this.front = front; this.modified = modified; this.clock = clock;
    }

    internal static StarMapCover Live(Func<int[]> keys)
    {
        var map = new StarMapCover(keys, Tapped, CounterKeys.GameInFront, () => new[] { 16, 17, 18, 91, 92 }.Any(k => GetAsyncKeyState(k) < 0), () => Environment.TickCount64);
        map.watching = new Thread(() =>
        {
            while (!map.stopped) { map.Poll(); Thread.Sleep(15); }
        }) { IsBackground = true, Name = "Star map key" };
        map.watching.Start();
        return map;
    }

    internal bool Watching { get; set; } = true;
    internal string[] Names => keys().Select(k => k >= F1 ? "F" + (k - 111) : ((char)k).ToString()).ToArray();

    internal void Poll() => Update(() =>
    {
        if (!Watching) return;
        // Every key is read each time, so a press made elsewhere is not found later.
        var map = keys().Count(k => tapped(k)) > 0;
        var escape = tapped(Escape);
        var other = !keys().Contains(F1) && tapped(F1);
        if (!map && !escape && !other || !front()) return;
        if (modified() || other) sure = false;
        else if (map) Toggle();
        else Close();
    });

    void Toggle()
    {
        if (!open) { open = sure = true; leaves = 0; }
        else if (!sure) sure = true;
        else Close();
    }
    void Close()
    {
        if (!open) return;
        open = false;
        leaves = clock() + Leaving;
    }

    internal void Hold() => Update(() => held = true);
    internal void Clear() => Update(() => { open = held = asked = false; leaves = 0; });
    // Vector's own Star map button: cover first, and trust a closed map only when the game took the command.
    internal void Ask() => Update(() => { if (!Watching) return; asked = !open; if (!open) Toggle(); });
    internal void Answer(bool taken) => Update(() =>
    {
        if (!Watching) return;
        if (!taken) sure = false;
        else if (!asked && open) Toggle();
        asked = false;
    });
    internal void Forget() => Update(() => { open = false; leaves = 0; });

    void Update(Action change)
    {
        bool different;
        lock (gate)
        {
            change();
            var now = open || clock() < leaves ? "map" : held ? "hold" : null;
            different = now != shown;
            shown = now;
        }
        if (different) Changed?.Invoke();
    }

    static readonly bool[] down = new bool[256];
    static bool Tapped(int key)
    {
        // The low bit catches a tap that began and ended between two looks.
        var state = GetAsyncKeyState(key);
        var was = down[key];
        down[key] = state < 0;
        return !was && state != 0;
    }
    [DllImport("user32.dll")] static extern short GetAsyncKeyState(int key);

    public void Dispose() => stopped = true;
}
