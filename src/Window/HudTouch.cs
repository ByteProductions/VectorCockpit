using System.Runtime.InteropServices;
using System.Text.Json;
using Microsoft.Web.WebView2.Wpf;
using Point = System.Windows.Point;

namespace VectorCockpit;

// Consume client-area WM_POINTER contacts before DefWindowProc can turn them
// into desktop mouse motion. Forward them only to this window's WebView.
internal sealed class HudTouch(WebView2CompositionControl view)
{
    const int Update = 0x245, Down = 0x246, Up = 0x247, CaptureChanged = 0x24C,
        Wheel = 0x24E, HorizontalWheel = 0x24F;
    uint? active;
    Task sent = Task.CompletedTask;
    Contact? pendingMove;
    internal Func<uint,bool> IsTouch { get; set; } = Touchscreen;
    internal GameCursor? Guard { get; set; }

    internal static void Configure()
    {
        // Only this process. Avoid a second input path through WPF's tablet stack.
        AppContext.SetSwitch("Switch.System.Windows.Input.Stylus.DisableStylusAndTouchSupport", true);
    }

    [DllImport("user32.dll")]
    static extern bool GetPointerType(uint pointerId, out uint type);

    static bool Touchscreen(uint id) => GetPointerType(id, out var type) && type == 2; // PT_TOUCH

    internal IntPtr Handle(IntPtr hwnd, int message, IntPtr wp, IntPtr lp, ref bool handled)
    {
        if (message == 0x1F && active != null) Finish("touchCancel"); // WM_CANCELMODE
        if (message is not (Down or Update or Up or CaptureChanged or Wheel or HorizontalWheel)) return 0;
        uint id = (uint)(wp & 0xffff);
        if (active != id && !IsTouch(id)) return 0;
        handled = true;

        // Track one finger per window. Another finger must not release a held button.
        if (message is Wheel or HorizontalWheel || (active != null && active != id)) return 0;
        if (message == CaptureChanged || ((wp >> 16) & 0x8000) != 0)
        {
            if (active == id) Finish("touchCancel");
        }
        else if (message == Up)
        {
            if (active == id) Finish("touchEnd");
        }
        else if ((message == Down && active == null) || (message == Update && active == id))
        {
            if (view.CoreWebView2 == null) return 0;
            // Signed screen pixels -> local CSS coordinates, including DPI and monitor offsets.
            var point = view.PointFromScreen(new Point((short)lp, (short)(lp >> 16)));
            if (message == Down)
            {
                active = id;
                Guard?.Begin(this);
                sent = Dispatch(sent, new Contact("touchStart",point));
            }
            else if (pendingMove != null) pendingMove.Position = point;
            else
            {
                pendingMove = new Contact("touchMove",point);
                sent = Dispatch(sent,pendingMove);
            }
        }
        return 0;
    }

    void Finish(string kind)
    {
        Guard?.End(this);
        active = null;
        pendingMove = null;
        sent = Dispatch(sent,new Contact(kind,null));
    }

    sealed class Contact(string kind,Point? position)
    {
        internal readonly string Kind = kind;
        internal Point? Position = position;
    }

    // WebView2's native SendPointerInput can activate the host. Page-local
    // touch dispatch avoids that path and never sends input to the game.
    async Task Dispatch(Task previous, Contact contact)
    {
        await previous;
        if (pendingMove == contact) pendingMove = null;
        try
        {
            if (view.CoreWebView2 is not {} web) return;
            var points = contact.Position is Point p ? new[] { new {x=p.X,y=p.Y} } : [];
            await web.CallDevToolsProtocolMethodAsync("Input.dispatchTouchEvent",
                JsonSerializer.Serialize(new {type=contact.Kind,touchPoints=points}));
        }
        catch (Exception e) when (e is InvalidOperationException or COMException or ArgumentException)
        {
            // The browser can close mid-contact. Never replay input as a mouse click.
        }
    }
}
