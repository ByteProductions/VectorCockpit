using VectorCockpit;

// Only an in-memory desktop is used, including in the WPF message tests.
sealed class CursorChecks : ICursorDesktop
{
    internal static readonly CursorBounds Original = new(-2560,0,0,1396);
    internal static readonly CursorBounds Pixel = new(-1280,698,-1279,699);
    public nint Game { get; set; } = 42;
    public CursorBounds? Clip { get; set; } = Original;
    int flags, x = -1280;
    long time;
    int writes;
    bool refuseRestore;
    public CursorSample? Sample() => Game != 0 && Clip is {} bounds
        ? new CursorSample(Game,bounds,x,698,flags) : null;
    public bool SetClip(CursorBounds? bounds)
    {
        writes++;
        if (refuseRestore && bounds == Original) return false;
        Clip = bounds;
        return true;
    }
    internal GameCursor Create() => new(this,()=>time);
    internal static void Check(bool condition,string name)
    {
        if (!condition) throw new Exception("Cursor check failed: "+name);
        Console.WriteLine("PASS cursor "+name);
    }
    internal static void Run()
    {
        var d = new CursorChecks();
        using var guard = d.Create();
        var main = new object();
        var panel = new object();
        d.Game = 0;
        guard.Begin(main);
        d.Game = 42;
        d.flags = 1;
        guard.Tick();
        guard.Begin(main);
        d.flags = 2;
        guard.Begin(main);
        Check(d.writes == 0,"skips other apps, visible menus and unsampled touches");
        d.flags = 0;
        guard.Tick();
        d.flags = 2;
        d.x = -1;
        guard.Begin(main);
        guard.Begin(panel);
        guard.End(panel);
        Check(d.Clip == Pixel && d.writes == 1,"holds pre-touch position across overlapping windows");
        guard.End(main);
        Check(d.Clip == Original,"immediate exact bounds restore");
        d.Clip = Pixel;
        d.time = 40;
        guard.Tick();
        Check(d.Clip == Original,"delayed check repairs a lingering pin");
        d.time = 500;
        guard.Begin(main);
        Check(d.Clip == Original,"stale pre-touch sample ignored");
        d.flags = 0;
        d.x = -1280;
        guard.Begin(panel);
        d.time += 4999;
        guard.Tick();
        Check(d.Clip == Pixel,"long press remains protected");
        d.time++;
        guard.Tick();
        Check(d.Clip == Original,"five second timeout");
        guard.Begin(main);
        d.Game = 0;
        guard.Tick();
        Check(d.Clip == null,"focus loss frees the pointer");
        d.Game = 42;
        d.Clip = Original;
        guard.Begin(main);
        var changed = new CursorBounds(-2000,1,-5,1100);
        d.Clip = changed;
        guard.End(main);
        Check(d.Clip == changed,"respects new game bounds");
        d.Clip = Original;
        guard.Begin(main);
        d.refuseRestore = true;
        guard.End(main);
        Check(d.Clip == null,"failed restore falls back to releasing the pin");
        d.refuseRestore = false;
        d.Clip = Original;
        guard.Begin(main);
        guard.End(main);
        d.Clip = changed;
        d.time += 40;
        guard.Tick();
        Check(d.Clip == changed,"delayed check leaves replacement bounds alone");
        d.Clip = Original;
        guard.Begin(main);
        guard.Dispose();
        guard.Begin(main);
        Check(d.Clip == Original,"closing mid-contact releases and stops protection");
    }
}
