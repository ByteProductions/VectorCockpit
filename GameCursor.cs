using System.Runtime.InteropServices;

namespace VectorCockpit;

// All windows share one desktop pointer. Keep the pre-touch position because
// Windows can suppress or displace the pointer before WM_POINTERDOWN arrives.
internal sealed class GameCursor(ICursorDesktop desktop, Func<long> now) : IDisposable
{
    readonly object sync = new();
    System.Threading.Timer? timer;
    CursorSample? saved;
    long sampled, deadline, verifyAt;
    object? owner;
    CursorBounds? pin;
    bool disposed;

    internal static GameCursor Start()
    {
        var guard = new GameCursor(new WindowsCursor(), () => Environment.TickCount64);
        // Independent of WebView and the UI thread, including during long holds.
        guard.timer = new System.Threading.Timer(_ => guard.Tick(), null, 0, 40);
        return guard;
    }

    internal void Tick()
    {
        lock (sync)
        {
            if (disposed) return;
            if (pin != null)
            {
                if (owner == null && now() < verifyAt) return;
                if (owner == null || now() >= deadline || desktop.Game != saved?.Window || desktop.Clip != pin)
                    Release();
                if (pin != null) return;
            }
            var sample = desktop.Sample();
            if (sample is { Flags: 0 }) { saved = sample; sampled = now(); }
            else if (sample is not { Flags: 2 }) saved = null;
        }
    }

    internal void Begin(object window)
    {
        lock (sync)
        {
            if (disposed || owner != null) return;
            if (pin != null) Release();
            if (pin != null || desktop.Sample() is not {} current) return;
            if (current.Flags == 0) { saved = current; sampled = now(); }
            // CURSOR_SUPPRESSED (2) is safe only with a recent hidden sample.
            if (current.Flags is not (0 or 2) || saved is not {} before || now()-sampled > 200 ||
                before.Window != current.Window || before.Bounds != current.Bounds) return;
            var pixel = new CursorBounds(before.X, before.Y, before.X+1, before.Y+1);
            if (desktop.Game != before.Window || desktop.Clip != before.Bounds || !desktop.SetClip(pixel)) return;
            pin = pixel;
            owner = window;
            verifyAt = 0;
            deadline = now()+5000;
        }
    }

    internal void End(object window)
    {
        lock (sync)
        {
            if (owner == window) Release(verify:true);
        }
    }

    void Release(bool verify = false)
    {
        owner = null;
        if (pin == null || saved is not {} before) return;
        // Never overwrite a game's new clip, a menu or another application's
        // bounds. If the desktop is temporarily inaccessible, retry next tick.
        if (desktop.Clip is not {} clip) return;
        if (clip == pin)
        {
            if (desktop.Game == before.Window && desktop.SetClip(before.Bounds))
            {
                // Check once after the touch settles. Only repair our own
                // one-pixel clip, never rewind ordinary mouse movement.
                if (verify) { verifyAt = now()+40; return; }
            }
            else if (desktop.Clip == pin && !desktop.SetClip(null)) return;
        }
        pin = null;
    }

    public void Dispose()
    {
        lock (sync)
        {
            disposed = true;
            timer?.Dispose();
            Release();
        }
    }
}

[StructLayout(LayoutKind.Sequential)]
internal readonly record struct CursorBounds(int Left, int Top, int Right, int Bottom)
{
    internal bool Contains(int x,int y) => x >= Left && x < Right && y >= Top && y < Bottom;
}

internal readonly record struct CursorSample(nint Window, CursorBounds Bounds, int X, int Y, int Flags);

internal interface ICursorDesktop
{
    nint Game { get; }
    CursorBounds? Clip { get; }
    CursorSample? Sample();
    bool SetClip(CursorBounds? bounds);
}

internal sealed class WindowsCursor : ICursorDesktop
{
    [StructLayout(LayoutKind.Sequential)]
    struct Info { public int Size, Flags; public nint Handle; public int X,Y; }
    [DllImport("user32.dll")] static extern nint GetForegroundWindow();
    [DllImport("user32.dll")] static extern uint GetWindowThreadProcessId(nint hwnd,out int pid);
    [DllImport("user32.dll")] static extern bool GetWindowRect(nint hwnd,out CursorBounds bounds);
    [DllImport("user32.dll")] static extern int GetSystemMetrics(int index);
    [DllImport("user32.dll")] static extern bool GetCursorInfo(ref Info info);
    [DllImport("user32.dll")] static extern bool GetClipCursor(out CursorBounds bounds);
    [DllImport("user32.dll")] static extern bool ClipCursor(in CursorBounds bounds);
    [DllImport("user32.dll", EntryPoint="ClipCursor")] static extern bool ClearClip(nint none);

    (nint hwnd,int pid) last;
    bool game;
    public nint Game
    {
        get
        {
            var hwnd = GetForegroundWindow();
            if (hwnd == 0 || GetWindowThreadProcessId(hwnd,out int pid) == 0) return 0;
            if (last != (hwnd,pid))
            {
                last = (hwnd,pid);
                game = CounterKeys.IsGameWindow(hwnd,pid);
            }
            return game ? hwnd : 0;
        }
    }

    public CursorBounds? Clip => GetClipCursor(out var bounds) ? bounds : null;
    public bool SetClip(CursorBounds? bounds) => bounds is {} rect ? ClipCursor(in rect) : ClearClip(0);

    public CursorSample? Sample()
    {
        var hwnd = Game;
        var info = new Info { Size = Marshal.SizeOf<Info>() };
        if (hwnd == 0 || !GetWindowRect(hwnd,out var area) || Clip is not {} clip ||
            !GetCursorInfo(ref info) || !clip.Contains(info.X,info.Y) ||
            clip.Right-clip.Left <= 1 || clip.Bottom-clip.Top <= 1 ||
            !area.Contains(clip.Left,clip.Top) || !area.Contains(clip.Right-1,clip.Bottom-1) ||
            (clip.Right-clip.Left == GetSystemMetrics(78) && clip.Bottom-clip.Top == GetSystemMetrics(79))) return null;
        return new CursorSample(hwnd,clip,info.X,info.Y,info.Flags);
    }

    internal static bool Outside(nint hwnd)
    {
        var info = new Info { Size = Marshal.SizeOf<Info>() };
        return GetCursorInfo(ref info) && GetWindowRect(hwnd,out var area) && !area.Contains(info.X,info.Y);
    }
}
