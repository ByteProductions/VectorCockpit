using System.IO;
using System.Text.Json;
using System.Windows;
using System.Windows.Interop;
using Microsoft.Web.WebView2.Core;
using Microsoft.Web.WebView2.Wpf;
using static VectorCockpit.NativeWindow;

namespace VectorCockpit;

// One Vector window: the main dash or a pop-out of it.
public sealed class Cockpit : Window
{
    const string Page = "https://edge-systems.local/index.html";
    readonly WebView2CompositionControl view = new() { DefaultBackgroundColor = System.Drawing.Color.Black };
    internal HudTouch TouchInput { get; }
    readonly GameCursor? cursor;
    bool locked = true;
    Rect previous;
    readonly PanelLayout layout;
    readonly DeviceScreen? devices;
    readonly StreamOverlay? stream;
    readonly StarMapCover? map;
    PanelPosition? normal;
    private readonly int port;
    private readonly GameLink link;
    private readonly ShipSpeech speech;
    private readonly PageMessages messages;
    private readonly Dictionary<string,Cockpit> panels = new();
    private readonly Cockpit? main;
    private readonly string? tab;
    private readonly string? testProfile;
    private bool onTop;
    internal bool Ready { get; private set; }
    internal bool Pairing { get; set; }
    internal bool IsPopOut => main != null;

    public Cockpit(int port = 2942, string? testProfile = null, Cockpit? main = null, string? tab = null)
    {
        this.main=main;
        this.tab=tab;
        this.testProfile=testProfile;
        this.port = port;
        var directory=testProfile ?? Path.Combine(Environment.GetFolderPath(Environment.SpecialFolder.LocalApplicationData), "EdgeSystems");
        layout=main?.layout??new PanelLayout(directory);
        if(main==null){
            devices=new DeviceScreen(directory,Path.Combine(AppContext.BaseDirectory,"ui"),testProfile==null?null:System.Net.IPAddress.Loopback,testProfile==null?DeviceScreen.DefaultPort:0);
            devices.Changed+=()=>Dispatcher.BeginInvoke(ShowDevices);
            map=testProfile==null?StarMapCover.Live(KeyHints.LiveStarMap):null;
            stream=new StreamOverlay(directory,Path.Combine(AppContext.BaseDirectory,"ui"),testProfile==null?StreamOverlay.DefaultPort:0,map);
            stream.Changed+=()=>Dispatcher.BeginInvoke(ShowStream);
            // The same call as a button in this window, so game buttons must be enabled here first.
            devices.Pressed+=p=>Dispatcher.BeginInvoke(async ()=>{
                if(link!.Mode=="Live")await link.Tap(p.Connection,p.Name,p.Hold,p.Suit);
            });
        }
        // Pop-outs share the main window's connection.
        link=main?.link??new GameLink(directory,port,testProfile,map);
        if(main==null){
            link.Changed+=ShowSource;
            link.Received+=Share;
            link.Reported+=Post;
            link.CatalogRead+=(count,counters)=>Title=$"Vector Cockpit   /   Live   /   {count} actions   /   {counters} countermeasure name matches";
        }
        speech=new ShipSpeech(testProfile!=null,info=>{if(Ready)Notice(info);});
        messages=new PageMessages(this,link,speech,devices,stream,testProfile);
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
                speech.Speak("stop");
            }else if(main.Ready&&tab!=null){
                RememberPosition();
                if(!layout.Save(main.panels.Keys.Where(id=>id!=tab)))main.Notice("Could not save pop-out positions.");
            }
        };
        Closed += (_, _) => {
            cursor?.End(TouchInput);
            if (main == null) cursor?.Dispose();
            Ready=false;
            if(tab!=null)main?.panels.Remove(tab);
            foreach(var child in panels.Values.ToArray())child.Close();
            if(main==null)link.Dispose();
            devices?.Dispose(); stream?.Dispose(); map?.Dispose(); view.Dispose();
        };
    }

    internal void Post(object message)=>view.CoreWebView2.PostWebMessageAsJson(JsonSerializer.Serialize(message));
    internal void Notice(string info)=>Post(new {type="notice",info});

    // The page has loaded and can take messages.
    internal void Started()
    {
        Ready=true;
        if(main==null){ShowStream();link.Report(startup:true);KeepOnTop(layout.MainOnTop);}
        else {SyncPanel();ReportTop();}
    }

    void ShowStream()
    {
        if(Ready&&stream!=null)Post(stream.Status());
    }

    internal void ShowDevices()
    {
        if(!Ready||devices==null)return;
        if(Pairing)devices.ShowCode(true);
        Post(devices.Status());
    }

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
    internal void KeepOnTop(bool value)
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
        if(Ready)Post(new {type="top",value=Topmost});
    }

    // Only the main page resolves an instrument ID and owns its window.
    internal void AskMainForInstrument(string? display)
    {
        if(main is not {Ready:true}||tab?.StartsWith("instrument:",StringComparison.Ordinal)!=false)return;
        main.Post(new {type="instrument",display});
    }

    internal bool WasOpen(string id)=>layout.WasOpen(id);

    internal void PopOut(string id, string label)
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
        if(Ready)view.CoreWebView2.PostWebMessageAsJson(json);
        foreach(var child in panels.Values)
            if(child.Ready)child.view.CoreWebView2.PostWebMessageAsJson(json);
    }

    void SyncPanel()
    {
        if(!Ready||main==null)return;
        Post(new {type="panel", tab, mode=link.Mode, connection=link.Connection});
        if(link.Catalog is {} catalog)Post(new {connection=link.Connection,payload=catalog});
    }

    void ShowSource(string mode,int connection)
    {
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

    internal void Lock(bool value,bool typing)
    {
        SetTapProtection(value);
        if(locked||!typing||testProfile!=null)return;
        Activate();
        view.Focus();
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

    internal void Fill()=>Fill(Screen.FromHandle(new WindowInteropHelper(this).Handle));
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

    async void Receive(object? sender, CoreWebView2WebMessageReceivedEventArgs e)
    {
        if (e.Source != Page) return;
        using var doc = JsonDocument.Parse(e.WebMessageAsJson);
        await messages.Handle(doc.RootElement);
    }
}
