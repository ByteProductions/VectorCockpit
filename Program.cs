using System.IO;
using System.Runtime.InteropServices;
using System.Text.Json;
using System.Windows;
using System.Windows.Interop;
using Microsoft.Web.WebView2.Core;
using Microsoft.Web.WebView2.Wpf;

namespace VectorCockpit;

public sealed class Cockpit : Window
{
    const string Page = "https://edge-systems.local/index.html";
    readonly WebView2CompositionControl view = new() { DefaultBackgroundColor = System.Drawing.Color.Black };
    internal HudTouch TouchInput { get; }
    readonly GameCursor? cursor;
    Telemetry? session;
    bool locked = true;
    Rect previous;
    readonly PanelLayout layout;
    readonly DeviceScreen? devices;
    readonly StreamOverlay? stream;
    readonly StarMapCover? map;
    bool pairing;
    PanelPosition? normal;
    bool restored, voiceFailed;
    dynamic? speaker;

    [STAThread]
    public static void Main()
    {
        using var instance=TryStart(@"Local\ByteProductions.EdgeSystems.V5");
        if(instance is null)return;
        HudTouch.Configure();
        new System.Windows.Application().Run(new Cockpit());
    }

    internal static Mutex? TryStart(string name)
    {
        var instance=new Mutex(false,name,out var first);
        if(first)return instance;
        instance.Dispose();
        return null;
    }

    private readonly int port;
    private readonly SavedLink saved;
    private readonly Dictionary<string,Cockpit> panels = new();
    private readonly Cockpit? main;
    private readonly string? tab;
    private readonly string? testProfile;
    private bool ready;
    private bool onTop;
    private int generation;
    private string source = "Demo";
    public Cockpit(int port = 2942, string? testProfile = null, Cockpit? main = null, string? tab = null)
    {
        this.main=main;
        this.tab=tab;
        this.testProfile=testProfile;
        this.port = port;
        var directory=testProfile ?? Path.Combine(Environment.GetFolderPath(Environment.SpecialFolder.LocalApplicationData), "EdgeSystems");
        saved = new SavedLink(directory);
        layout=main?.layout??new PanelLayout(directory);
        if(main==null){
            devices=new DeviceScreen(directory,Path.Combine(AppContext.BaseDirectory,"ui"),testProfile==null?null:System.Net.IPAddress.Loopback,testProfile==null?DeviceScreen.DefaultPort:0);
            devices.Changed+=()=>Dispatcher.BeginInvoke(ShowDevices);
            map=testProfile==null?StarMapCover.Live(KeyHints.LiveStarMap):null;
            stream=new StreamOverlay(directory,Path.Combine(AppContext.BaseDirectory,"ui"),testProfile==null?StreamOverlay.DefaultPort:0,map);
            stream.Changed+=()=>Dispatcher.BeginInvoke(ShowStream);
            // The same call as a button in this window, so game buttons must be enabled here first.
            devices.Pressed+=p=>Dispatcher.BeginInvoke(async ()=>{
                if(session is {} live&&source=="Live"&&p.Connection==generation)await live.TriggerAsync(p.Name,p.Hold,p.Suit);
            });
        }
        Title = "Vector Cockpit   /   Demo";
        ShowActivated = false;
        Width = Math.Min(1740, SystemParameters.WorkArea.Width * .92);
        Height = Width * 9 / 32 + 42;
        MinWidth = 900;
        MinHeight = 350;
        WindowStartupLocation = WindowStartupLocation.CenterScreen;
        Background = System.Windows.Media.Brushes.Black;
        Content = view;
        cursor = main?.cursor ?? (testProfile == null ? GameCursor.Start() : null);
        TouchInput = new HudTouch(view);
        PreviewGotKeyboardFocus += (_, e) => { if (locked) e.Handled = true; };
        Deactivated += (_, _) => SetTapProtection(true);
        SourceInitialized += (_, _) =>
        {
            var hwnd = new WindowInteropHelper(this).Handle;
            var source = HwndSource.FromHwnd(hwnd);
            // Checks run on the user's own desktop. A cloaked window is not drawn and cannot be clicked.
            int cloak = 1;
            if (testProfile != null) DwmSetWindowAttribute(hwnd, 13, ref cloak, sizeof(int));
            source.AddHook(PreventActivation);
            source.AddHook(TouchInput.Handle);
            SetTapProtection(true);
        };
        Loaded += async (_, _) =>
        {
            var edge = Screen.AllScreens.FirstOrDefault(s => !s.Primary && s.Bounds.Width == 2560 && s.Bounds.Height == 720);
            if (edge != null && testProfile == null && main==null) Fill(edge);
            try
            {
                var profile = testProfile ?? Path.Combine(Environment.GetFolderPath(Environment.SpecialFolder.LocalApplicationData), "EdgeSystems", "Browser");
                // Warnings must sound without a click on the page first.
                var env = await CoreWebView2Environment.CreateAsync(userDataFolder: profile,
                    options: new CoreWebView2EnvironmentOptions("--autoplay-policy=no-user-gesture-required"));
                await view.EnsureCoreWebView2Async(env);
                var web = view.CoreWebView2;
                web.IsMuted = testProfile != null;
                web.Settings.IsPasswordAutosaveEnabled = false;
                web.Settings.IsGeneralAutofillEnabled = false;
                web.Settings.AreDefaultContextMenusEnabled = false;
                web.Settings.IsZoomControlEnabled = false;
                web.Settings.IsPinchZoomEnabled = false;
                web.Settings.AreBrowserAcceleratorKeysEnabled = false;
                web.Settings.AreDevToolsEnabled = false;
                web.SetVirtualHostNameToFolderMapping("edge-systems.local", Path.Combine(AppContext.BaseDirectory, "ui"),
                    CoreWebView2HostResourceAccessKind.Deny);
                web.NewWindowRequested += (_, e) => e.Handled = true;
                web.NavigationStarting += (_, e) => e.Cancel = e.Uri != Page;
                web.WebMessageReceived += Receive;
                web.Navigate(Page);
            }
            catch (Exception ex)
            {
                if (testProfile != null) throw;
                System.Windows.MessageBox.Show($"Cannot start the display ({ex.GetType().Name}). Check the WebView2 Runtime and ui folder.");
                Close();
            }
        };
        Closing += (_, _) => {
            if(main==null){
                foreach(var panel in panels.Values)panel.RememberPosition();
                layout.Save(panels.Keys);
                Speak("stop");
            }else if(main.ready&&tab!=null){
                RememberPosition();
                if(!layout.Save(main.panels.Keys.Where(id=>id!=tab)))main.Notice("Could not save pop-out positions.");
            }
        };
        Closed += (_, _) => {
            cursor?.End(TouchInput);
            if (main == null) cursor?.Dispose();
            ready=false;
            if(tab!=null)main?.panels.Remove(tab);
            foreach(var child in panels.Values.ToArray())child.Close();
            session?.Dispose(); session = null; devices?.Dispose(); stream?.Dispose(); map?.Dispose(); view.Dispose();
        };
    }

    void Notice(string info)=>view.CoreWebView2.PostWebMessageAsJson(JsonSerializer.Serialize(new {type="notice",info}));

    void ShowStream()
    {
        if(ready&&stream!=null)view.CoreWebView2.PostWebMessageAsJson(JsonSerializer.Serialize(stream.Status()));
    }

    void ShowDevices()
    {
        if(!ready||devices==null)return;
        if(pairing)devices.ShowCode(true);
        view.CoreWebView2.PostWebMessageAsJson(JsonSerializer.Serialize(devices.Status()));
    }

    internal static string? Phrase(string cue)=>cue switch {
        "incoming"=>"Incoming missile", "missile"=>"Missile lock", "hull"=>"Hull critical",
        "hit"=>"Projectile hit", "proximity"=>"Proximity",
        "terrain"=>"Terrain", "pullup"=>"Pull up", "shields"=>"Shields down", "oxygen"=>"Oxygen low", "jump"=>"Quantum jump cut short", "boostlow"=>"Boost low", "boostout"=>"Boost depleted",
        "service"=>"Check repair, fuel and restock before you leave", "stop"=>"", _=>null
    };

    void Speak(string cue)
    {
        if(testProfile!=null||voiceFailed)return;
        var text=Phrase(cue);
        if(text==null||speaker==null&&text.Length==0)return;
        try {
            speaker??=Activator.CreateInstance(Type.GetTypeFromProgID("SAPI.SpVoice",true)!);
            speaker!.Speak(text,19); // Async, purge previous, plain text only.
        }
        catch(Exception ex) when(ex is COMException or TypeLoadException or MissingMethodException or
            Microsoft.CSharp.RuntimeBinder.RuntimeBinderException or System.Reflection.TargetInvocationException){
            voiceFailed=true;
            if(ready)Notice("Windows speech unavailable. Visual warnings remain active.");
        }
    }

    [DllImport("user32.dll")]
    static extern bool GetWindowRect(IntPtr hwnd,out NativeRect rect);
    [StructLayout(LayoutKind.Sequential)]
    struct NativeRect {public int Left,Top,Right,Bottom;}
    void TrackPosition()
    {
        if(WindowState!=WindowState.Normal||WindowStyle==WindowStyle.None)return;
        var hwnd=new WindowInteropHelper(this).Handle;
        if(hwnd==0||!GetWindowRect(hwnd,out var r)||r.Right<=r.Left||r.Bottom<=r.Top)return;
        var display=Screen.FromHandle(hwnd);
        var area=display.WorkingArea;
        normal=new(display.DeviceName,r.Left-area.Left,r.Top-area.Top,r.Right-r.Left,r.Bottom-r.Top,false);
    }
    void RememberPosition()
    {
        TrackPosition();
        if(tab!=null&&normal!=null)layout.Remember(tab,normal with {Full=WindowStyle==WindowStyle.None,Top=onTop});
    }

    // Changes the stacking order only. WPF does this without activating the window.
    void KeepOnTop(bool value)
    {
        onTop=Topmost=value;
        if(main==null){
            layout.MainOnTop=value;
            // A main window on top would otherwise cover its own pop-outs.
            foreach(var child in panels.Values){
                child.Topmost=value||child.onTop;
                if(value)SetWindowPos(new WindowInteropHelper(child).Handle,-1,0,0,0,0,0x13); // Topmost, same place, no activation.
                child.ReportTop();
            }
        }
        ReportTop();
    }
    void ReportTop()
    {
        if(ready)view.CoreWebView2.PostWebMessageAsJson(JsonSerializer.Serialize(new {type="top",value=Topmost}));
    }

    void PopOut(string id, string label)
    {
        if(id.Length is 0 or >64 || label.Length>32)return;
        if(panels.TryGetValue(id,out var existing)){
            var hwnd=new WindowInteropHelper(existing).Handle;
            if(existing.WindowState==WindowState.Minimized)ShowWindow(hwnd,4); // SW_SHOWNOACTIVATE
            SetWindowPos(hwnd,0,0,0,0,0,0x13); // Raise without moving, sizing or activating.
            return;
        }
        bool instrument=id.StartsWith("instrument:",StringComparison.Ordinal);
        bool group=id.StartsWith("group:",StringComparison.Ordinal);
        var panel=new Cockpit(port,testProfile,this,id){
            Title="Vector Cockpit   /   "+label,
            MinWidth=instrument||group?460:900, MinHeight=instrument?540:350,
            Width=instrument?560:Math.Min(1350,SystemParameters.WorkArea.Width*.8),
            Height=instrument?Math.Min(640,SystemParameters.WorkArea.Height*.9):Math.Min(560,SystemParameters.WorkArea.Height*.72),
            WindowStartupLocation=WindowStartupLocation.Manual,
            Left=SystemParameters.WorkArea.Left+45+panels.Count%6*36,
            Top=SystemParameters.WorkArea.Top+45+panels.Count%6*36,
            ShowInTaskbar=testProfile==null, Opacity=testProfile==null?1:0
        };
        panels.Add(id,panel);
        panel.Show();
        if(layout.Get(id) is {} pos){
            var display=Screen.AllScreens.FirstOrDefault(s=>s.DeviceName==pos.Display);
            var area=(display??Screen.PrimaryScreen!).WorkingArea;
            var b=pos.Fit(area,(int)panel.MinWidth,(int)panel.MinHeight);
            SetWindowPos(new WindowInteropHelper(panel).Handle,0,b.X,b.Y,b.Width,b.Height,0x14);
            if(display!=null&&pos.Full)panel.Fill(display);
            panel.onTop=pos.Top;
        }
        panel.Topmost=onTop||panel.onTop;
        panel.TrackPosition();
        panel.LocationChanged+=(_,_)=>panel.TrackPosition();
        panel.SizeChanged+=(_,_)=>panel.TrackPosition();
    }

    void Share(string json,int connection)
    {
        devices?.Publish(json,connection);
        if(ready)view.CoreWebView2.PostWebMessageAsJson(json);
        foreach(var child in panels.Values)
            if(child.ready)child.view.CoreWebView2.PostWebMessageAsJson(json);
    }

    void SyncPanel()
    {
        if(!ready||main==null)return;
        view.CoreWebView2.PostWebMessageAsJson(JsonSerializer.Serialize(new {
            type="panel", tab, mode=main.source, connection=main.generation
        }));
        if(main.session?.LastCatalog is {} catalog)
            view.CoreWebView2.PostWebMessageAsJson(JsonSerializer.Serialize(new {connection=main.generation,payload=catalog}));
    }

    void ChangeSource(string mode,int connection)
    {
        source=mode;
        generation=connection;
        Title="Vector Cockpit   /   "+mode;
        foreach(var child in panels.Values)child.SyncPanel();
        devices?.Source(mode,connection);
    }

    // WebView2CompositionControl calls Focus() before forwarding touch and
    // mouse input. Suppress that WPF focus request as well as HWND activation.
    void SetTapProtection(bool protect)
    {
        const int GwlExStyle = -20, WsExNoActivate = 0x08000000;
        locked = protect;
        if (!protect) cursor?.End(TouchInput);
        TouchInput.Guard = protect ? cursor : null;
        view.Focusable = !protect;
        var hwnd = new WindowInteropHelper(this).Handle;
        if (hwnd == 0) return;
        int style = GetWindowLongW(hwnd, GwlExStyle);
        int next = protect ? style | WsExNoActivate : style & ~WsExNoActivate;
        if (next != style) SetWindowLongW(hwnd, GwlExStyle, next);
    }

    IntPtr PreventActivation(IntPtr hwnd, int msg, IntPtr wp, IntPtr lp, ref bool handled)
    {
        if (locked && msg is 0x21 or 0x24B) { handled = true; return 3; }
        // Ignore a touch-induced WM_SETCURSOR over the WebView while the
        // physical pointer is still on a different screen.
        if (locked && msg == 0x20 && (lp & 0xffff) == 1 && WindowsCursor.Outside(hwnd))
        { handled = true; return 1; }
        return 0;
    }

    void Fill(Screen display)
    {
        if (WindowStyle == WindowStyle.None)
        {
            WindowStyle = WindowStyle.SingleBorderWindow;
            ResizeMode = ResizeMode.CanResize;
            Left = previous.Left; Top = previous.Top; Width = previous.Width; Height = previous.Height;
            SetTapProtection(locked);
            return;
        }
        WindowState = WindowState.Normal;
        if(tab!=null)TrackPosition();
        previous = new Rect(Left, Top, Width, Height);
        WindowStyle = WindowStyle.None;
        ResizeMode = ResizeMode.NoResize;
        var b = display.Bounds;
        var handle = new WindowInteropHelper(this).Handle;
        SetWindowPos(handle, 0, b.X, b.Y, b.Width, b.Height, 0x14);
        SetTapProtection(locked);
    }

    [DllImport("dwmapi.dll")]
    static extern int DwmSetWindowAttribute(IntPtr hwnd, int attribute, ref int value, int size);
    [DllImport("user32.dll")]
    static extern int GetWindowLongW(IntPtr hwnd, int index);
    [DllImport("user32.dll")]
    static extern int SetWindowLongW(IntPtr hwnd, int index, int value);
    [DllImport("user32.dll")]
    static extern bool ShowWindow(IntPtr hwnd, int command);
    [DllImport("user32.dll")]
    static extern bool SetWindowPos(IntPtr hwnd, IntPtr after, int x, int y, int width, int height, uint flags);

    async void Receive(object? sender, CoreWebView2WebMessageReceivedEventArgs e)
    {
        if (e.Source != Page) return;
        using var doc = JsonDocument.Parse(e.WebMessageAsJson);
        var m = doc.RootElement;
        void LinkStatus(string info = "", bool startup = false, bool stored = false) =>
            view.CoreWebView2.PostWebMessageAsJson(JsonSerializer.Serialize(new { type="link", version=Updates.Current.ToString(3), saved=saved.Exists, buttons=saved.RememberedButtons, info, startup, stored, options=CounterKeys.Options,
                hints=startup?KeyHints.Read(testProfile):null }));
        var kind=m.GetProperty("type").GetString();
        var root=main??this;
        // Only the main page resolves an instrument ID and owns its window.
        if(kind=="instrument" && main is {ready:true} && tab?.StartsWith("instrument:",StringComparison.Ordinal)==false){
            var display=m.GetProperty("display").GetString();
            main.view.CoreWebView2.PostWebMessageAsJson(JsonSerializer.Serialize(new {type="instrument",display}));
            return;
        }
        if(main!=null && kind is not ("startup" or "tap" or "inspect" or "fill" or "top" or "close" or "lock"))return;
        switch (kind)
        {
            case "startup":
                ready=true;
                if(main==null){ShowStream();LinkStatus(startup:true);KeepOnTop(layout.MainOnTop);}
                else {SyncPanel();ReportTop();}
                break;
            case "popout": PopOut(m.GetProperty("id").GetString()??"",m.GetProperty("label").GetString()??""); break;
            case "restore" when !restored:
                restored=true;
                foreach(var item in m.GetProperty("tabs").EnumerateArray().Take(32+19+8)){
                    var id=item.GetProperty("id").GetString()??"";
                    if(layout.WasOpen(id))PopOut(id,item.GetProperty("label").GetString()??"");
                }
                break;
            case "devices" when devices != null:
                var wanted=m.GetProperty("action").GetString();
                if(wanted is "open" or "closed")pairing=wanted=="open";
                if(wanted=="closed")devices.ShowCode(false);
                else if(wanted is "on" or "off")devices.Turn(wanted=="on");
                else if(wanted=="remove")devices.Remove(m.GetProperty("id").GetString()??"");
                ShowDevices();
                break;
            case "stream" when stream != null:
                switch(m.GetProperty("action").GetString()){
                    case "values": stream.Show(m.GetProperty("values")); break;
                    case "on": stream.Turn(true); break;
                    case "off": stream.Turn(false); break;
                    case "new": stream.NewLink(); break;
                    case "choose": stream.Choose(m.GetProperty("ship").GetBoolean(),m.GetProperty("speed").GetBoolean(),m.GetProperty("alerts").GetBoolean(),m.GetProperty("cover").GetBoolean()); break;
                    case "hold": stream.Cover(true); break;
                    case "clear": stream.Cover(false); break;
                    case "copy" when testProfile==null&&stream.Link is {} link:
                        try { System.Windows.Clipboard.SetText(link); }
                        catch(System.Runtime.InteropServices.ExternalException) { Notice("The clipboard is busy. Try again."); }
                        break;
                }
                break;
            case "flightKeys" when devices != null:
                devices.ShowKeys(m.GetProperty("keys").EnumerateArray().Take(16).Select(k=>k.ValueKind==JsonValueKind.String?k.GetString():null));
                break;
            case "voice":
                var cue=m.GetProperty("cue").GetString()??"";
                var sample=m.TryGetProperty("sample",out var s) && s.ValueKind==JsonValueKind.True;
                if(cue=="stop"||sample||source=="Live"&&m.GetProperty("connection").GetInt32()==generation)Speak(cue);
                break;
            case "forget":
                try { saved.Forget(); saved.SetButtons(false); LinkStatus("Saved link forgotten."); }
                catch(Exception ex) when(SavedLink.StorageFailure(ex)) { LinkStatus("Could not forget the saved link."); }
                break;
            case "update" when testProfile == null || Updates.TestSource != null:
                var manual=m.GetProperty("manual").GetBoolean();
                var result=await Updates.Check();
                if(ready)view.CoreWebView2.PostWebMessageAsJson(JsonSerializer.Serialize(new { type="update", manual, result }));
                break;
            case "release" when testProfile == null:
                try { System.Diagnostics.Process.Start(new System.Diagnostics.ProcessStartInfo(Updates.Page) { UseShellExecute=true })?.Dispose(); }
                catch(System.ComponentModel.Win32Exception) { Notice("Could not open your browser."); }
                break;
            case "inspect" when root.session != null: await root.session.InspectAsync(); break;
            case "fill": Fill(Screen.FromHandle(new WindowInteropHelper(this).Handle)); break;
            case "top": KeepOnTop(m.GetProperty("value").GetBoolean()); break;
            case "close": Close(); break;
            case "lock":
                SetTapProtection(m.GetProperty("value").GetBoolean());
                if (!locked && m.TryGetProperty("typing",out var typing) && typing.GetBoolean() && testProfile==null)
                {
                    Activate();
                    view.Focus();
                }
                break;
            case "demo": session?.Dispose(); session = null; ChangeSource("Demo",m.GetProperty("connection").GetInt32()); break;
            case "connect":
                session?.Dispose();
                session = null;
                var connection = m.GetProperty("connection").GetInt32();
                ChangeSource("Connecting",connection);
                void Send(object payload) => Share(JsonSerializer.Serialize(new { connection, payload }),connection);
                bool reuse = m.GetProperty("reuse").GetBoolean();
                bool remember = !reuse && m.GetProperty("remember").GetBoolean();
                bool restore = reuse && m.TryGetProperty("restore",out var auto) && auto.GetBoolean();
                bool controls = restore ? saved.RememberedButtons : m.GetProperty("controls").GetBoolean();
                bool persistButtons = controls && m.TryGetProperty("rememberButtons",out var persist) && persist.GetBoolean();
                string phrase;
                try { phrase = reuse ? saved.Read() : m.GetProperty("passphrase").GetString() ?? ""; }
                catch(Exception ex) when(SavedLink.StorageFailure(ex))
                {
                    ChangeSource("Offline",connection);
                    Send(new { type = "offline", message = "Cannot read the saved link. Paste a new passphrase." });
                    break;
                }
                if (phrase.Length is 0 or > 128 || phrase.Trim() != phrase || phrase.Any(c => c < 32 || c > 126))
                {
                    ChangeSource("Offline",connection);
                    Send(new { type = "offline", message = "Invalid passphrase format." });
                    break;
                }
                var next = session = new Telemetry(phrase, Send, port){
                    Map=map,
                    Journal=m.TryGetProperty("journal",out var journal) && journal.ValueKind==JsonValueKind.True
                        ? new GameJournal(testProfile==null ? GameJournal.LivePath : Path.Combine(testProfile,"Game.log")) : null
                };
                if(controls){
                    if(m.TryGetProperty("keys",out var keys)){
                        var power=keys.TryGetProperty("power",out var bindings) && bindings.ValueKind==JsonValueKind.Object
                            ? bindings.Deserialize<Dictionary<string,string>>() : null;
                        var assignment=new CounterKeys(keys.GetProperty("decoy").GetString()??"",keys.GetProperty("noise").GetString()??"",power);
                        if(assignment.Valid)next.Keys=assignment;
                    }
                }
                if(testProfile!=null)next.KeyTap=key=>"Test key "+key;
                next.CatalogRead += (count, counters) =>
                {
                    if(session==next) Title=$"Vector Cockpit   /   Live   /   {count} actions   /   {counters} countermeasure name matches";
                };
                next.Connected += () =>
                {
                    if(session != next) return;
                    ChangeSource("Live",connection);
                    if(restore||(!reuse&&!remember))return;
                    try {
                        if(remember)saved.Remember(phrase);
                        saved.SetButtons(persistButtons);
                        LinkStatus(persistButtons?"Saved link · game buttons remembered.":"Saved link · read-only on startup.",stored:true);
                    }
                    catch(Exception ex) when(SavedLink.StorageFailure(ex)) { LinkStatus("Connected, but Windows could not save the link."); }
                };
                await next.RunAsync(controls);
                if (session == next)
                {
                    session = null;
                    ChangeSource("Offline",connection);
                    next.Dispose();
                }
                break;
            case "tap" when root.session != null && m.GetProperty("connection").GetInt32()==root.generation:
                await root.session.TriggerAsync(m.GetProperty("name").GetString() ?? "", m.TryGetProperty("hold",out var hold) ? hold.GetUInt32() : 0,
                    m.TryGetProperty("suit",out var suit) && suit.ValueKind==JsonValueKind.True);
                break;
        }
    }
}
