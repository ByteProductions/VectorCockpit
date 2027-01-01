using System.IO;
using System.Net;
using System.Text.Json;
using VectorCockpit;
using Grpc.Core;
using Microsoft.AspNetCore.Builder;
using Microsoft.AspNetCore.Server.Kestrel.Core;
using Microsoft.AspNetCore.Hosting;
using Microsoft.Extensions.DependencyInjection;
using Microsoft.Extensions.Logging;
using Microsoft.Web.WebView2.Core;
using Microsoft.Web.WebView2.Wpf;
using Sc.Game.Telemetry.V1;

class Game : GameTelemetryService.GameTelemetryServiceBase
{
    internal static readonly string Pass = Guid.NewGuid().ToString("N");
    internal static volatile bool OnFoot;
    internal static volatile bool LingeringShip, Eva;
    internal static volatile string? RoverStation;
    internal static volatile bool RemoteTurret;
    internal static volatile VehicleType Vehicle = VehicleType.Ground;
    internal static volatile string ShipName = "Crusader C1 Spirit";
    internal static volatile ActorCrewRole Role = ActorCrewRole.Pilot;
    internal static volatile ActorOperatorMode Operator = ActorOperatorMode.Flight;
    internal static int Taps, Lists;
    internal static string? LastAction;
    internal static uint? Hold;
    internal static volatile bool Reject;
    internal static volatile bool LaunchActions, EmptyDecoy, Menu;
    internal static volatile bool DoorActions, DoorsOpen, DoorsUnlocked, UnknownDoors;
    internal static volatile bool FreezeLocks, RejectLocks;
    internal static volatile bool AtcAvailable;
    internal static volatile bool PingTap;
    internal static volatile bool SuitActions;
    internal static volatile bool PowerActions, RejectPriority;
    internal static volatile bool Serviced;
    internal static volatile int FuelMode;
    internal static volatile string? MiningHead;
    internal static volatile int Maneuver;
    internal static readonly string[] AllocationActions = (
        from name in new[]{"weapons","engine","shields"}
        from step in new[]{"decrease","increase","max"}
        select $"v_engineering_assignment_{name}_{step}").Append("v_engineering_assignment_reset").ToArray();
    internal static int Streams;
    static void Auth(ServerCallContext ctx)
    {
        if(Reject||ctx.RequestHeaders.GetValue("authorization") != "Bearer " + Pass)
            throw new RpcException(new Status(StatusCode.Unauthenticated, "Rejected"));
    }
    public override async Task TelemetryStream(TelemetryStreamRequest r, IServerStreamWriter<TelemetryStreamResponse> writer, ServerCallContext ctx)
    {
        Auth(ctx);
        Interlocked.Increment(ref Streams);
        int index=0;
        while(!ctx.CancellationToken.IsCancellationRequested)
        {
            var frame = new TelemetryStreamResponse{
                Actor = new(){Vitals = new(){ Health = new(){ Current = 75, Max = 150 }, HeartRate=OnFoot?90:0 },
                    Environment=OnFoot?new(){BreathableAtmosphere=false,AmbientRadiationRate=.3f}:null,
                    State = new(){PlayerName="TestPilot",Locomotion=Eva?ActorLocomotionState.Eva:OnFoot?ActorLocomotionState.OnFoot:ActorLocomotionState.Seated,
                        CrewRole=Role,OperatorMode=Operator}},
                Game = new(){State=GameState.InGame, MenuOpen=Menu, Debug=new(){Fps=88,ShardName="Test <shard>",Network=new(){PingMs=41}}}
            };
            if(!OnFoot) {
                frame.Actor.State.TrackedContract = new(){Revision=4};
                if(index==1) {
                    frame.Actor.State.TrackedContract.Details=new(){Title="Go <north>",CurrentObjective=new(){Text="Land"}};
                    frame.Events=new(){Events={new GameEvent{Type=GameEvent.Types.GameEventType.ActorEnterSeat}}};
                }
                frame.Weapons=new(){Weapons={new WeaponState{Name="Cannon",ReadyToFire=true}}};
                if(MiningHead is string head)frame.Weapons.Weapons.Add(new WeaponState{Name=head,IsPowered=true});
                frame.Weapons.Countermeasures.Add(new Countermeasures{Type=Countermeasures.Types.CountermeasureType.Decoy,Amount=EmptyDecoy?0u:25u});
                frame.Weapons.Countermeasures.Add(new Countermeasures{Type=Countermeasures.Types.CountermeasureType.Noise,Amount=10});
            }
            index++;
            if(!OnFoot) frame.Vehicle = new(){State = new(){
                Type=Vehicle,Shields=new(){Faces={.75f,.5f}},Annunciators=new(){Misl=VehicleAnnunciator.Types.AnnunciatorState.MajorOn},
                Power=new(){Engines=true,Powerplants=true},
                Doors=new(){
                    OpenState=UnknownDoors?VehicleDoorState.Types.DoorOpenState.Unspecified:DoorsOpen?VehicleDoorState.Types.DoorOpenState.Opened:VehicleDoorState.Types.DoorOpenState.Closed,
                    LockState=DoorsUnlocked?VehicleDoorState.Types.DoorLockState.Unlocked:VehicleDoorState.Types.DoorLockState.Locked
                },
                Name = Vehicle==VehicleType.Spaceship?ShipName:"Test <vessel>", Health = .8f, Flight = new(){State=new(){IsLanded=true,Gear=VehicleComponentDeploymentState.Deployed},
                    Instruments = new(){Speed=912, HydrogenFuel=.42f}}
            }};
            if(frame.Vehicle?.State is {} ship){
                var i=ship.Flight.Instruments;
                if(Serviced){ship.Health=1;i.HydrogenFuel=1;}
                var fuel=FuelMode;
                if(fuel!=0){
                    ship.Power.Engines=fuel is 1 or 3;
                    i.HydrogenFuel=fuel==1 ? .62f : 0;
                    i.QuantumFuel=fuel==1 ? .33f : fuel==4 ? .78f : 0;
                }
                if(Maneuver!=0){
                    ship.Flight.State.IsLanded=false;
                    i.RadarAltitude=float.MaxValue;
                    if(Maneuver!=7)i.Altitude=1200;
                    i.Speed=Maneuver==1?0:120;
                    i.Heading=(index*4)%360;
                    i.VerticalSpeedIndicator=Maneuver==2?50:0;
                    if(Maneuver is 4 or 5 or 6){
                        i.Heading=120;
                        i.Speed=Maneuver==5?160:20;
                    }
                    if(Maneuver==3){
                        i.RadarAltitude=42;
                        i.VerticalSpeedIndicator=-6.5f;
                        ship.Flight.State.Gear=VehicleComponentDeploymentState.Retracted;
                    }
                    i.Boost=new(){Output=Maneuver==2?.75f:0,Critical=Maneuver==2};
                }
            }
            if(RoverStation is string station){
                frame.Vehicle=null;
                frame.Actor.State.SeatName="RSI_Ursa_Rover_SCItem_Seat_"+station+"_123456789";
                frame.Actor.State.OperatorMode=ActorOperatorMode.Combat;
                frame.Actor.State.CrewRole=station=="Pilot"?ActorCrewRole.Unspecified:ActorCrewRole.Crew;
                if(RemoteTurret)frame.Turret=new(){LightAmplification=true};
            }
            if(OnFoot && LingeringShip)frame.Vehicle=new(){State=new(){Type=VehicleType.Spaceship,Name="Seat test"}};
            await writer.WriteAsync(frame);
            await Task.Delay(50,ctx.CancellationToken);
        }
    }
    public override Task<ListTriggerableActionsResponse> ListTriggerableActions(ListTriggerableActionsRequest r, ServerCallContext ctx)
    {
        Auth(ctx); Interlocked.Increment(ref Lists);
        var list=new ListTriggerableActionsResponse();
        foreach(var name in new[]{"test_ping","v_lights","v_power_toggle_thrusters","v_power_toggle_shields","v_toggle_landing_system","v_flightready","test_eject"})
            list.Actions.Add(new TriggerableAction{ActionName=name});
        list.Actions.Add(new TriggerableAction{ActionName="v_invoke_ping",Category="spaceship_radar",Holdable=true});
        if(LaunchActions)foreach(var kind in new[]{"decoy","noise"})
            list.Actions.Add(new TriggerableAction{ActionName=$"v_weapon_countermeasure_{kind}_launch"});
        if(DoorActions)foreach(var name in new[]{"v_toggle_all_doors","v_toggle_all_doorlocks"})
            list.Actions.Add(new TriggerableAction{ActionName=name});
        if(AtcAvailable)list.Actions.Add(new TriggerableAction{ActionName="v_atc_request"});
        if(SuitActions)foreach(var name in new[]{"toggle_flashlight","visor_wipe","emote_wave"})
            list.Actions.Add(new TriggerableAction{ActionName=name});
        if(PowerActions)foreach(var name in AllocationActions.Append("v_power_set_weapons_on"))
            list.Actions.Add(new TriggerableAction{ActionName=name});
        return Task.FromResult(list);
    }
    public override Task<TriggerGameActionResponse> TriggerGameAction(TriggerGameActionRequest r, ServerCallContext ctx)
    {
        Auth(ctx); Interlocked.Increment(ref Taps);
        LastAction=r.ActionName;
        Hold=r.HasHoldMs?r.HoldMs:null;
        if(SuitActions && OnFoot && !Menu && !r.HasHoldMs && r.ActionName is "toggle_flashlight" or "visor_wipe" or "emote_wave")
            return Task.FromResult(new TriggerGameActionResponse{Status=TriggerGameActionStatus.Ok});
        if(PowerActions && !r.HasHoldMs && (AllocationActions.Contains(r.ActionName)||r.ActionName=="v_power_set_weapons_on"))
            return Task.FromResult(new TriggerGameActionResponse{Status=RejectPriority?TriggerGameActionStatus.Filtered:TriggerGameActionStatus.Ok});
        if(AtcAvailable && !r.HasHoldMs && r.ActionName=="v_atc_request")
            return Task.FromResult(new TriggerGameActionResponse{Status=TriggerGameActionStatus.Ok});
        if(DoorActions && !r.HasHoldMs && r.ActionName=="v_toggle_all_doors")DoorsOpen=!DoorsOpen;
        else if(DoorActions && !r.HasHoldMs && r.ActionName=="v_toggle_all_doorlocks"){
            if(RejectLocks)return Task.FromResult(new TriggerGameActionResponse{Status=TriggerGameActionStatus.Filtered});
            if(!FreezeLocks)DoorsUnlocked=!DoorsUnlocked;
        }
        else if(r.ActionName=="v_invoke_ping"?Hold!=(PingTap?null:500u):r.ActionName is not ("test_ping" or "v_lights" or "v_power_toggle_thrusters" or "v_power_toggle_shields" or "v_weapon_countermeasure_decoy_launch" or "v_weapon_countermeasure_noise_launch")||r.HasHoldMs)throw new InvalidOperationException();
        return Task.FromResult(new TriggerGameActionResponse{Status=TriggerGameActionStatus.Ok});
    }
}

class Checks
{
    [System.Runtime.InteropServices.DllImport("user32.dll")]
    static extern int GetWindowLongW(IntPtr hwnd,int index);
    [System.Runtime.InteropServices.DllImport("user32.dll")]
    static extern IntPtr SendMessageW(IntPtr hwnd,int message,IntPtr wParam,IntPtr lParam);
    [System.Runtime.InteropServices.DllImport("user32.dll")]
    static extern IntPtr GetWindowLongPtrW(IntPtr hwnd,int index);
    [System.Runtime.InteropServices.DllImport("user32.dll")]
    static extern IntPtr CallWindowProcW(IntPtr proc,IntPtr hwnd,int message,IntPtr wParam,IntPtr lParam);

    [System.Runtime.InteropServices.DllImport("dwmapi.dll")]
    static extern int DwmGetWindowAttribute(IntPtr hwnd,int attribute,out int value,int size);
    // A visible test window covers the desktop in black and takes the user's clicks.
    static void CheckHidden(System.Windows.Application app)
    {
        foreach(System.Windows.Window w in app.Windows){
            var hwnd=new System.Windows.Interop.WindowInteropHelper(w).Handle;
            if(hwnd!=0&&(DwmGetWindowAttribute(hwnd,14,out var cloaked,4)!=0||cloaked==0))throw new Exception("Test window is visible on the desktop: "+w.Title);
        }
        Console.WriteLine("PASS "+app.Windows.Count+" test windows stay off the desktop");
    }

    static async Task CheckFocus(Cockpit window,bool protect,string name)
    {
        var hwnd=new System.Windows.Interop.WindowInteropHelper(window).Handle;
        var view=(WebView2CompositionControl)window.Content;
        for(int i=0;i<40;i++){
            bool noActivate=(GetWindowLongW(hwnd,-20)&0x08000000)!=0;
            if(noActivate==protect && view.Focusable!=protect){
                if(protect){
                    var mouse=SendMessageW(hwnd,0x21,hwnd,1);
                    // SendMessage rejects synthetic pointer IDs. Exercise the actual
                    // window procedure directly without touching the user's desktop.
                    var pointer=CallWindowProcW(GetWindowLongPtrW(hwnd,-4),hwnd,0x24B,0x10001,hwnd);
                    var focused=view.Focus();
                    if(mouse!=3 || pointer!=3 || focused || window.IsActive || view.IsKeyboardFocusWithin)
                        throw new Exception($"Unexpected cockpit focus on {name}. Mouse {mouse}, pointer {pointer}, Focus {focused}, active {window.IsActive}, keyboard {view.IsKeyboardFocusWithin}");
                }
                Console.WriteLine("PASS "+name);
                return;
            }
            await Task.Delay(50);
        }
        throw new Exception("Window activation policy failed on "+name);
    }

    [STAThread]
    static int Main()
    {
        HudTouch.Configure();
        var name=@"Local\VectorCockpit.Checks."+Guid.NewGuid();
        using(var first=Program.TryStart(name))
        using(var second=Program.TryStart(name))
            if(first is null || second is not null)throw new Exception("Duplicate dashboard accepted");
        using(var next=Program.TryStart(name))
            if(next is null)throw new Exception("Dashboard could not relaunch");
        Console.WriteLine("PASS single instance and relaunch");
        CursorChecks.Run();
        if(new CounterKeys("H","J",new(){{Game.AllocationActions[0],"H"}}).Valid ||
            new CounterKeys("","",new(){{"test_eject","K"}}).Valid ||
            new CounterKeys("","",new(){{Game.AllocationActions[0],"Alt+F5"}}).Valid)
            throw new Exception("Unexpected keyboard assignment allowed");
        var builder = WebApplication.CreateBuilder();
        builder.Logging.ClearProviders();
        builder.WebHost.ConfigureKestrel(k=>k.Listen(IPAddress.Loopback,0,l=>l.Protocols=HttpProtocols.Http2));
        builder.Services.AddGrpc();
        var server=builder.Build();
        server.MapGrpcService<Game>();
        server.StartAsync().GetAwaiter().GetResult();
        int result=1;
        var app=new System.Windows.Application();
        var profile = Path.Combine(Path.GetTempPath(),"EdgeChecks-"+Guid.NewGuid());
        JournalChecks.Run(profile);
        CheckBindings(profile);
        var window=new Cockpit(new Uri(server.Urls.Single()).Port, profile){
            Width=2560, Height=720, WindowStyle=System.Windows.WindowStyle.None,ResizeMode=System.Windows.ResizeMode.NoResize,
            ShowInTaskbar=false,ShowActivated=false,Opacity=0
        };
        window.Loaded+=async (_,_)=>{
            try {
                var view=(WebView2CompositionControl)window.Content;
                for(int i=0;i<120 && view.CoreWebView2==null;i++) await Task.Delay(100);
                if(view.CoreWebView2==null)throw new Exception("WebView2 did not initialize.");
                CheckHidden(app);
                // EDGE_CHECK_ONLY=stream runs these alone and =app runs the rest, so both can run at once.
                var only=Environment.GetEnvironmentVariable("EDGE_CHECK_ONLY");
                if(only!="app"){
                    await StreamChecks.Run(profile);
                    StreamChecks.Cover(profile);
                    await StreamChecks.Page(profile);
                }
                if(only=="stream"){Console.WriteLine("STREAM PASS");Environment.Exit(0);}
                await DeviceChecks.Run(profile);
                await Run(view.CoreWebView2);
                var protectedBytes=File.ReadAllBytes(Path.Combine(profile,"telemetry.dpapi"));
                if(protectedBytes.AsSpan().IndexOf(System.Text.Encoding.UTF8.GetBytes(Game.Pass))>=0)throw new Exception("Unprotected passphrase");
                Console.WriteLine("PASS test passphrase encrypted on disk");
                foreach(int width in new[] {1740,1280}){
                    window.Width=width; window.Height=width*9/32;
                    await Task.Delay(350);
                    string fit=await view.CoreWebView2.ExecuteScriptAsync(
                        "innerWidth==="+width+" && [...document.querySelectorAll('article')].every(a=>a.scrollHeight<=a.clientHeight+1)");
                    if(fit!="true")throw new Exception("Window layout failed at "+width);
                    Console.WriteLine("PASS window width "+width);
                    var panelFit=await view.CoreWebView2.ExecuteScriptAsync("""
                        (()=>{
                            const original=page;
                            setSource('Demo'); selectPage(defaults.pages.find(p=>p.id==='mfd'));
                            const cards=[...document.querySelectorAll('.mfd')];
                            const fit=cards.length===4 && cards.every(c=>c.scrollHeight<=c.clientHeight+1 &&
                                c.scrollWidth<=c.clientWidth+1) && [...document.querySelectorAll('.powerBank button')].every(b=>
                                b.clientHeight>0 && b.scrollWidth<=b.clientWidth+1 && b.scrollHeight<=b.clientHeight+1);
                            const body=cards[0].querySelector('.mfdBody');
                            body.innerHTML=service.display();
                            const serviceFit=body.querySelectorAll('.serviceRow').length===4 &&
                                [body,...body.querySelectorAll('.serviceList,.serviceRow')].every(r=>
                                    r.scrollWidth<=r.clientWidth+1 && r.scrollHeight<=r.clientHeight+1);
                            body.innerHTML=content({kind:'landing'});
                            const landingFit=body.querySelectorAll('.landingKeys button').length===4 &&
                                [body,...body.querySelectorAll('.landingPanel,.landingKeys button')].every(r=>
                                    r.scrollWidth<=r.clientWidth+1 && r.scrollHeight<=r.clientHeight+1);
                            selectPage(defaults.pages.find(p=>p.id==='mining'));
                            entry('refinery');
                            const orderFit=['entry','inputs','orderTotals'].every(id=>$(id).scrollWidth<=$(id).clientWidth+1)&&
                                document.querySelector('.refinery').scrollWidth<=document.querySelector('.refinery').clientWidth+1;
                            $('entry').close();
                            selectPage(defaults.pages.find(p=>p.id==='blueprints'));
                            blueprints.open();
                            const wikiFit=['blueprintView','wikiSearch','wikiRecipe','wikiTrack'].every(id=>$(id).scrollWidth<=$(id).clientWidth+1)&&
                                $('blueprintView').scrollHeight<=$('blueprintView').clientHeight+1 &&
                                [...document.querySelectorAll('.recipeBar button')].every(b=>b.clientHeight>0&&b.scrollWidth<=b.clientWidth+1);
                            $('blueprintView').close();
                            selectPage(defaults.pages.find(p=>p.id==='ground'));
                            const groundFit=document.querySelectorAll('.gKeys button').length===7 &&
                                [...document.querySelectorAll('.vectorGround article,.gKeys button')].every(b=>
                                    b.clientHeight>0 && b.scrollWidth<=b.clientWidth+1 && b.scrollHeight<=b.clientHeight+1);
                            selectPage(original); setSource('Offline');
                            return fit && serviceFit && landingFit && orderFit && wikiFit && groundFit;
                        })()
                        """);
                    if(panelFit!="true")throw new Exception("MFD layout failed at "+width);
                    Console.WriteLine("PASS MFD power layout at "+width);
                    Console.WriteLine("PASS MFD service layout at "+width);
                    Console.WriteLine("PASS MFD landing layout at "+width);
                    Console.WriteLine("PASS refinery entry and queue at "+width);
                    Console.WriteLine("PASS blueprint catalog at "+width);
                    Console.WriteLine("PASS Ground instruments and controls at "+width);
                }
                await CheckRestart(window,profile,new Uri(server.Urls.Single()).Port);
                result=0;
            } catch(Exception e) {Console.Error.WriteLine(e);}
            finally {if(window.IsLoaded)window.Close();app.Shutdown();}
        };
        app.Run(window);
        server.StopAsync().GetAwaiter().GetResult();
        return result;
    }

    static string Releases(string tag,string extra="")=>
        "[{\"tag_name\":\""+tag+"\",\"draft\":false,\"prerelease\":false,\"assets\":[{\"name\":\"App.zip\",\"download_count\":7},{\"name\":\"App.zip.sha256\",\"download_count\":90}]}"+extra+"]";
    static async Task CheckUpdates()
    {
        var now=new Version(1,1,0);
        const string later=",{\"tag_name\":\"v9.0.0\",\"draft\":false,\"prerelease\":true,\"assets\":[]},{\"tag_name\":\"v8.0.0\",\"draft\":true,\"prerelease\":false,\"assets\":[]},{\"tag_name\":\"nightly\",\"draft\":false,\"prerelease\":false,\"assets\":[]}";
        var newer=Updates.Read(Releases("v1.10.0",later),now);
        if(newer is not {state:"newer",version:"1.10.0",downloads:7})throw new Exception("Update comparison "+newer);
        if(Updates.Read(Releases("v1.1.0"),now).state!="current"||Updates.Read(Releases("v1.0.9"),now).state!="current"||Updates.Read("[]",now).state!="failed")throw new Exception("Current version reported as old");
        foreach(var bad in new[]{"{}","not json","[{}]"}){
            Updates.TestSource=()=>Task.FromResult(bad);
            if((await Updates.Check()).state!="failed")throw new Exception("Bad release list accepted");
        }
        Updates.TestSource=null;
        Console.WriteLine("PASS release comparison, ZIP download count and bad replies");
        if(Environment.GetEnvironmentVariable("EDGE_CHECK_UPDATES")=="1"){
            var live=await Updates.Check();
            if(live.state=="failed")throw new Exception("Live GitHub check failed");
            Console.WriteLine("PASS live GitHub release list "+live);
        }
    }

    static void CheckBindings(string profile)
    {
        const string decoy="v_weapon_countermeasure_decoy_launch",noise="v_weapon_countermeasure_noise_launch";
        const string assign="v_engineering_assignment_";
        var path=Path.Combine(profile,"actionmaps.xml");
        var standard=KeyHints.Read(profile);
        if(standard.items.Count!=12||standard.items.Values.Count(v=>v.key!="")!=6||
           standard.items[decoy].key!="H"||standard.items[noise].key!="J"||
           standard.items[assign+"weapons_increase"].key!="F5"||standard.items[assign+"engine_increase"].key!="F6"||
           standard.items[assign+"shields_increase"].key!="F7"||standard.items[assign+"reset"].key!="F8")
            throw new Exception("Default key choices");
        Console.WriteLine("PASS default single taps and no synthesized modifiers or holds");
        File.WriteAllText(path,"<!DOCTYPE ActionMaps [<!ENTITY x 'h'>]><ActionMaps><actionmap/></ActionMaps>");
        if(!KeyHints.Read(profile).source.Contains("unavailable"))throw new Exception("Profile DTD accepted");
        File.WriteAllText(path,"""
            <ActionMaps><ActionProfiles><actionmap name="spaceship_power">
              <action name="v_engineering_assignment_weapons_increase"><rebind input="kb1_k"/></action>
              <action name="v_engineering_assignment_engine_increase"><rebind input="kb1_ "/></action>
              <action name="v_engineering_assignment_shields_increase"><rebind input="kb1_lalt+f7"/></action>
              <action name="v_engineering_assignment_reset"><rebind input="kb1_l" activationMode="double_tap"/></action>
              <action name="unrelated"><rebind input="kb1_h"/></action>
              <action name="v_weapon_countermeasure_noise_launch"><rebind input="js1_button22"/></action>
            </actionmap></ActionProfiles></ActionMaps>
            """);
        var hints=KeyHints.Read(profile);
        if(hints.items[assign+"weapons_increase"].key!="K"||hints.items[noise].key!="J"||
           hints.items.Values.Count(v=>v.key!="")!=2||!hints.items[decoy].note.Contains("conflict"))
            throw new Exception("Keyboard override detection");
        Console.WriteLine("PASS LIVE profile custom keys, unbind, conflicts, modifiers and double taps");
        File.WriteAllText(path,"<ActionMaps><ActionProfiles><actionmap name='spaceship_defensive'><action name='"+decoy+"'><rebind input='js1_button21'/></action></actionmap></ActionProfiles></ActionMaps>");
    }

    static async Task CheckRestart(Cockpit window,string profile,int port)
    {
        var app=System.Windows.Application.Current;
        app.ShutdownMode=System.Windows.ShutdownMode.OnExplicitShutdown;
        var web=((WebView2CompositionControl)window.Content).CoreWebView2;
        await web.ExecuteScriptAsync("settingsView.open('set-screens');$('restoreWindows').click();$('settings').close();popTab(config.pages.find(p=>p.id==='mfd'))");
        for(int i=0;i<80&&app.Windows.Count<2;i++)await Task.Delay(100);
        var child=app.Windows.OfType<Cockpit>().Single(w=>w!=window);
        child.Left=45;child.Top=55;child.Width=950;child.Height=401;
        await web.ExecuteScriptAsync("openInstrument('systems')");
        for(int i=0;i<80&&app.Windows.Count<3;i++)await Task.Delay(100);
        var power=app.Windows.OfType<Cockpit>().Single(w=>w!=window&&w!=child);
        power.Width=531;power.Height=575;
        await web.ExecuteScriptAsync("localStorage.setItem(displayGroups.key,JSON.stringify([{id:'group:1',displays:['fuel','landing']}]));send('popout',{id:'group:1',label:'Group 1'})");
        for(int i=0;i<80&&app.Windows.Count<4;i++)await Task.Delay(100);
        await Task.Delay(700);
        bool OnTop(Cockpit w)=>(GetWindowLongW(new System.Windows.Interop.WindowInteropHelper(w).Handle,-20)&8)!=0;
        async Task Top(CoreWebView2 page,bool value,Func<bool> done,string name){
            await page.ExecuteScriptAsync("send('top',{value:"+(value?"true":"false")+"})");
            for(int i=0;i<40;i++){
                if(done()&&await page.ExecuteScriptAsync("$('onTop').getAttribute('aria-pressed')==='"+(value?"true":"false")+"'")=="true"){Console.WriteLine("PASS "+name);return;}
                await Task.Delay(50);
            }
            throw new Exception(name+" failed");
        }
        if(OnTop(window)||OnTop(child)||OnTop(power))throw new Exception("Windows start on top");
        var childPage=((WebView2CompositionControl)child.Content).CoreWebView2;
        for(int i=0;i<80&&await childPage.ExecuteScriptAsync("typeof pinned!=='undefined'&&pinned==='mfd'")!="true";i++)await Task.Delay(100);
        await Top(childPage,true,()=>OnTop(child)&&!OnTop(window)&&!OnTop(power),"one pop-out stays on top by itself");
        await CheckFocus(child,true,"a window on top keeps game focus");
        await Top(web,true,()=>OnTop(window)&&OnTop(child)&&OnTop(power),"a main window on top keeps its pop-outs above it");
        await CheckFocus(window,true,"the main window on top keeps game focus");
        await Top(web,false,()=>!OnTop(window)&&OnTop(child)&&!OnTop(power),"pop-outs return to their own choice");
        await Top(web,true,()=>OnTop(window)&&OnTop(power),"main window on top again");
        var count=Game.Taps;
        window.Close();
        var saved=new PanelLayout(profile);
        if(!saved.WasOpen("mfd")||saved.WasOpen("social")||saved.Get("mfd")==null)
            throw new Exception("Window list at shutdown");
        if(!saved.WasOpen("group:1"))throw new Exception("Display group missing at shutdown");
        if(!saved.WasOpen("instrument:systems"))throw new Exception("Detached power missing at shutdown");
        if(!saved.MainOnTop||!saved.Get("mfd")!.Top||saved.Get("group:1")!.Top)throw new Exception("Window on top choice at shutdown");
        var older=Path.Combine(profile,"older");
        Directory.CreateDirectory(older);
        File.WriteAllText(Path.Combine(older,"panels.json"),"{\"Positions\":{\"mfd\":{\"Display\":\"d\",\"X\":1,\"Y\":2,\"Width\":950,\"Height\":401,\"Full\":false}},\"Open\":[\"mfd\"]}");
        var previous=new PanelLayout(older);
        if(previous.MainOnTop||previous.Get("mfd") is not {Width:950,Top:false}||!previous.WasOpen("mfd"))throw new Exception("Window positions from an older version");
        Console.WriteLine("PASS older window positions load with on top off");
        var placement=new PanelPosition("dummy",9000,-20,1100,510,false).Fit(new(-1920,0,1920,1080));
        if(placement.X!=-1100||placement.Y!=0)throw new Exception("Placement outside display");
        Console.WriteLine("PASS pop-out persistence and placement on negative displays");
        var second=new Cockpit(port,profile){ShowInTaskbar=false,Opacity=0};
        second.Show();
        CheckHidden(app);
        for(int i=0;i<100;i++){
            var panel=app.Windows.OfType<Cockpit>().SingleOrDefault(w=>w.Title.EndsWith("   /   MFD"));
            var solo=app.Windows.OfType<Cockpit>().SingleOrDefault(w=>w.Title.EndsWith("   /   Power management"));
            var group=app.Windows.OfType<Cockpit>().SingleOrDefault(w=>w.Title.EndsWith("   /   Group 1"));
            if(group?.Content is WebView2CompositionControl gv && gv.CoreWebView2 is {} gw &&
               await gw.ExecuteScriptAsync("pinned==='group:1'&&mode==='Live'&&page.items.map(p=>p.display).join()==='fuel,landing'")=="true" &&
               panel?.Content is WebView2CompositionControl v && v.CoreWebView2 is {} core &&
               solo?.Content is WebView2CompositionControl sv && sv.CoreWebView2 is {} sw &&
               await sw.ExecuteScriptAsync("pinned==='instrument:systems'&&mode==='Live'&&!!document.querySelector('.powerBank')")=="true" &&
               await core.ExecuteScriptAsync("pinned==='mfd'&&mode==='Live'")== "true"){
                if(Math.Abs(solo.Width-531)>2||Math.Abs(solo.Height-575)>2)throw new Exception("Compact placement lost");
                Console.WriteLine("PASS independent power window restored beside full MFD");
                Console.WriteLine("PASS display group restored with its own displays");
                if(Math.Abs(panel.Width-950)>2||Math.Abs(panel.Height-401)>2||Game.Taps!=count)
                    throw new Exception($"Restored geometry or unexpected command {panel.Width} x {panel.Height}");
                await CheckFocus(panel,true,"restored MFD tap protection");
                if(!OnTop(second)||!OnTop(panel)||!OnTop(solo))throw new Exception("Window on top choice not restored");
                Console.WriteLine("PASS window on top is restored at launch");
                Console.WriteLine("PASS opted-in MFD restores size and reconnects with no taps");
                second.Close();
                return;
            }
            await Task.Delay(100);
        }
        throw new Exception("Missing restored MFD");
    }

    static async Task Run(CoreWebView2 web)
    {
        async Task<string> Js(string code) => await web.ExecuteScriptAsync(code);
        async Task Assert(string condition,string name)
        {
            for(int n=0;n<45;n++){
                if(await Js("Boolean("+condition+")")=="true"){Console.WriteLine("PASS "+name);return;}
                await Task.Delay(100);
            }
            throw new Exception(name+" failed. "+await Js("document.body.innerText.slice(0,320)"));
        }
        async Task Tap(string selector,CoreWebView2? target=null)
        {
            target??=web;
            // A dialog in another window can take longer than one fixed pause to open.
            for(int n=0;await target.ExecuteScriptAsync("!!document.querySelector("+JsonSerializer.Serialize(selector)+")?.getClientRects().length")!="true";n++){
                if(n==30)throw new Exception("Nothing to tap at "+selector);
                await Task.Delay(100);
            }
            var point=await target.ExecuteScriptAsync("(()=>{const {x,y,width,height}=document.querySelector("+JsonSerializer.Serialize(selector)+").getBoundingClientRect();return {x:x+width/2,y:y+height/2}})()");
            await target.CallDevToolsProtocolMethodAsync("Input.dispatchTouchEvent","{\"type\":\"touchStart\",\"touchPoints\":["+point+"]}");
            await target.CallDevToolsProtocolMethodAsync("Input.dispatchTouchEvent","{\"type\":\"touchEnd\",\"touchPoints\":[]}");
            await Task.Delay(150);
        }
        await Assert("document.querySelectorAll('article').length===10","flight display");
        await Assert("$('brand').textContent==='VECTOR COCKPIT' && document.title==='Vector Cockpit'","public dashboard branding");
        var cockpit=(Cockpit)System.Windows.Application.Current.MainWindow;
        var app=System.Windows.Application.Current;
        await CheckFocus(cockpit,true,"Flight refuses mouse, pointer and WebView keyboard activation");
        // Run the native message path against our invisible test window only.
        // A real pointer ID only exists during a physical contact.
        var handle=new System.Windows.Interop.WindowInteropHelper(cockpit).Handle;
        var input=cockpit.TouchInput;
        var desktop=new CursorChecks();
        using var guard=desktop.Create();
        input.Guard=guard;
        input.IsTouch=id=>id is 71 or 73;
        async Task<IntPtr> ScreenPoint(string selector){
            using var point=JsonDocument.Parse(await Js("(()=>{const r=document.querySelector('"+selector+"').getBoundingClientRect();return [r.x+r.width/2,r.y+r.height/2]})()"));
            var coords=((WebView2CompositionControl)cockpit.Content).PointToScreen(
                new System.Windows.Point(point.RootElement[0].GetDouble(),point.RootElement[1].GetDouble()));
            return ((int)coords.X & 0xffff) | ((int)coords.Y << 16);
        }
        void Pointer(int msg,IntPtr position,int id=71,bool expected=true){
            if(expected){
                CallWindowProcW(GetWindowLongPtrW(handle,-4),handle,msg,id,position);
                return;
            }
            bool handled=false;
            input.Handle(handle,msg,id,position,ref handled);
            if(handled!=expected)throw new Exception($"Wrong pointer disposition {msg:X}");
        }
        var buttonPoint=await ScreenPoint(".shipView");
        await Js("window.hudTaps=[];document.addEventListener('pointerdown',e=>hudTaps.push(e.pointerType),true)");
        Pointer(0x246,buttonPoint,72,false);
        Pointer(0x200,buttonPoint,71,false);
        Pointer(0x246,buttonPoint);
        Pointer(0x246,buttonPoint,73);
        Pointer(0x247,buttonPoint,73);
        CursorChecks.Check(desktop.Clip==CursorChecks.Pixel,"only the initiating HUD finger owns the pin");
        Pointer(0x245,buttonPoint);
        Pointer(0x247,buttonPoint);
        CursorChecks.Check(desktop.Clip==CursorChecks.Original,"HUD lift restores pointer bounds");
        await Assert("!followShip && hudTaps.join()==='touch'","a client touch reaches WebView once and mouse messages pass through");
        await CheckFocus(cockpit,true,"native HUD touch keeps focus protection");
        Pointer(0x246,buttonPoint);
        Pointer(0x24C,0);
        CursorChecks.Check(desktop.Clip==CursorChecks.Original,"capture loss restores pointer bounds");
        await Task.Delay(200);
        await Assert("!followShip && hudTaps.join()==='touch,touch'","lost contact cannot trigger a HUD button");
        Pointer(0x246,buttonPoint);
        Pointer(0x247,buttonPoint);
        await Assert("followShip && hudTaps.length===3","new touch works after cancellation");
        input.Guard=null;
        await FeatureChecks.Run(Js,Assert,selector=>Tap(selector));
        await CheckUpdates();
        await Assert("(()=>{const q=qrCells('http://192.168.100.100:2943/pair/ABCD2345');let n=2166136261;for(const c of q.flat().join(''))n=Math.imul(n^c.charCodeAt(0),16777619)>>>0;return q.length===29&&n===2877747159})()","scan code matches the reference encoder");
        await Assert("$('updateInfo').textContent==='Version 1.4.0'","settings show this build's version");
        await Assert("""
            (()=>{
              const kept=data,page0=page,saved=structuredClone(config),root=document.documentElement.style,accent=()=>root.getPropertyValue('--a');
              const go=(id,change)=>{data={...demo,...change};selectPage(config.pages.find(p=>p.id===id));return accent()};
              const stock=name=>brands.list.find(b=>b[0]===name)[1];
              const names=[['Drake Interplanetary','Drake'],['DRAK','Drake'],['Aegis Dynamics','Aegis'],['Anvil Aerospace','Anvil'],['Roberts Space Industries','RSI'],['Musashi Industrial & Starflight Concern','MISC'],['MISC','MISC'],
                ['Consolidated Outland','Consolidated Outland'],['Origin Jumpworks GmbH','Origin'],['Crusader Industries','Crusader'],['Argo Astronautics','Argo'],['Esperia Inc.','Esperia'],['Gatac Manufacture','Gatac'],['Mirai','Mirai'],['Kruger Intergalactic','Kruger'],["Grey's Market","Grey's Market"]]
                .every(([maker,name])=>go('flight',{maker,ship:''})===stock(name));
              const byName=go('flight',{maker:'',ship:'DRAK Buccaneer'})===stock('Drake');
              const hull=hullLight.flat().every(c=>CSS.supports('color',c))&&hullTint===stock('Drake');
              const everywhere=['mfd','systems','weapons','nav'].every(id=>go(id,{maker:'Drake'})===stock('Drake'));
              const turret=[[{maker:'Aegis Dynamics',ship:'Aegis Hammerhead'},'Aegis'],[{maker:'',ship:'',seat:'DRAK_Cutlass_SCItem_Seat_Turret_1020183900330'},'Drake'],[{maker:null,ship:null,seat:'CRUS_Starlifter_Turret_Remote'},'Crusader']]
                .every(([d,name])=>go('weapons',{context:'weapons',...d})===stock(name))&&go('mining',{context:'mining',maker:'Argo Astronautics',ship:'Argo MOLE'})===stock('Argo');
              const ground=[{maker:'RSI',vehicleType:'Ground'},{maker:'',ship:'',seat:'RSI_Ursa_Rover_SCItem_Seat_Turret'},{maker:'',ship:'',roverSeat:'Passenger'},{maker:'',ship:'',seat:'Miscellaneous seat'}]
                .every(d=>go('weapons',{context:'weapons',...d})===config.accent)&&go('mining',{context:'mining',maker:'Greycat Industrial',vehicleType:'Ground'})===config.accent;
              const own=[['mining',{maker:'Drake'}],['blueprints',{maker:'Drake'}],['flight',{maker:'Drake',context:'foot'}],['flight',{maker:'Drake',context:'ground'}],['flight',{maker:'Unknown Yard',ship:'Test'}]].every(([id,d])=>go(id,d)===config.accent)&&hullTint==='';
              go('flight',{maker:'Drake'});settingsView.open('set-look');
              const row=!$('brandRow').hidden&&$('brandRow').textContent.trim()==='Drake color';
              $('brandColor').value='#12ab34';$('brandColor').onchange();const custom=accent()==='#12ab34'&&go('flight',{maker:'Aegis'})===stock('Aegis')&&go('flight',{maker:'Drake'})==='#12ab34';
              $('brandColors').click();const off=accent()===config.accent&&$('brandRow').hidden&&readLayout().brandColors===false;
              $('brandColors').click();$('lookReset').click();const back=accent()===stock('Drake');
              $('settings').close();config=saved;page=config.pages.find(p=>p.id===page0.id);data=kept;save();
              return names&&byName&&hull&&everywhere&&turret&&ground&&own&&row&&custom&&off&&back;
            })()
            ""","ship brand colors follow the maker and turret seat, stay off other screens and can be changed or switched off");
        await Assert("""
            (()=>{
              const lab=hex=>{
                const [r,g,b]=channels(hex).map(n=>n/255).map(v=>v>.04045?((v+.055)/1.055)**2.4:v/12.92),f=t=>t>.008856?Math.cbrt(t):7.787*t+16/116;
                const x=f((.4124*r+.3576*g+.1805*b)/.95047),y=f(.2126*r+.7152*g+.0722*b),z=f((.0193*r+.1192*g+.9505*b)/1.08883);
                return [116*y-16,500*(x-y),200*(y-z)];
              };
              const style=getComputedStyle(document.documentElement),signals=['--ok','--levelLow','--warn','--levelCritical'].map(k=>lab(style.getPropertyValue(k).trim()));
              return brands.list.every(b=>signals.every(s=>Math.hypot(...lab(b[1]).map((v,i)=>v-s[i]))>=20));
            })()
            ""","brand colors stay distinct from the good, low, caution and critical colors");
        await Assert("$('updateReady').hidden&&config.updates===undefined","no update notice before a check");
        Updates.TestSource=()=>Task.FromResult(Releases("v99.0.0"));
        await Assert("""
            (()=>{
              const kept=data,page0=page;
              const names=[['GATS_BallisticGatling_S1_1020183900325','YellowJacket GT-210 Gatling','Size 1'],['KLWE_LaserRepeater_S3_1020183900355','CF-337 Panther Repeater','Size 3'],
                ['APAR_BALLISTICGATLING_S4_1020183900323','Revenant Gatling','Size 4'],['KLWE_PlasmaThing_S2_New_1020183900323','Klaus & Werner Plasma Thing New','Size 2'],
                ['ZZZZ_IonLance_S5_1020183900323','ZZZZ Ion Lance','Size 5'],['Laser repeater','Laser repeater','']];
              const guns=names.every(([raw,name,size])=>weaponName(raw)===name&&weaponSize(raw)===size);
              const gear=[['ksar rifle energy 01','Karna Rifle'],['klwe pistol energy 01 black01','Arclight Pistol'],['oct glasses 01 03 01','Octagon glasses'],['srvl combat medium helmet 01 01 01','srvl combat medium helmet'],
                ['DRAK Buccaneer','Drake Buccaneer'],['OOC Stanton 2b Daymar','Daymar'],['test helmet','test helmet'],['0.125','0.125'],['','']].every(([raw,name])=>logName(raw)===name);
              const seats=gear&&seatName('DRAK_Buccaneer_SCItem_Seat_Pilot_1020183900330')==='Pilot seat'&&seatName('CRUS_Star_Runner_Seat_Copilot')==='Copilot seat'&&seatName('Flight')==='Flight'&&seatName(null)===''&&
                [['AEGS_Hammerhead_GS_Turret_Side_Back_Left','Rear left turret'],['AEGS_Hammerhead_GS_Turret_SideFrontRight_SCItem_Seat_1020183900330','Front right turret'],
                 ['RSI_Polaris_Turret_Side_Left','Left turret'],['RSI_Polaris_Turret_Top_Left_933','Top left turret'],['RSI_Constellation_Phoenix_GS_Turret_Upper','Upper turret'],
                 ['DRAK_Corsair_Turret_Manned','Turret'],['RSI_Perseus_MannedTurret_Bottom','Bottom turret'],['DRAK_Ironclad_MannedTurret_Bottom_Assault','Bottom assault turret'],
                 ['RSI_Polaris_SCItem_Remote_Turret_RearTop','Top rear remote turret'],['RSI_Constellation_GS_Phoenix_Copilot_Right_SCItem_Seat','Right copilot seat'],
                 ['DRAK_Cutlass_SCItem_Seat_Turret_1020183900330','Turret'],['RSI_Polaris_SCItem_Seat_Captain','Captain seat']].every(([raw,name])=>seatName(raw)===name);
              data={...demo,role:'Pilot',seat:'DRAK_Buccaneer_SCItem_Seat_Pilot_1020183900330',preset:'',armament:names.map(([name])=>({name,ready:true,powered:true,selected:true}))};
              selectPage(config.pages.find(p=>p.id==='weapons'));
              const text=$('grid').innerText+$('stats').textContent,shown=text.toUpperCase().includes('CF-337 PANTHER REPEATER')&&!/\d{8}|SCITEM/i.test(text);
              data=kept;selectPage(page0);
              return guns&&seats&&shown;
            })()
            ""","weapon and seat names are readable and unknown items keep their words");
        await Tap("#style");
        await Assert("$('settings').open&&[...$('settingsNav').children].map(b=>b.textContent).join()==='Game link,Game keys,Look,Warnings,Screens,Phone or tablet,Stream overlay,Updates'&&!$('set-look').hidden&&$('live').offsetParent===null","one settings window holds every section");
        await Tap("#settingsNav [data-section=set-updates]");
        await Assert("$('updates').checked","launch check is on by default");
        await Js("$('updateCheck').scrollIntoView({block:'center'})");
        await Tap("#updateCheck");
        await Assert("$('updateInfo').textContent==='Version 99.0.0 is available · 7 downloads'&&$('updateReady').textContent==='Update 99.0.0'","manual check reports the new version and download count");
        await Js("$('settings').close()");
        await Tap("#updateReady");
        await Assert("$('updateView').open&&$('updateText').textContent.includes('99.0.0')","footer notice opens the update window");
        await Tap("#updateView [data-close]");
        Updates.TestSource=()=>Task.FromResult("broken");
        await Js("checkUpdate(true)");
        await Assert("$('updateInfo').textContent.startsWith('Could not reach')&&!$('updateCheck').disabled","failed check says so and can be retried");
        Updates.TestSource=()=>Task.FromResult(Releases("v1.0.0"));
        await Js("checkUpdate(true)");
        await Assert("$('updateReady').hidden&&$('updateInfo').textContent.includes('is up to date')","current version clears the notice");
        Updates.TestSource=null;
        await Tap("#style");
        await Assert("!$('set-updates').hidden","settings reopen at the last section");
        await Tap("#settingsNav [data-section=set-look]");
        await Tap("#name");
        await CheckFocus(cockpit,false,"deliberate text entry enables keyboard focus");
        await Tap("#settings [data-close]");
        await Assert("!$('settings').open","settings close after text input");
        await CheckFocus(cockpit,true,"closing settings restores tap protection");
        await Assert("fleet.rows.length>=100 && fleet.rows.every(r=>r.names.every(n=>fleet.lookup(n)===r) && r.faces.length>0 && r.faces.every(f=>f.vertices.every(v=>v.every(Number.isFinite))))","all hull aliases resolve to finite geometry");
        await Assert("""Object.entries({"Mercury":["Mercury"],"Hornet":["F7C Hornet Wildfire Mk I","F7C-M Super Hornet Heartseeker Mk I"],"Lightning":["F8C Lightning Executive Edition"],"Valkyrie":["Valkyrie Liberator Edition"],"Carrack":["Carrack w/C8X","Carrack Expedition w/C8X"],"Gladius":["Gladius Pirate Edition"],"Sabre":["Sabre Raven EX"],"Aurora":["Aurora Mk I SE"],"Constellation":["Constellation Mk IV Aquila","Constellation Mk IV Andromeda","Constellation Mk IV Taurus","Constellation Mk IV Phoenix"],"MPUV":["MPUV"],"Wolf":["L-22 Alpha Wolf"]}).every(([hull,aliases])=>aliases.every(n=>fleet.lookup(n)?.label===hull))""","16 additional matrix names map to their correct hull families");
        await Assert("fleet.lookup('CRUS_Spirit_C1')===fleet.lookup('Crusader C1 Spirit') && fleet.lookup('Drake Cutlass Black')===fleet.lookup('Cutlass Red') && !fleet.lookup('Unknown fighter')","manufacturer and variant matching");
        await Assert("""
            Object.entries({Golem:'DRAK',MOLE:'ARGO',Fortune:'MISC',Starfarer:'MISC',Vulture:'DRAK',Reclaimer:'AEGS',Nomad:'CNOU'}).every(([model,maker])=>
              [model+" Teach's Special",maker+'_'+model+'_Teach',maker+' '+model+' Teach’s Special'].every(name=>
                fleet.teach(name)===model&&fleet.lookup(name)===fleet.lookup(model))&&!fleet.teach(model))&&
              !fleet.lookup("Drake Golem OX Teach's Special")&&!fleet.lookup("Prospector Teach's Special")
            ""","seven Teach's Specials match telemetry and internal names without guessing other variants");
        await Assert("""
            (()=>{
              const ships=[
                ["Shiv","Grey's Market Shiv","GLSN_Shiv"],
                ["Basher","Grey's Market Basher","GLSN_Basher"],
                ["Tiburon","Aegis Dynamics Tiburon","AEGS_Tiburon"],
                ["MOTH","Argo Astronautics MOTH","ARGO_MOTH"],
                ["Pitbull","Drake Interplanetary Pitbull","DRAK_Pitbull"],
                ["Marauder","Drake Interplanetary Marauder","DRAK_Marauder"],
                ["Tyilui","Gatac Manufacture Tyilui","GAMA_Tyilui"],
                ["Hyūn","Gatac Manufacture Hyūn","GAMA_Hyun"],
                ["S-65 Stingray","Kruger Intergalactic S-65 Stingray","KRIG_S65_Stingray"],
                ["Starlite","MISC Starlite","MISC_Starlite"],
                ["M80","Origin Jumpworks M80","ORIG_m80"],
                ["Hermes","Roberts Space Industries Hermes","RSI_Hermes"],
                ["Skylark","Roberts Space Industries Skylark","RSI_Skylark"]
              ];
              return ships.every(([name,full,id])=>{
                const row=fleet.lookup(name);
                return row?.label===name && fleet.lookup(full)===row && fleet.lookup(id)===row;
              }) && fleet.lookup('GREY_Shiv')===fleet.lookup('Shiv')
                && fleet.lookup('KRIG_S65_Stingray_BALLISTIC')===fleet.lookup('S-65 Stingray');
            })()
            ""","13 spacecraft match display, manufacturer and class names");
        await Assert("new Set(fleet.rows.map(r=>JSON.stringify(fleet.lookup(r.names[0]).faces))).size===fleet.rows.length","separate hull entries have distinct geometry");
        await Assert("$('grid').classList.contains('vectorFlight') && document.querySelectorAll('.vKeys .lever').length===10 && document.querySelector('.vScope .aft').textContent.includes('65%')","Vector deck and rear shield");
        await Tap("#layout");
        await Assert("!$('grid').classList.contains('vectorFlight') && document.querySelector('.vehicle .integrity')","editable grid remains available");
        await Tap("#layout");
        await Assert("$('grid').classList.contains('vectorFlight')","restore Vector");
        await Assert("[...document.querySelectorAll('.vehicle .shieldArc')].map(a=>a.dataset.face).join()==='front,back,left,right'","directional ship shield quadrants");
        const string hullProbe="window.hullPoints=()=>Array.from(document.querySelectorAll('.airframe polygon:not(.jet)'),p=>p.getAttribute('points')).sort().join('|');";
        await Js(hullProbe+"""
            window.demoPose=hullPoints();
            window.demoRing=document.querySelector('.shieldArc').innerHTML;
            """);
        await Task.Delay(290);
        await Assert("demoPose.length>0 && (demoPose!==hullPoints())===!matchMedia('(prefers-reduced-motion: reduce)').matches && demoRing===document.querySelector('.shieldArc').innerHTML","demo moves hull independently of shield ring and respects reduced motion");
        await Assert("hullLight.flat().every(c=>CSS.supports('color',c)) && [...document.querySelectorAll('.airframe polygon')].every(p=>getComputedStyle(p).fill!=='none')","facet lighting uses valid opaque colors");
        await Assert("""
            (()=>{
              const old=data;
              try{
                const nav={...demo,ship:'Crusader Mercury Star Runner',role:'Crew',seat:'CRUS_Star_Runner_Seat_Copilot',
                  mode:'Navigation',shieldGen:'Off',emitters:'Off',alerts:[1,1,1,2],shields:0,faces:[0,0,0,0]};
                data=nav;refresh();
                const shield=document.querySelector('.vScope .shield');
                if(!shield.textContent.includes('NAV')||shield.querySelector('b').textContent!=='0%'||
                  document.querySelectorAll('.vScope .shieldArc').length!==4||
                  document.querySelector('.vScope .levelCritical,.vScope [stroke="#983846"]'))return false;
                for(const faces of [[0],[0,0],nav.faces]){
                  data={...nav,faces};
                  for(const markup of [shipHud(),mfdShip(),defence()]){
                    if(!markup.includes('Shields · NAV')||markup.includes('levelCritical')||markup.includes('#983846'))return false;
                  }
                }
                for(const change of [{mode:'Scm'},{alerts:[1,1,1,5]},{faces:[0,1,0,0]},{shieldGen:'On',emitters:'On',alerts:[]}]){
                  data={...nav,...change};refresh();
                  if(!document.querySelector('.vScope .shield b.levelCritical')||!shieldScope().includes('#983846'))return false;
                }
                data={...nav,shields:null,faces:null};refresh();
                if(document.querySelector('.vScope .shield b').textContent!=='—'||document.querySelector('.vScope .shieldArc'))return false;
                data={...nav,mode:'Scm',shields:87,faces:[90,80,85,93],shieldGen:'On',emitters:'On'};refresh();
                return document.querySelector('.vScope .shield b').textContent==='87%'&&
                  !document.querySelector('.vScope .shield').textContent.includes('NAV');
              }finally{data=old;refresh()}
            })()
            ""","MSR copilot NAV shields, power, alerts, missing telemetry and SCM recovery");
        await Js("data={...demo,health:19,food:20,water:50,hull:49,shields:0,faces:[50,49,20,19],boost:0,quantum:35,hydrogen:null,oxygen:12};refresh()");
        await Assert("""
            (()=>{
              const color=s=>getComputedStyle(document.querySelector(s)).color;
              const red='rgb(255, 106, 117)',yellow='rgb(255, 216, 77)';
              return color('.suit span:first-child b')===red && color('.suit span:nth-child(2) b')===yellow &&
                color('.suit span:last-child b')==='rgb(237, 249, 255)' && color('.sector.hull b')===yellow &&
                color('.sector.shield b')===red && color('.vScope .aft')===yellow && color('.vScope .starboard b')===red &&
                color('.vBoost b')===red && color('.vTank:last-child b')===yellow &&
                document.querySelector('.vTank b').textContent==='—' && ![red,yellow].includes(color('.vTank b'));
            })()
            ""","Flight yellow under 50, red under 20, zero distinct from missing data");
        await Js("selectPage(config.pages.find(p=>p.id==='foot'))");
        await Assert("['.personal .pair:has(+.track) b','.oxygen .read b'].every(s=>getComputedStyle(document.querySelector(s)).color==='rgb(255, 106, 117)') && getComputedStyle(document.querySelector('.food .read b')).color==='rgb(255, 216, 77)'","On Foot health, oxygen and nutrition alerts");
        await Js("data=demo;selectPage(config.pages.find(p=>p.id==='flight'))");
        await Assert("getComputedStyle(document.querySelector('.suit span:first-child b')).color==='rgb(237, 249, 255)'","recovered health clears the warning");
        await Assert("(()=>{const old=data.faces;data.faces=[0];const bubble=shieldScope();data.faces=[];const absent=shieldScope();data.faces=old;return bubble.includes('bubble')&&bubble.includes('#983846')&&!absent.includes('shieldArc')})()","depleted bubble distinct from missing shields");
        await Assert("""
            (()=>{
              const old=data,draw=faces=>{data={...demo,faces};const box=document.createElement('div');box.innerHTML=shieldScope()+vector.draw({kind:'vehicle'});data=old;return box.querySelector('svg')};
              const walls=svg=>[...svg.querySelectorAll('.wall')].map(w=>w.style.getPropertyValue('--charge')).join();
              const bubble=draw([60]),pair=draw([80,30]),quad=draw([100,75,50,0]);
              data={...demo,faces:[60],shields:60};const words=defence()+mfdShip();data=old;
              return words.includes('Shields · 360°')&&!words.includes('Bubble')&&walls(bubble)==='0.60'&&bubble.querySelectorAll('.shieldArc.bubble').length===1&&
                walls(pair)==='0.80,0.30'&&walls(quad)==='1.00,0.75,0.50,0.00'&&quad.querySelectorAll('.wall.spent').length===1&&
                !pair.querySelector('.bubbleSkin')&&!draw([]).querySelector('.wall');
            })()
            ""","shield walls follow the reported layout and each face charge");
        await Assert("config.auto===true && $('auto').getAttribute('aria-pressed')==='true'","automatic HUD enabled by default");
        await Assert("!config.voice&&!config.restoreWindows&&$('flightWarning').hidden","voice and window restore opt-in, demo silent");
        await Assert("""
            (()=>{
                const f=flightMonitor(), a={...demo,stance:'Seated',travel:'Idle',alerts:[],power:'On',hull:100,faces:[90,90,90,90]};
                f.sample(a,100);f.sample({...a,faces:[90,90,76,90],hull:98},200);f.draw(250);
                const hit=!!document.querySelector('.shieldArc.lossFlash[data-face=left]')&&document.querySelectorAll('.shieldArc.lossFlash').length===1&&
                    !!document.querySelector('.hull.lossFlash')&&$('flightWarning').hidden;
                f.draw(1100);
                const clear=!document.querySelector('.lossFlash');
                f.sample({...a,ship:'Other',faces:[1,2,3,4]},1150);f.draw(1150);
                const transfer=!document.querySelector('.lossFlash');
                f.sample(a,1200);f.sample({...a,shieldGen:'Off',faces:[0,0,0,0]},1300);f.draw(1300);
                return hit&&clear&&transfer&&!document.querySelector('.lossFlash');
            })()
            ""","shield face and hull loss, expiration, ship changes and power-off suppression");
        await Assert("""
            (()=>{
                const f=flightMonitor(), a={...demo,stance:'Seated',travel:'Idle',alerts:[]};
                a.alerts[9]=3;
                const minor=f.sample(a,100)==='missile'&&!f.sample(a,200);
                const lock=(f.draw(210),$('flightWarning').textContent==='Missile lock'&&$('flightWarning').classList.contains('caution'));
                a.alerts[9]=6;f.sample(a,250);f.draw(260);
                const steady=$('flightWarning').textContent==='Missile lock'&&$('flightWarning').classList.contains('danger')&&!$('alertBanner').hidden;
                a.alerts[9]=5;
                const major=f.sample(a,300)==='incoming'&&!f.sample(a,400);
                a.alerts[9]=6;f.sample(a,420);
                f.draw(450);
                const badge=$('flightWarning').classList.contains('danger')&&$('flightWarning').textContent==='Incoming missile';
                f.draw(1500);
                const gone=$('flightWarning').hidden;
                f.sample(a,1600);f.draw(1610);
                const fresh=$('flightWarning').textContent==='Missile lock';
                f.draw(3000);
                return minor&&lock&&steady&&major&&badge&&gone&&fresh;
            })()
            ""","missile lock and launch, held launch, severity, voice deduplication, escalation and stale reset");
        await Assert("""
            (()=>{
                const f=flightMonitor(), a={...demo,ship:'Hammerhead',seat:'Gunner',vehicleType:'Spaceship',context:'ship',stance:'Seated',mode:'SCM',travel:'Idle',landed:'On',hull:100,air:'Safe',alerts:[]};
                let t=0;const run=(ms,change={})=>{Object.assign(a,change);let cue;for(const end=t+ms;t<end;){t+=500;cue=f.sample(a,t)||cue}f.draw(t);return cue};
                const light=n=>{const alerts=[];alerts[9]=n;return {alerts}};
                const text=()=>$('flightWarning').hidden?'':$('flightWarning').textContent,red=()=>!$('alertBanner').hidden&&document.body.dataset.missile==='danger';
                const flying=run(58000,light(5))==='incoming'&&text()==='Incoming missile'&&red();
                run(4000,light(6));
                const old=text()==='Missile light still on'&&$('flightWarning').classList.contains('caution')&&!red()&&$('alertBanner').hidden;
                run(2000,{mode:'NAV'});run(2000,{seat:'Pilot'});
                const moved=text()==='Missile light still on'&&!red();
                run(1000,{hull:20});const hull=text()==='Hull critical';run(1000,{hull:100});
                run(1000,light(5));const flash=text()==='Incoming missile'&&red();
                run(62000);const again=text()==='Missile light still on';
                run(1000,light(1));const off=text()==='';
                run(1000,light(5));const fresh=text()==='Incoming missile'&&red();
                run(62000);run(1000,{ship:'Gladius'});const other=text()==='Incoming missile'&&red();
                f.reset();f.draw(t);
                return flying&&old&&moved&&hull&&flash&&again&&off&&fresh&&other;
            })()
            ""","a missile light stuck on steps down after a minute, unmasks other warnings and rearms on a new flash, light or ship");
        await Assert("""
            (()=>{
              const kept=data,paint=n=>{data={...demo,hull:n};const box=document.createElement('div');box.innerHTML=shieldScope(false);data=kept;return box};
              const mesh=fleet.lookup(demo.ship).faces.filter(f=>f.tone<4).length;
              const red=box=>[...box.querySelectorAll('polygon')].filter(p=>{const c=(p.getAttribute('fill')||'').match(/\d+/g);return c&&!p.classList.contains('jet')&&+c[0]>+c[2]}).length;
              return red(paint(100))===0&&red(paint(null))===0&&Math.abs(red(paint(50))/mesh-.5)<.12&&red(paint(80))<red(paint(40))&&
                !paint(1).querySelector('.wreck')&&paint(0).querySelectorAll('.wreck').length===mesh;
            })()
            ""","hull damage share, missing hull stays clean and only zero breaks the drawing");
        await Assert("""
            (()=>{
              const f=flightMonitor(),s={...demo,stance:'Seated',landed:'Off',alerts:[],hull:100,faces:[50,50,50,50],travel:'Idle',radar:300,climb:-10};
              const quiet=!f.sample(s,100);
              const steep=f.sample({...s,climb:-90},200)==='pullup';
              const landed=!f.sample({...s,climb:-90,landed:'On'},300);
              config.lowAltitude=false;
              const g=flightMonitor(),muted=!g.sample({...s,climb:-90},100);
              delete config.lowAltitude;
              const h=flightMonitor(),unknown=!h.sample({...s,climb:-90,radar:null},100);
              return quiet&&steep&&landed&&muted&&unknown;
            })()
            ""","pull up needs a fast descent near the ground and can be turned off");
        await Assert("""
            (()=>{
              const s={...demo,stance:'Seated',landed:'Off',alerts:[],hull:100,faces:[50,50,50,50],travel:'Idle',air:'Safe',climb:-100};
              const f=flightMonitor(),say=(radar,t,more)=>{const cue=f.sample({...s,radar,...more},t);f.draw(t);return (cue||'')+'|'+($('flightWarning').hidden?'':$('flightWarning').textContent)+'|'+$('flightWarning').className};
              const far=say(1200,100).startsWith('||'),early=say(900,200)==='terrain|Terrain|caution',edge=say(1050,300)==='|Terrain|caution';
              const close=say(450,400)==='pullup|Pull up|danger',held=say(530,500)==='|Pull up|danger',back=say(700,600)==='|Terrain|caution',clear=say(1200,700).startsWith('||');
              const slow=flightMonitor(),landing=!slow.sample({...s,radar:50,climb:-15},100);
              const hurt=flightMonitor(),hull=hurt.sample({...s,radar:900,hull:20},100)==='hull';
              f.draw(3000);
              return far&&early&&edge&&close&&held&&back&&clear&&landing&&hull;
            })()
            ""","terrain warns before pull up, holds on the edge, stays quiet when slow and yields to hull critical");
        await Assert("""
            (()=>{
              const f=flightMonitor(),s={...demo,stance:'Seated',landed:'Off',alerts:[],hull:100,power:'On',travel:'Idle',faces:[40,0,0,0]};
              const charging=flightMonitor(),empty={...s,faces:[0,0,0,0]};
              const start=!charging.sample(empty,100)&&!charging.sample(empty,200);
              f.sample(s,100);
              const down=f.sample(empty,200)==='shields',off=flightMonitor();
              off.sample(s,100);
              return start&&down&&!off.sample({...empty,shieldGen:'Off'},200);
            })()
            ""","shields down only after a powered shield was seen with charge");
        await Assert("""
            (()=>{
              const foot={...demo,stance:'OnFoot',context:'foot',vehicleType:null,ship:null,air:'Unsafe',oxygen:12};
              const f=flightMonitor(),low=f.sample(foot,100)==='oxygen'&&!f.sample(foot,200);
              f.draw(250);
              const shown=!$('flightWarning').hidden&&$('flightWarning').textContent==='Oxygen low'&&!$('alertBanner').hidden;
              f.draw(1500);
              const stale=$('flightWarning').hidden&&$('alertBanner').hidden,g=flightMonitor();
              return low&&shown&&stale&&!g.sample({...foot,air:'Safe'},100)&&!g.sample({...foot,oxygen:null},200);
            })()
            ""","low suit oxygen warns on foot only without breathable air, then expires");
        await Assert("""
            (()=>{
              const old=mode;mode='Live';
              try{
                const s={...demo,stance:'Seated',alerts:[],travel:'Aligning',distance:1000},f=flightMonitor(),late=flightMonitor(),stopped=flightMonitor();
                f.sample(s,100);f.sample({...s,travel:'Traveling'},200);f.sample({...s,travel:'Traveling',distance:250},300);
                const half=f.trip()===75;
                f.sample({...s,travel:'Traveling',distance:4},400);f.sample({...s,travel:'Cooldown',destination:null},500);
                const done=f.arrived()==='Hurston'&&f.trip()===null;
                f.sample({...s,travel:'Idle'},1400);
                for(let t=2300;t<9000;t+=900)f.sample({...s,travel:'Idle'},t);
                late.sample({...s,travel:'Traveling'},100);
                const unknown=late.trip()===null;
                stopped.sample(s,100);stopped.sample({...s,travel:'Traveling'},200);stopped.sample({...s,travel:'Traveling',distance:600},300);stopped.sample({...s,travel:'Cooldown'},400);
                return half&&done&&!f.arrived()&&unknown&&!stopped.arrived();
              }finally{mode=old}
            })()
            ""","quantum progress, arrival, unknown start and interrupted travel");
        await Assert("['LOC RR S2 L4','OOC Stanton 2 Crusader','NewBabbage LOC','LOC rs ext stan-pyro jp1','rs ext pyro2 l4','levski all-001','TEST Ship','sand red','NavPoint Dynamic',''].map(placeName).join('|')==='CRU-L4|Crusader|New Babbage|Stanton to Pyro gateway|Pyro 2 L4|Levski||||'","quantum points get names only when the code is clear");
        await Assert("""
            (()=>{
              const s={...demo,destination:'Hurston',mode:'Navigation'},say=change=>{const q=quantumStatus({...s,...change});return q?q.place+'|'+q.words:''};
              const log=flights=>({travel:'Idle',spool:100,calibration:0,destination:null,journal:{status:'Local log',flights}});
              const chosen={label:'Route selected',value:'OOC Stanton 2b Daymar'};
              return say({travel:'Aligning',spool:99.7,calibration:20})==='Hurston|Spooling'&&quantumStatus({...s,travel:'Aligning',spool:99.7}).spool===99&&
                say({travel:'Aligning',spool:100,calibration:40})==='Hurston|Calibrating'&&say({travel:'Aligning',spool:100,calibration:100})==='Hurston|Ready to jump'&&
                say({travel:'Aligning',spool:null,calibration:null,destination:null})==='Unnamed target|Aligning'&&say({travel:'Traveling',destination:null})==='Unnamed destination|In quantum'&&
                say({travel:'Idle',spool:40,calibration:0})==='Hurston|Spooling'&&say({travel:'Idle',spool:100,calibration:30})==='Hurston|Calibrating'&&say({travel:'Idle',spool:100,calibration:0})==='Quantum drive|Ready'&&
                say({travel:'Idle',spool:40,mode:'Scm'})===''&&say({travel:'Cooldown'})==='Quantum drive|Cooling down'&&say({travel:'Off'})==='Quantum drive|Off'&&say({travel:'Off',mode:'Scm'})===''&&say({travel:null})===''&&
                say({travel:'Idle',spool:100,calibration:0,modeReady:false})==='Quantum drive|NAV spooling'&&say(log([{label:'Fuel estimate (raw)',value:'1'},chosen]))==='Daymar|Ready'&&
                say(log([{label:'Quantum arrival',value:'x'},chosen]))==='Quantum drive|Ready'&&say({...log([chosen]),mode:'Scm'})==='';
            })()
            ""","quantum status names each reported stage and target");
        await Assert("""
            (()=>{
              const old=data,draw=change=>{data={...demo,...change};const box=document.createElement('div');box.innerHTML=vector.draw({kind:'vehicle'})+shipHud()+route();data=old;return box};
              const a=draw({travel:'Aligning',spool:100,calibration:40,destination:'<i>x</i>'}),t=draw({travel:'Traveling',eta:48}),n=draw({travel:'Idle',mode:'Scm',destination:null});
              return a.querySelectorAll('.driveLevels').length===3&&a.querySelectorAll('.aligning circle').length===8&&!a.querySelector('.vRoute .tripBar,.routeLine .tripBar')&&a.querySelector('.vRoute strong').textContent==='Calibrating'&&!a.querySelector('.vRoute i i')&&
                [...a.querySelector('.driveLevels').querySelectorAll('b')].map(b=>b.textContent).join()==='100%,40%'&&!a.querySelector('.vRoute').textContent.includes('km')&&
                t.querySelector('.vRoute').textContent.includes('km')&&!t.querySelector('.driveLevels')&&!n.querySelector('.vRoute,.routeLine');
            })()
            ""","quantum panels show spool and calibration, then distance, and hide when idle");
        await Assert("""
            (()=>{
              const old=data,s={...demo,travel:'Traveling',alerts:[1,1,5,1,1,1,1,1,1,1],health:100,oxygen:100,food:100,water:100,hull:100,shields:100,hydrogen:100,quantum:100,radiation:0};
              const words=c=>systemState({...s,...c})[0];
              data=s;const held=warnings();data={...s,travel:'Cooldown'};const after=warnings();data=old;
              return words({})==='No faults reported'&&words({travel:'Cooldown'})==='Warning · Thrusters'&&words({alerts:[1,1,3,1,1,5,1,1,1,1]})==='Warning · Quantum'&&
                held.includes('Off in quantum')&&!held.includes('danger')&&after.includes('danger');
            })()
            ""","thruster lamp is expected during a jump and a fault again afterwards");
        await Assert("""
            (()=>{
              const old=mode;mode='Live';
              try{
                const s={...demo,stance:'Seated',alerts:[],air:'Safe',mode:'Navigation',travel:'Idle',distance:null,climb:0,faces:[90,90,90,90],hull:100};
                const run=(end,log)=>{
                  const f=flightMonitor(),j=flights=>log?{journal:{status:'Local log',flights}}:{},before=[{time:'10:00:00',label:'Jump cut short',value:'Cancelled'}];
                  f.sample({...s,...j(before)},0);f.sample({...s,...j(before),travel:'Traveling',distance:1000},100);f.sample({...s,...j(before),travel:'Traveling',distance:780},200);
                  const first=f.sample({...s,...j(before),...end},300);
                  const after=log&&log!=='silent'?[{time:'10:05:00',label:'Jump cut short',value:log},...before]:before;
                  const second=f.sample({...s,...j(after),...end},1100),third=f.sample({...s,...j(after),...end},2000);
                  return {f,cues:[first,second,third].map(c=>c||'').join()};
                };
                const plain=run({travel:'Cooldown'}),forced=run({travel:'Cooldown',mode:'Scm',destination:null}),jam=run({travel:'Idle'},'Possible interdiction'),stop=run({travel:'Idle'},'Cancelled'),silent=run({travel:'Idle'},'silent');
                const lost=run({travel:null});
                const ok=plain.cues==='jump,,'&&plain.f.cut().done===22&&forced.cues==='jump,,'&&forced.f.cut().to==='Hurston'&&jam.cues===',jump,'&&jam.f.cut().why==='Possible interdiction'&&
                  stop.cues===',,'&&stop.f.cut().why==='Cancelled'&&silent.cues===',,jump'&&silent.f.cut().why===''&&lost.cues===',,'&&!lost.f.cut();
                for(let t=2900;t<13000;t+=900)plain.f.sample({...s,travel:'Idle'},t);
                const f=flightMonitor();f.sample(s,0);f.sample({...s,travel:'Traveling',distance:1000},100);f.sample({...s,travel:'Traveling',distance:5},200);f.sample({...s,travel:'Cooldown'},300);
                return ok&&!plain.f.cut()&&!f.cut()&&f.arrived()==='Hurston';
              }finally{mode=old}
            })()
            ""","a jump stopped early warns, a cancelled or finished one does not");
        await Assert("""
            (()=>{
              const s={...demo,stance:'Seated',travel:'Traveling',alerts:[]},f=flightMonitor(),at=(t,distance,more)=>{f.sample({...s,distance,...more},t);return f.speed()};
              const first=at(0,10000),soon=at(100,9980),repeat=at(200,9980),steady=at(500,9900),later=at(1000,9800);
              const mode=at(1100,9780,{mode:'Scm'});
              let slow;for(let t=1200;t<=4000;t+=100)slow=at(t,9780-(t-1100)/10);
              const held=at(4900,9490),stale=[5800,6700].map(t=>at(t,9490)).pop();
              const farther=at(6800,20000);
              const step=flightMonitor();let last;for(let t=0;t<=4000;t+=200){step.sample({...s,distance:9000-300*Math.floor(t/1000)},t);last=step.speed()}
              f.sample({...s,travel:'Cooldown'},6900);
              return first===null&&soon===null&&repeat===null&&Math.round(steady)===200&&Math.round(later)===200&&Math.round(mode)===200&&
                Math.round(slow)===100&&held!==null&&stale===null&&farther===null&&Math.round(last)===300&&f.speed()===null;
            })()
            ""","jump speed comes from distance, survives repeats and clears when stale");
        await Assert("""
            (()=>{
              const old=data,oldPage=page,s={...demo,travel:'Traveling',stance:'Seated',speed:328,alerts:[],destination:'Speed test'},now=performance.now();
              const strip=()=>{page={...oldPage,id:'mfd'};flightStrip();page=oldPage;return $('mfdStrip').innerHTML};
              const show=()=>[content({kind:'drive'}),content({kind:'speed'}),vector.draw({kind:'drive'}),strip(),route()];
              try{
                flightHud.reset();data={...s,distance:50000};flightHud.sample(data,now);const waiting=show();
                data={...s,distance:47660};flightHud.sample(data,now+500);const moving=show();
                data={...s,travel:'Idle'};const normal=show().slice(0,4);
                return waiting.every(h=>!h.includes('328')&&h.includes('—'))&&moving.every(h=>h.includes('4,680')&&h.includes('km/s'))&&
                  normal.every(h=>h.includes('328')&&!h.includes('km/s'));
              }finally{data=old;page=oldPage;flightStrip();flightHud.reset()}
            })()
            ""","every speed readout switches to km/s in a jump and back");
        await Js("data={...demo,travel:'Traveling',stance:'Seated',alerts:[]};flightHud.sample(data,performance.now());render()");
        await Assert("""
            (()=>{
              const old=data,s={...demo,destination:'Ring test',travel:'Traveling',stance:'Seated',alerts:[]},now=performance.now();
              flightHud.sample({...s,distance:1000},now);flightHud.sample({...s,distance:250},now+1);
              data={...s,distance:250};const flying=shieldScope();data={...s,travel:'Idle'};const idle=shieldScope();
              data=old;flightHud.sample(data,performance.now());
              return flying.includes('class="jumpRing"')&&flying.includes('stroke-dasharray="75.0 100"')&&!flying.includes('aligning')&&!idle.includes('jumpRing');
            })()
            ""","jump progress fills a ring around the ship");
        await Assert("document.querySelectorAll('.quantumLines path').length===36&&getComputedStyle(document.querySelector('.quantumLines')).display!=='none'","quantum travel trails");
        await Assert("getComputedStyle(document.querySelector('.quantumLines path')).animationName===(matchMedia('(prefers-reduced-motion: reduce)').matches?'none':'transit')","quantum follows motion preference");
        await Assert("getComputedStyle(document.querySelector('.quantumField')).display===(matchMedia('(prefers-reduced-motion: reduce)').matches?'none':'block')","wide quantum streaks follow motion preference");
        await Assert("""
            ['.quantumField path','.quantumLines path'].every(selector=>{
              const path=document.querySelector(selector),animation=path.getAnimations()[0];
              if(matchMedia('(prefers-reduced-motion: reduce)').matches)return !animation;
              if(!animation)return false;
              const offsets=[0,40,80,120].map(ms=>{
                animation.currentTime=ms;
                return getComputedStyle(path).strokeDashoffset;
              });
              return new Set(offsets).size===4;
            })
            ""","both quantum layers move between frames");
        await Js("""
            data={...demo,stance:'Seated',travel:'Idle',alerts:[],power:'On'};
            flightHud.sample(data,performance.now());
            data={...data,hull:86,faces:[93,65,31,92],alerts:[1,1,1,1,1,1,1,1,5,6]};
            flightHud.sample(data,performance.now());render();
            """);
        await Assert("document.body.dataset.missile==='danger'&&document.querySelector('.shieldArc.lossFlash[data-face=left]')&&document.querySelector('footer').scrollWidth<=innerWidth","missile overlay fits Vector and preserves port loss");
        await Assert("document.querySelectorAll('.shieldArc.lossFlash .shieldWave').length===1 && getComputedStyle(document.body,'::after').pointerEvents==='none'","one shield ripple and a touch-transparent missile warning");
        await Assert("getComputedStyle(document.querySelector('.lossFlash .shieldWave')).animationName===(matchMedia('(prefers-reduced-motion: reduce)').matches?'none':'shieldWave')&&!document.querySelector('.quantumField')","shield ripple respects reduced motion after leaving quantum");
        await Task.Delay(100);
        using(var sample=File.Create(Path.Combine(AppContext.BaseDirectory,"warning.png")))
            await web.CapturePreviewAsync(CoreWebView2CapturePreviewImageFormat.Png,sample);
        await Js("data=demo;flightHud.reset();render()");
        await Assert("!document.querySelector('.quantumLines')&&$('flightWarning').hidden","quantum travel ends");
        await Assert("""
            (()=>{
              const m=landingMonitor(),s={...demo,stance:'Seated',landed:'On'};
              const rows=m.readings({...s,hull:null,hydrogen:25,quantum:0,pods:[{name:'Noise',count:0},{name:'Noise',count:2}]},25);
              return rows.map(r=>r.reason).join()===',Refuel,Refuel,,'&&rows[3].n==null&&rows[4].n===2&&
                m.readings({...s,hull:100,hydrogen:26,quantum:null,pods:[{name:'Decoy',count:0}]},25).map(r=>r.reason).join()===',,,Restock,';
            })()
            ""","service thresholds, missing gauges and multiple pods");
        await Assert("""
            (()=>{
              const m=landingMonitor(),s={hull:100,hydrogen:80,quantum:80,pods:[{name:'Decoy',count:0},{name:'Noise',count:0}]};
              const rows=m.readings(s,25);
              return m.countServices(rows)===1&&m.countServices(m.readings({...s,hull:20,hydrogen:5,quantum:0},25))===4&&
                m.countServices(m.readings({...s,pods:[]},25))===0;
            })()
            ""","one Restock for both empty countermeasures, no invented ammo or missile alerts");
        await Tap("#auto");
        await Assert("config.auto===false","manual mode selectable");
        await Assert("config.pages.length===16 && $('tabs').children.length===16","expanded cockpit pages");
        Console.WriteLine(await Js("[innerWidth,innerHeight,devicePixelRatio]"));
        using(var file=File.Create(Path.Combine(AppContext.BaseDirectory,"preview.png")))
            await web.CapturePreviewAsync(CoreWebView2CapturePreviewImageFormat.Png,file);
        await Assert("[...document.querySelectorAll('article')].every(a=>a.scrollHeight<=a.clientHeight+1)","panel heights");
        await Assert("$('tabs').querySelectorAll('[aria-haspopup]').length===1&&!$('browse')","screen name replaces the Screens button");
        await Tap("#tabs .active");
        await Assert("$('choices').children.length===16","touch screen picker");
        await Js("$('chooser').close();$('tabs').children[3].click()");
        await Assert("page.id==='mfd'&&!$('chooser').open&&$('tabs').querySelector('.active').textContent==='MFD'","another tab still switches directly");
        const string inView="(()=>{const s=$('tabs').getBoundingClientRect(),a=$('tabs').querySelector('.active').getBoundingClientRect();return Math.abs(s.left-a.left)<2&&Math.abs(s.right-a.right)<2})()";
        await Js("selectPage(config.pages[14]);$('tabs').style.flexBasis='18rem'");
        await Task.Delay(200);
        await Assert(inView,"a wider strip keeps the open screen's name");
        await Js("$('tabs').style.flexBasis='8rem'");
        await Task.Delay(200);
        await Assert(inView,"a narrower strip keeps the open screen's name");
        await Js("$('tabs').style.flexBasis='';selectPage(config.pages.find(p=>p.id==='mfd'))");
        await Tap("#tabs .active");
        await Tap("#choices button:nth-child(2)");
        await Assert("page.id==='foot' && document.querySelectorAll('article').length===14 && !!document.querySelector('.personal svg')","expanded personal HUD");
        await Assert("document.querySelector('.suitBody.beating .suitArt') && document.querySelectorAll('[data-suit]:enabled').length===3","suit and quick controls");
        await Assert("""
            (()=>{
              const kept=data,log={status:'Local log',flights:[],equipment:[{time:'10:00:00',label:'Rack 1',value:'test rifle'},{time:'10:00:01',label:'Right hand',value:'<b>tool'}],
                injuries:[{time:'10:12:00',label:'Left Arm',value:'Tier 2'},{time:'10:11:00',label:'Left Arm',value:'Tier 3'},{time:'10:10:00',label:'Head',value:'Tier 1'}]};
              data={...demo,stance:'OnFoot',journal:log};refresh(true);
              const q=s=>document.querySelector('.personal '+s),n=()=>document.querySelectorAll('.personal .wound').length;
              const shown=n()===2&&q('.wound.tier2 text').textContent==='2'&&q('.carried path')&&q('.suitHand').textContent.includes('<b>tool')&&!q('.suitHand b');
              const fits=[...document.querySelectorAll('article')].every(c=>c.scrollHeight<=c.clientHeight+1);
              q('[data-dismiss]').click();
              const cleared=n()===0&&q('.suitLog').hidden;
              data={...data,journal:{...log,injuries:[{time:'10:15:00',label:'Right Leg',value:'Tier 1'},...log.injuries]}};refresh(true);
              const next=n()===1;
              data={...data,pulse:0,health:0};refresh(true);
              const flat=!!q('.suitBody.flatline')&&q('.pulseBlock b').textContent==='0';
              data={...data,health:80};refresh(true);
              const missing=!q('.suitBody.flatline')&&q('.pulseBlock b').textContent==='—';
              data={...kept,journal:undefined};refresh(true);
              const off=n()===0&&q('.suitHand').hidden;
              data=kept;suitHud.reset();refresh(true);
              return shown&&fits&&cleared&&next&&flat&&missing&&off;
            })()
            ""","logged injuries and gear on the suit, clear, new injury, flatline and missing pulse");
        await Tap("[data-suit=emotes]");
        await Assert("$('gestures').open && document.querySelectorAll('.dial [data-group]').length===5&&document.querySelectorAll('[data-emote]').length===6","touch emote wheel opens on Greet");
        await Assert("""
            (()=>{
              const names=suitHud.emotes(),listed=new Set(emoteGroups.flatMap(g=>g[2].map(n=>'emote_'+n)));
              return names.length===34&&names.every(n=>listed.has(n))&&listed.size===34;
            })()
            ""","every public emote has one group");
        await Tap("[data-group=cheer]");
        await Assert("document.querySelector('[data-emote=emote_dance]')&&!document.querySelector('[data-emote=emote_bow]')&&document.querySelector('[data-group=cheer]').getAttribute('aria-pressed')==='true'&&!$('toast').textContent.includes('Simulated')","choosing an emote group sends nothing");
        await Js("actions=[...actions,'emote_future'];emoteWheel.update()");
        await Assert("document.querySelectorAll('.dial [data-group]').length===6&&document.querySelector('[data-group=other0]')","an unknown new emote stays reachable");
        await Js("actions=[...demoCommands];emoteWheel.update()");
        await Tap("[data-group=greet]");
        await Tap("[data-emote=emote_bow]");
        await Assert("!$('gestures').open && $('toast').textContent.includes('Simulated')","emote demo only");
        await Js("$('toast').textContent='';selectPage(config.pages[0])");
        await Tap(".vScope .shipTap");
        await Assert("$('shipWheel').open&&document.querySelectorAll('#shipWheel [data-group]').length===9&&document.querySelectorAll('#shipWheel [data-wheel]').length===8&&document.querySelector('#shipWheel [data-wheel]').dataset.wheel==='lights'","ship wheel opens on Flight");
        await Assert("""
            (()=>{
              const saved=actions,all=[];
              for(const g of [...document.querySelectorAll('#shipWheel [data-group]')])all.push(g.getBoundingClientRect());
              const frame=document.querySelector('#shipWheel .wheelFrame').getBoundingClientRect();
              const inside=[...document.querySelectorAll('#shipWheel [data-wheel]')].every(e=>{const r=e.getBoundingClientRect();return r.left>=frame.left-1&&r.right<=frame.right+1&&r.top>=frame.top-1&&r.bottom<=frame.bottom+1&&r.height>=44});
              actions=['v_lights'];shipWheel.update();
              const only=document.querySelectorAll('#shipWheel [data-group]').length===1&&document.querySelector('#shipWheel [data-wheel]').dataset.wheel==='lights';
              actions=saved;shipWheel.update();
              return inside&&only&&all.every(r=>r.width>=44&&r.height>=44);
            })()
            ""","wheel wedges are touch sized, stay inside and follow the game's action list");
        await Tap("#shipWheel [data-group=power]");
        await Assert("data.engines==='On'&&document.querySelector('[data-wheel=engines] .state').textContent==='On'","power group shows reported state");
        await Tap("[data-wheel=engines]");
        await Assert("data.engines==='Off'&&$('shipWheel').open&&document.querySelector('[data-wheel=engines] .state').textContent==='Off'&&$('shipWheel').textContent.includes('Simulated')","one wheel tap toggles once and the wheel stays open");
        await Tap("[data-wheel=engines]");
        await Js("$('toast').textContent=''");
        await Tap("#shipWheel [data-group=emergency]");
        await Tap("[data-wheel=v_eject]");
        await Assert("$('confirmAction').open&&$('question').textContent.includes('eject')&&!$('toast').textContent","eject asks first");
        await Tap("#confirmAction [data-close]");
        await Assert("!$('confirmAction').open&&$('shipWheel').open&&!$('toast').textContent","cancelled eject sends nothing");
        await Js("data={...data,landed:'On',gear:'Deployed'};shipWheel.update()");
        await Tap("#shipWheel [data-group=landing]");
        await Assert("document.querySelector('[data-wheel=gear]').getAttribute('aria-disabled')==='true'&&document.querySelector('[data-wheel=gear] .state').textContent==='Landed'","gear cannot retract from the wheel while landed");
        await Js("data={...demo,context:'foot'};wheels.update()");
        await Assert("!$('shipWheel').open&&!shipWheel.seated()","leaving the seat closes the ship wheel");
        await Js("data=demo;$('toast').textContent='';render()");
        await Assert("""
            (()=>{
              const key='edge-systems.wheelUse.v1',before=localStorage.getItem(key),used=()=>document.querySelector('#shipWheel [data-group=used]');
              const reopen=o=>{localStorage.setItem(key,JSON.stringify({shipWheel:o}));shipWheel.close();shipWheel.open()};
              reopen({lights:5,gear:2});const few=!used();
              reopen({lights:5,gear:2,ping:9,v_eject:50});const three=!!used()&&document.querySelectorAll('#shipWheel [data-group]').length===10;
              const icons=[...document.querySelectorAll('#shipWheel [data-pick]')].every(e=>e.querySelector('.mark path')?.getAttribute('d')?.startsWith('M'));
              localStorage.setItem(key,'broken');shipWheel.close();shipWheel.open();const bad=!used();
              const every=shipGroups.flatMap(g=>g[3]).map(e=>typeof e==='string'?e:e[0]).every(k=>!actionMark(k).includes('undefined'));
              const emotes=suitHud.emotes().every(n=>emoteMarks[n.slice(6)]);
              reopen({lights:5,gear:2,ping:9,v_eject:50});
              window.useBefore=before;
              return few&&three&&icons&&bad&&every&&emotes;
            })()
            ""","Most used needs three safe actions and every action has an icon");
        await Tap("#shipWheel [data-group=used]");
        await Assert("[...document.querySelectorAll('#shipWheel [data-wheel]')].map(e=>e.dataset.wheel).join()==='ping,lights,gear'","Most used is ranked and leaves out Emergency");
        await Tap("[data-wheel=lights]");
        await Assert("JSON.parse(localStorage.getItem('edge-systems.wheelUse.v1')).shipWheel.lights===6&&[...document.querySelectorAll('#shipWheel [data-wheel]')].map(e=>e.dataset.wheel).join()==='ping,lights,gear'","a tap is counted without moving the open wheel");
        await Js("shipWheel.close();useBefore===null?localStorage.removeItem('edge-systems.wheelUse.v1'):localStorage.setItem('edge-systems.wheelUse.v1',useBefore);data=demo;$('toast').textContent='';render()");
        await Assert("""
            (()=>{
              const say=o=>systemState({...demo,...o}).join('|'),ok=Array(10).fill(1);
              return say({alerts:ok})==='No faults reported|'&&say({alerts:[1,3,1,3,1,1,1,1,1,1],armament:[{ready:true,powered:true}]})==='Caution · Weapons (all guns ready), Shields|levelLow'&&
                say({alerts:[1,3,1,1,1,1,1,1,1,1],armament:[{powered:true},{},{ready:true}]})==='Caution · Weapons (1 off, 1 blocked)|levelLow'&&say({alerts:[1,5,1,1,1,1,1,1,1,1],armament:null})==='Warning · Weapons (no cause given)|levelCritical'&&say({alerts:ok,hull:45})==='Caution · Hull|levelLow'&&
                say({alerts:[1,1,1,5,1,1,1,1,3,1]})==='Warning · Shields|levelCritical'&&
                say({alerts:ok,hull:10,oxygen:10,food:10})==='Warning · Hull, Oxygen +1|levelCritical'&&
                systemState({}).join()===','&&$('systemState').textContent==='Caution · Hit'&&
                getComputedStyle(document.querySelector('#annunciators .ok')).color==='rgb(79, 220, 174)';
            })()
            ""","footer summary matches reported lamps and levels and good readings are green");
        await Js("$('toast').textContent=''");
        foreach(var id in new[]{"foot","ground","mfd","systems","weapons","nav","contracts","alerts","mining","blueprints","keybinds","social","org","performance","controls"}){
            await Js($"selectPage(config.pages.find(t=>t.id==='{id}'))");
            await Assert($"page.id==='{id}' && $('grid').getBoundingClientRect().right<=innerWidth && $('exit').getBoundingClientRect().right<=innerWidth && document.querySelectorAll('article').length===page.items.length && [...document.querySelectorAll('article')].every(a=>a.scrollHeight<=a.clientHeight+1 && a.innerText.trim().length>0)","layout "+id);
            if(id is "foot" or "ground" or "mfd" or "mining" or "controls"){
                await Task.Delay(120);
                using var snapshot=File.Create(Path.Combine(AppContext.BaseDirectory,id+".png"));
                await web.CapturePreviewAsync(CoreWebView2CapturePreviewImageFormat.Png,snapshot);
            }
            if(id=="ground"){
                await Assert("$('summary').textContent.includes('Ursa Rover') && !document.querySelector('.gScope .airframe') && document.querySelectorAll('.gScope .shieldArc').length===4 && document.querySelectorAll('.gKeys button').length===7","Ground demo has its own rover, shield ring and controls");
                await Tap(".gKeys [data-control=doors]");
                await Assert("document.querySelector('.gKeys [data-control=doors] b').textContent==='Opened' && data!==demo","Ground demo door action isolated from live and base data");
                await Tap(".gKeys [data-control=doors]");
                await Assert("document.querySelector('.gKeys [data-control=doors] b').textContent==='Closed'","Ground demo door closes");
            }
        }
        await Js("selectPage(config.pages.find(p=>p.id==='mfd'))");
        await Assert("document.querySelector('.mfd .scope')?.dataset.hull==='Spirit' && document.querySelectorAll('.mfd .scope polygon').length>100","MFD uses matched hull");
        await Assert("document.querySelector('.statusScope .airframe polygon') && mfdPages.length===19&&mfdPages.includes('service')&&mfdPages.includes('landing')","MFD follows model and includes service and landing displays");
        await Tap(".mfd .shipTap");
        await Assert("$('shipWheel').open","MFD ship opens the wheel");
        await Tap("#shipWheel [data-close]");
        await Tap(".mfd .shipView");
        await Assert("!followShip","MFD view switch receives touch");
        await Assert("!followShip&&!document.querySelector('.statusScope .airframe')&&document.querySelector('.statusScope polygon')","MFD fixed top view");
        await Tap(".mfd .shipView");
        await Assert("followShip&&document.querySelector('.statusScope .airframe polygon')","MFD Follow restored");
        await Assert("document.querySelectorAll('.powerBank button:enabled').length===14 && [...document.querySelectorAll('.powerBank button')].every(b=>b.clientHeight>=44 && b.scrollWidth<=b.clientWidth+1) && document.querySelectorAll('.powerBank div.powerSwitch,.powerSupport span').length===5 && document.querySelectorAll('.cellStack').length===6","MFD power touch targets and auxiliary status");
        await Tap(".powerBank [data-power=v_engineering_assignment_engine_max]");
        await Assert("$('toast').textContent.includes('Simulated') && !$('confirmAction').open","MFD power demo stays simulated");
        await Assert("document.querySelectorAll('.powerBank [data-control=engines] .energized').length===6 && document.querySelector('.powerTitle').textContent.includes('20 / 26')","simulated allocation changes the bars and output");
        await Tap(".powerBank [data-power=v_engineering_assignment_reset]");
        await Assert("document.querySelector('.powerTitle').textContent.includes('18 / 26')","demo allocation reset");
        await Assert("document.querySelector('.mfd .weapon').parentElement.scrollHeight<=document.querySelector('.mfd .weapon').parentElement.clientHeight+1","all four demo weapons visible together on EDGE");
        await Tap(".tuneTabs [data-tune=Weapons]");
        await Assert("document.querySelector('.tuneList [data-control=fadePips]') && document.querySelector('.tuneList [data-control=singlePip]')","MFD weapons options");
        await Tap(".tuneTabs [data-tune=HUD]");
        await Assert("document.querySelector('.tuneList [data-control=advancedHud]') && document.querySelector('.tuneList [data-control=flightNight]')","MFD HUD options");
        await Tap(".mfd .mfdNext");
        await Assert("page.items[0].display==='loadout' && page.items[1].display==='systems'","step a single MFD forward");
        await Tap(".mfd .mfdPrev");
        await Assert("page.items[0].display==='defence' && document.querySelectorAll('.sideGauge').length===2","MFD back restores ship and fuel monitors");
        for(int i=1;i<=17;i++){
            await Js($"chooseInstrument(page.items[0]);$('instruments').children[{i-1}].click()");
            await Assert("document.querySelector('.mfdBody').innerText.trim().length>0 && [...document.querySelectorAll('.mfd [data-control]')].every(b=>controlName(b.dataset.control)&&b.clientHeight>0) && document.querySelector('.mfd').scrollHeight<=document.querySelector('.mfd').clientHeight+1","MFD layout and controls "+i);
        }
        await Assert("document.querySelectorAll('.mfd [data-comms]').length===4 && document.querySelector('.commsNote')","Comms control page with explicit telemetry limits");
        await Tap(".mfd [data-comms=v_target_hail]");
        await Assert("$('confirmAction').open && !$('instrument').open","hail requires deliberate confirmation");
        await Tap("#confirmAction [data-close]");
        await Js("chooseInstrument(page.items[0]);$('instruments').children[17].click()");
        await Assert("page.items[0].display==='service'&&document.querySelectorAll('.mfd .serviceRow').length===4&&document.querySelectorAll('.mfd .serviceList [data-check]').length===5&&document.querySelector('.serviceList').scrollHeight<=document.querySelector('.serviceList').clientHeight+1&&[...document.querySelectorAll('.serviceRow')].every(r=>r.scrollWidth<=r.clientWidth+1&&r.scrollHeight<=r.clientHeight+1)","MFD 18 four services and five readings fit");
        await Tap(".mfd > button");
        await Tap("#instruments button:nth-child(14)");
        await Assert("page.items[0].display==='gunnery' && document.querySelector('.mfd').innerText.includes('LAG PIPS')","MFD selection");
        await Tap(".mfd > button");
        await Tap("#separateInstrument");
        await Tap("#instruments button:first-child");
        var demoPower=await Panel("Power management","pinned==='instrument:systems'&&mode==='Demo'&&document.querySelectorAll('.mfd').length===1&&document.querySelector('.powerBank')");
        await Assert("!$('instrument').open&&page.items[0].display==='gunnery'","detaching power leaves MFD slot unchanged");
        var compact=app.Windows.OfType<Cockpit>().Single(w=>w!=cockpit);
        foreach(var size in new[]{(560,640),(460,540)}){
            compact.Width=size.Item1;compact.Height=size.Item2;
            await Task.Delay(250);
            var failures=await demoPower.ExecuteScriptAsync("""
              (()=>{
                const failed=[];
                for(const k of mfdPages){
                  pinPanel(instrumentWindow(k).id); render();
                  const body=document.querySelector('.mfdBody');
                  if(!body.innerText.trim()||document.querySelector('.mfdNext')||body.scrollWidth>body.clientWidth+1||
                     body.scrollHeight>body.clientHeight+1||document.querySelector('header').scrollWidth>innerWidth||
                     [...body.querySelectorAll('.powerBank button,.landingKeys button')].some(b=>b.clientWidth<44||b.clientHeight<44||b.scrollWidth>b.clientWidth+1||b.scrollHeight>b.clientHeight+1))
                    failed.push([k,body.scrollWidth,body.clientWidth,body.scrollHeight,body.clientHeight,document.querySelector('.priorityPad button')?.clientHeight]);
                }
                pinPanel('instrument:systems');render();
                return failed;
              })()
              """);
            if(failures!="[]")throw new Exception("Instrument layout "+size+" "+failures);
            Console.WriteLine("PASS 19 detached instruments and power and landing touch targets "+size);
            await Task.Delay(150);
            using var sample=File.Create(Path.Combine(AppContext.BaseDirectory,"power-"+size.Item1+".png"));
            await demoPower.CapturePreviewAsync(CoreWebView2CapturePreviewImageFormat.Png,sample);
        }
        await demoPower.ExecuteScriptAsync("send('close')");
        await Task.Delay(200);
        await Js("chooseInstrument(page.items[0]);$('groupDisplays').click()");
        await Assert("$('groupPicker').open&&!$('instrument').open&&$('groupOpen').disabled","group picker needs at least two displays");
        foreach(var n in new[]{1,19,6})await Tap($"#groupOptions button:nth-child({n})");
        await Assert("[...$('groupOptions').children].filter(b=>b.ariaPressed==='true').map(b=>b.lastElementChild.textContent).sort().join()==='1,2,3'","displays keep their tapped order");
        await Tap("#groupOptions button:nth-child(19)");
        await Tap("#groupOptions button:nth-child(17)");
        await Tap("#groupOptions button:nth-child(18)");
        await Assert("$('groupOptions').querySelectorAll('button:disabled').length===15","a group holds four displays");
        await Tap("#groupOpen");
        var demoGroup=await Panel("Group 1","pinned==='group:1'&&mode==='Demo'&&page.items.map(p=>p.display).join()==='systems,defence,comms,service'&&document.querySelectorAll('.mfd').length===4");
        await Assert("!$('groupPicker').open&&page.items[0].display==='gunnery'&&!localStorage.getItem(key)?.includes('group:')","grouping leaves the main MFD and saved layout unchanged");
        var grouped=app.Windows.OfType<Cockpit>().Single(w=>w!=cockpit);
        foreach(var size in new[]{(1200,520),(700,700),(480,1000)}){
            grouped.Width=size.Item1;grouped.Height=size.Item2;
            await Task.Delay(250);
            if(await demoGroup.ExecuteScriptAsync("$('grid').scrollHeight<=$('grid').clientHeight+1&&document.querySelector('header').scrollWidth<=innerWidth&&[...document.querySelectorAll('article')].every(a=>a.clientWidth>150&&a.clientHeight>100&&a.scrollWidth<=a.clientWidth+1)")!="true")
                throw new Exception("Group layout "+size);
            Console.WriteLine("PASS grouped displays fit "+size);
        }
        await demoGroup.ExecuteScriptAsync("document.querySelector('.mfdNext').click()");
        await Assert("displayGroups.read()[0].displays[0]==='flight'&&page.items[0].display==='gunnery'","a group saves its own display changes");
        await Js("localStorage.setItem(displayGroups.key,JSON.stringify([{id:'group:9',displays:['systems']},{id:'group:2',displays:['nope']},null,...displayGroups.read()]))");
        await Assert("displayGroups.read().length===1","invalid saved groups are ignored");
        await Js("chooseInstrument(page.items[0]);$('groupDisplays').click()");
        await Tap("#savedGroups .row button:last-child");
        await Assert("!displayGroups.read().length&&$('savedTitle').hidden","remove a saved group");
        for(int i=0;i<40&&app.Windows.Count>1;i++)await Task.Delay(100);
        if(app.Windows.Count!=1)throw new Exception("Removed group stayed open");
        Console.WriteLine("PASS removing a group closes its window");
        await Tap("#groupPicker [data-close]");
        await Js("selectPage(config.pages[0]);$('commands').click()");
        await Tap("#flightKeys");
        await Assert("$('keyPicker').open&&!$('palette').open&&$('keyOptions').querySelectorAll('[aria-pressed=true]').length===7&&$('keyOptions').querySelectorAll('button:enabled').length===7","seven stock Flight controls selected");
        await Tap("#keyOptions button:nth-child(1)");
        await Tap("#keyOptions button:nth-child(23)");
        await Tap("#keySave");
        await Assert("JSON.parse(localStorage.getItem(key)).flightKeys.join()==='vtol,lights,coupled,limiter,cruise,esp,ping'&&document.querySelector('.flight .vKeys [data-control=ping]')&&!document.querySelector('.flight .vKeys [data-control=gear]')","chosen controls replace Gear and save in order");
        await Js("config.flightKeys=['nope','esp','esp',null];render()");
        await Assert("document.querySelectorAll('.flight .vKeys .lever').length===1","unknown and duplicate saved controls are ignored");
        await Js("$('commands').click();$('flightKeys').click();$('keyReset').click();$('keySave').click()");
        await Assert("document.querySelectorAll('.flight .vKeys .lever').length===7&&document.querySelector('.flight .vKeys .lever').dataset.control==='gear'","restore the stock Flight controls");
        var plain=await Js("parseFloat(getComputedStyle(document.querySelector('.vKeys .lever')).fontSize)");
        await Js("window.plainText="+plain+";window.plainSpeed=parseFloat(getComputedStyle(document.querySelector('.drive>b')).fontSize);settingsView.open('set-look');$('textSize').value='130';$('textSize').onchange();$('settings').close()");
        await Assert("parseFloat(getComputedStyle(document.querySelector('.vKeys .lever')).fontSize)>plainText*1.2&&parseFloat(getComputedStyle(document.querySelector('.drive>b')).fontSize)<=plainSpeed+1&&readLayout().textSize===130","larger labels keep the speed reading in place");
        await Assert("[...document.querySelectorAll('.vectorFlight button')].every(b=>b.scrollWidth<=b.clientWidth+2&&b.scrollHeight<=b.clientHeight+2)&&document.querySelector('header').scrollWidth<=document.querySelector('header').clientWidth+1","130% text fits the Flight controls and header");
        await Assert("""
            (()=>{
              const old=config.clock,read=style=>{config.clock=style;return ['00:05:09','12:00:00','23:59:58','07:30','',null,'48 s'].map(t=>clockText(t)).join('|')};
              const half=read('12'),full=read('24'),unset=read(undefined);config.clock='12';const short=clockText('14:02:32',false);config.clock=old;
              return half==='12:05:09 AM|12:00:00 PM|11:59:58 PM|7:30 AM|||48 s'&&full==='00:05:09|12:00:00|23:59:58|07:30|||48 s'&&unset===full&&short==='2:02 PM';
            })()
            ""","12 and 24-hour times convert, 24-hour by default");
        await Js("settingsView.open('set-look');$('clockStyle').value='12';$('clockStyle').onchange();$('settings').close()");
        await Assert("config.clock==='12'&&/^\\d{1,2}:\\d\\d:\\d\\d [AP]M$/.test(document.querySelector('time').textContent)","12-hour clock applies at once");
        await Js("settingsView.open('set-look');$('clockStyle').value='24';$('clockStyle').onchange();$('settings').close()");
        await Assert("/^\\d\\d:\\d\\d:\\d\\d$/.test(document.querySelector('time').textContent)","24-hour clock returns");
        await Js("config.textSize=900;render()");
        await Assert("document.documentElement.style.getPropertyValue('--text')==='1'","an invalid text size falls back to 100%");
        await Js("settingsView.open('set-look');$('textSize').value='100';$('textSize').onchange();$('settings').close();selectPage(config.pages.find(p=>p.id==='mfd'))");
        await Assert("signatures(6340).some(s=>s.includes('Quantanium')) && breakEstimate(5000,50,4000).percent===50 && !breakEstimate(1,100,1)","RS multiples and fracture thresholds");
        await Assert("""
            (()=>{
              const report=planRock(12000,60,'Helix I'),custom=planRock(5000,50,'Manual',4000);
              return report.base.percent>100&&report.sabir.percent<100&&report.optimax.percent>100&&
                report.base.resistance===42&&custom.base.percent===50&&custom.recommend==='No gadget needed'&&
                planRock(90000,10,'Arbor MH1').recommend==='More power needed'&&
                !planRock(42,100,'Helix I')&&!planRock(42,20,'Manual',Infinity)&&
                planRock(4000,85,'Pitman').base===null&&planRock(4000,85,'Pitman').sabir.percent<100&&
                report.verdict==='Needs a gadget'&&custom.verdict==='Can break'&&planRock(18000,10,'Manual',4100).verdict==='Only just'&&planRock(90000,10,'Arbor MH1').verdict==='Can\'t break'&&planRock(4000,85,'Pitman').verdict==='Needs a gadget'&&
                !signatures(null).length&&!signatures(-1).length&&!signatures(1.5).length&&!signatures(0).length;
            })()
            ""","laser modifiers, single gadget comparison, no stacking and invalid scans");
        await Js("selectPage(config.pages.find(p=>p.id==='mining'))");
        await Assert("(()=>{const r=[...document.querySelectorAll('.scan .rockRow')];return r.length===26&&r.every(b=>b.children.length===7&&[...b.children].slice(1).every((c,i)=>+c.textContent===ores[b.dataset.ore]*(i+1)))&&!document.querySelector('.scan .hit,.scan .rockHit')})()","rock table lists one to six rocks of every ore");
        await Assert("document.querySelector('.scan .sourceNote').textContent.includes('Not read from the game')&&document.querySelector('.scan').textContent.includes('type it from your scanner')","mining states that ore values are built in");
        async Task EnterScan(string key,string value){
            await Tap("[data-pad="+key+"]");
            foreach(char c in value)await Tap("#oreKeys [data-digit='"+c+"']");
            await Tap("#oreApply");
        }
        await EnterScan("rs","6340");
        await Assert("document.querySelector('.scan [data-ore=Quantanium]')?.textContent.includes('2 × 3170')","touch RS keypad finds Quantanium");
        await Assert("(()=>{const h=document.querySelector('.rockTable .hit'),t=document.querySelector('.rockTable').getBoundingClientRect(),b=h.getBoundingClientRect();return h.textContent==='6340'&&b.top>=t.top&&b.bottom<=t.bottom&&document.querySelector('.rockHit').textContent.includes('2 rocks')})()","matching rock count is highlighted in view");
        await Tap(".scan [data-ore=Quantanium]");
        await Assert("$('entry').open&&$('inputs').children[1].lastChild.value==='Quantanium'&&!book.refinery.length","matched ore prefills unsaved refinery order");
        await Tap("#entry [data-close]");
        await Tap(".laserChoice");
        await Tap("#laserOptions [data-laser='Helix I']");
        await EnterScan("mass","12000");
        await EnterScan("raw","60.0");
        await Assert("document.querySelector('.fracture .advice')?.textContent.includes('Needs a gadget')&&document.querySelector('.fracture .adviceNote').textContent.includes('Try Sabir')&&localStorage.getItem(laserKey)==='Helix I'","saved laser advises Sabir for resistant rock");
        await CheckFocus(cockpit,true,"mining touch keypad preserves game focus");
        using(var mine=File.Create(Path.Combine(AppContext.BaseDirectory,"mining-plan.png")))
            await web.CapturePreviewAsync(CoreWebView2CapturePreviewImageFormat.Png,mine);
        await Tap(".laserChoice");
        await Assert("$('laserOptions').children.length===14&&[...$('laserOptions').children].find(b=>b.dataset.laser==='Helix II').textContent.includes('101.4%')","compare stock heads using the same unmodified rock");
        await Tap("#laserOptions [data-laser='Manual']");
        await Assert("document.querySelector('[data-reading=effective]').value===''&&document.querySelector('[data-reading=mass]').value==='12000'","custom power keeps mass separate from raw resistance");
        await EnterScan("effective","50");
        await EnterScan("power","2000");
        await Assert("document.querySelector('.fracture .advice.danger').textContent.includes(\"Can't break\")&&document.querySelector('.fracture .adviceNote').textContent.includes('More power needed')","manual power keypad and shortfall");
        await Tap("[data-pad=power]");
        await Tap("#oreKeys [data-digit='5']");
        await Tap("#orePad [data-close]");
        await Assert("document.querySelector('[data-reading=power]').value==='2000'","keypad cancel keeps previous entry");
        await Assert("""
            (()=>{
              const ship={ship:'ARGO_MOLE',stance:'Seated',vehicleType:'Spaceship',context:'flight'};
              return miner(ship)==='MOLE'&&miner({...ship,ship:'GAMA_Hyun'})==='Hyūn'&&
                miner({...ship,ship:'DRAK_Golem'})==='Golem'&&!miner({...ship,ship:'DRAK_Golem_OX'})&&
                miner({...ship,ship:"Drake Golem Teach's Special"})==='Golem'&&miner({...ship,ship:'DRAK_Golem_Teach'})==='Golem'&&
                !miner({...ship,stance:'OnFoot'})&&!miner({...ship,ship:'MISC Fortune'})&&
                identifyHead('Hofstede-S2 Mining Laser')==='Hofstede S2'&&identifyHead('Helix II')==='Helix II'&&
                identifyHead('Pitman_Mining_Laser_123456789')==='Pitman'&&!identifyHead('KLWE_LaserRepeater_S1_123456789')&&
                !identifyHead('Helix')&&!identifyHead('Impact Missile')&&!identifyHead('CF-227 Badger Laser Repeater');
            })()
            ""","mining ship aliases, cargo exclusion and strict laser names");
        await Js("selectPage(config.pages.find(p=>p.id==='blueprints'))");
        await Assert("document.querySelector('.recipes .browseWiki')","catalog available beside manual entry");
        await Tap(".recipes .browseWiki");
        if(Environment.GetEnvironmentVariable("EDGE_CHECK_WIKI")=="1"){
            await Tap("#wikiUpdate");
            for(int i=0;i<180&&await Js("$('wikiUpdate').disabled")=="true";i++)await Task.Delay(1000);
            var status=await Js("$('wikiVersion').textContent+' '+$('wikiStatus').textContent");
            Console.WriteLine("Wiki check "+status);
            await Assert("$('wikiRows').children.length>0&&!$('wikiUpdate').disabled","live public Wiki download");
            await Js("$('wikiSearch').value='Omnisky III Cannon';$('wikiSearch').dispatchEvent(new Event('input'))");
            await Tap("#wikiRecipe button");
            await Assert("$('wikiRecipe').textContent.includes('Possible missions')","live mission names");
            await Js("$('wikiSearch').value='';$('wikiSearch').dispatchEvent(new Event('input'))");
        }
        await Js("""
            window.originalFetch=window.fetch;
            window.wikiCalls=[];
            window.fetch=async(url,opts)=>{
              wikiCalls.push([url,opts]);
              const page=url.endsWith('page=2')?2:1;
              const item={uuid:'00000000-0000-0000-0000-00000000000'+page,output_name:page===1?'Test Cannon':'Test Cooler',
                game_version:'4.10.3-LIVE.test',craft_time_label:'9 minutes',unlocking_missions_count:1,ingredient_count:2,
                ingredients:[{name:'Agricium',quantity_scu:0.36},{name:'Hadanite',quantity:7}]};
              return {ok:true,json:async()=>url.includes('?page=')?
                {meta:{current_page:page,last_page:2,total:2},data:[item]}:
                {data:{...item,unlocking_missions:[{title:'Sample mission'}]}}};
            }
            """);
        await Tap("#wikiUpdate");
        await Assert("$('wikiRows').children.length===2 && $('wikiVersion').innerText.includes('4.10.3') && wikiCalls.every(([url,o])=>url.startsWith('https://api.star-citizen.wiki/api/blueprints')&&o.credentials==='omit')","paged catalog, source patch and anonymous requests");
        await Js("$('wikiSearch').value='cannon';$('wikiSearch').dispatchEvent(new Event('input'))");
        await Assert("$('wikiRows').children.length===1 && $('wikiRecipe').textContent.includes('0.36 SCU') && $('wikiRecipe').textContent.includes('9 minutes')","offline search with quantities and time");
        await Tap("#wikiRecipe button");
        await Assert("$('wikiRecipe').textContent.includes('Sample mission')","mission lookup for selected blueprint");
        await Assert("$('blueprintView').scrollHeight<=$('blueprintView').clientHeight+1 && $('wikiRecipe').scrollWidth<=$('wikiRecipe').clientWidth+1","catalog fits the Edge touchscreen");
        using(var preview=File.Create(Path.Combine(AppContext.BaseDirectory,"blueprints.png")))
            await web.CapturePreviewAsync(CoreWebView2CapturePreviewImageFormat.Png,preview);
        await Js("""
            window.goodWiki=window.fetch;
            window.fetch=async(url,opts)=>{
              const page=await (await goodWiki(url,opts)).json();
              if(url.endsWith('page=2'))page.data[0].game_version='different';
              return {ok:true,json:async()=>page};
            }
            """);
        await Tap("#wikiUpdate");
        await Assert("!$('wikiUpdate').disabled&&$('wikiStatus').textContent.includes('failed')&&$('wikiRecipe').textContent.includes('Sample mission')","mixed patches rejected without replacing cached missions");
        await Js("window.fetch=async()=>{throw Error()}");
        await Tap("#wikiUpdate");
        await Assert("$('wikiStatus').textContent.includes('failed')&&$('wikiRecipe').textContent.includes('Sample mission')","failed download keeps local catalog");
        await Tap("#wikiTrack");
        await Js("$('inputs').children[1].lastChild.value=$('inputs').children[1].lastChild.value.replace('0.36','0.42');$('record').click();window.fetch=window.originalFetch");
        await Assert("targets().join()==='Agricium,Hadanite' && document.querySelector('.recipes').textContent.includes('0.42 SCU') && document.querySelector('.materials').textContent.includes('3885') && book.recipes[0].values[2].includes('Sample mission')","editable quantities preserve refinery and RS names");
        await Assert("(()=>{const g=document.querySelectorAll('.materials .gatherRow');return g.length===2&&g[0].textContent.includes('0.42 SCU')&&g[0].textContent.includes('Test Cannon')&&g[1].textContent.includes('× 7')&&g[1].tagName==='DIV'})()","shopping list shows what is left and which blueprint needs it");
        await Assert("(()=>{const old=book.recipes;const r=(a,b,done=[])=>({values:[a,b,'','',''],done,complete:false});book.recipes=[r('One','Gold x 0.5 SCU, Iron x 2'),r('Two','gold x 0.25 SCU, Iron x 1 SCU'),r('Three','Gold x 9 SCU',['Gold']),{...r('Four','Gold x 5 SCU'),complete:true},r('Five','Gold')];const g=gathering();book.recipes=old;const gold=g.find(x=>x.name==='Gold'),iron=g.find(x=>x.name==='Iron');return g.length===2&&gold.scu===.75&&gold.open&&gold.uses.join()==='One,Two,Five'&&iron.scu===1&&iron.count===2})()","shopping list totals skip gathered and finished items and never mix units");
        await Tap(".recipes [data-tab=catalog]");
        await Assert("document.querySelectorAll('.boardRow').length===2&&document.querySelector('.boardRow').textContent.includes('★ Test Cannon')&&document.querySelector('.boardRecipe').textContent.includes('RS 3885')&&document.querySelector('.boardRecipe').textContent.includes('0.36 SCU')","catalog recipes show on the Blueprints screen with tracked items starred");
        await Tap(".boardRow:nth-child(2)");
        await Assert("document.querySelector('.boardCard .boardName').textContent==='Test Cooler'&&document.querySelector('.boardRow:nth-child(2)').getAttribute('aria-pressed')==='true'&&book.recipes.length===1","choosing a catalog recipe previews it without tracking");
        await Tap(".boardDone");
        await Assert("$('entry').open&&$('inputs').children[0].lastChild.value==='Test Cooler'&&book.recipes.length===1","Track this asks for review before saving");
        await Tap("#entry [data-close]");
        await Js("(()=>{const i=document.querySelector('.boardFind input');i.value='cannon';i.dispatchEvent(new Event('input'))})()");
        await Assert("document.querySelectorAll('.boardRow').length===1&&document.querySelector('.boardFind input').value==='cannon'","search filters the list in place");
        await Tap(".recipes [data-tab=tracked]");
        await Assert("document.querySelector('.boardCount').textContent.includes('0 / 2')&&document.querySelector('.materials .sourceNote').textContent.includes('community chart')","tracked recipe shows progress and the RS source is stated");
        await Assert("(()=>{const saved=localStorage.getItem(key);const old=structuredClone(config),p=old.pages.find(p=>p.id==='blueprints');p.items=JSON.parse(originalBlueprints);localStorage.setItem(key,JSON.stringify(old));const a=readLayout().pages.find(p=>p.id==='blueprints').items;p.items[0].w=3;localStorage.setItem(key,JSON.stringify(old));const b=readLayout().pages.find(p=>p.id==='blueprints').items;if(saved===null)localStorage.removeItem(key);else localStorage.setItem(key,saved);return a[0].w===6&&b[0].w===3&&b[1].x===5})()","untouched Blueprints layout upgrades and customized ones stay");
        await Js("document.querySelector('.recipes .record button:last-child').click();window.fetch=goodWiki;blueprints.open()");
        await Tap("#wikiUpdate");
        await Assert("!$('wikiUpdate').disabled && $('wikiStatus').textContent.includes('Saved') && $('wikiRecipe').textContent.includes('Sample mission') && book.recipes[0].complete && book.recipes[0].values[1].includes('0.42')","catalog refresh preserves progress, edits and same-patch mission cache");
        await Js("window.fetch=window.originalFetch;$('blueprintView').close();entry('recipes');$('inputs').children[0].lastChild.value='Test';$('inputs').children[1].lastChild.value='Gold, Iron';$('record').click()");
        await Assert("targets().length===2 && document.querySelector('.materials').innerText.includes('3585')","blueprint to ore targets");
        await Js("document.querySelector('.recipes .record button:nth-of-type(2)').click()");
        await Assert("targets().join()==='Iron'","collected materials leave target list");
        await Js("entry('refinery');['Test station','Iron',1,30].forEach((v,i)=>$('inputs').children[i].lastChild.value=v);$('record').click()");
        await Assert("document.querySelector('[data-until]').textContent==='1h 30m'","refinery timer");
        await Assert("""
            (()=>{
              const calc=refinery.quote(['Station','Iron','0','30','Dinyx Solventation','32','','','10000','500']);
              const exact=refinery.quote(['Station','Iron','0','30','Dinyx Solventation','32','13','0','10000','500']);
              const legacy={values:['Old','Gold','1','30'],until:Date.now()+2700000};
              return calc.output===14.4&&calc.fee===2560&&calc.profit===140940&&exact.profit===129500&&
                refinery.quote(legacy.values).profit===null&&Math.abs(refinery.progress(legacy,Date.now())-50)<.1;
            })()
            ""","refinery estimates, zero fee override and older saved timers");
        await Tap(".refinery .orderEdit");
        await Js("window.originalEnd=book.refinery[0].until;const quoteInputs=$('inputs').querySelectorAll('input,select');quoteInputs[4].value='Dinyx Solventation';quoteInputs[5].value='32';quoteInputs[8].value='10000';quoteInputs[9].value='500';quoteInputs[5].dispatchEvent(new Event('input',{bubbles:true}))");
        await Assert("$('orderTotals').textContent.includes('140,940')&&$('orderTotals').textContent.includes('14.4')","refinery quote preview recomputes immediately");
        using(var form=File.Create(Path.Combine(AppContext.BaseDirectory,"refinery-form.png")))
            await web.CapturePreviewAsync(CoreWebView2CapturePreviewImageFormat.Png,form);
        await Tap("#record");
        await Assert("book.refinery[0].until===originalEnd&&document.querySelector('.refinery .orderCard').textContent.includes('Test')&&document.querySelector('.refinery progress')","editing costs keeps deadline and matches outstanding blueprint");
        await Tap(".refinery .newOrder");
        await EnterScan("order3","1");
        await Assert("$('entry').open&&$('inputs').children[3].lastChild.value==='1'","touch keypad updates minutes without closing order");
        await Js("['Second station','Gold','0','1','Ferron Exchange','10','4','-1','100'].forEach((v,i)=>$('inputs').querySelectorAll('input,select')[i].value=v);$('record').click()");
        await Assert("$('entry').open&&$('entryError').textContent&&book.refinery.length===1","invalid charge does not save");
        await Js("$('inputs').querySelectorAll('input,select')[7].value='700';$('record').click()");
        await Assert("book.refinery.length===2&&document.querySelectorAll('.refinery .orderCard').length===2&&document.querySelector('.refinery .orderCard').textContent.includes('-300')","simultaneous orders sorted by deadline with negative profit");
        await Js("book.refinery[1].until=Date.now()+600;book.refinery[1].start=Date.now()-5400000;storeBook();selectPage(config.pages[0])");
        await Assert("!$('refineryReady').hidden&&$('refineryReady').textContent.includes('1')&&page.id==='flight'","refinery completion reaches Flight without opening a dialog");
        await Tap("#refineryReady");
        await Assert("$('refineryView').open&&document.querySelector('#refineryView progress').value===100&&document.querySelector('#refineryView [data-until]').textContent==='Ready'","timer completes in expanded refinery manager");
        using(var manager=File.Create(Path.Combine(AppContext.BaseDirectory,"refinery.png")))
            await web.CapturePreviewAsync(CoreWebView2CapturePreviewImageFormat.Png,manager);
        await Tap("#refineryView .collectOrder");
        await Assert("$('refineryReady').hidden&&targets().includes('Iron')&&book.refinery[1].complete","collection clears alert and leaves blueprint confirmation to pilot");
        await Tap("#refineryView .historyOrders");
        await Assert("document.querySelector('#refineryView .orderCard').textContent.includes('Iron')&&JSON.parse(localStorage.getItem(bookKey)).refinery[1].collected","collected orders persist in history");
        await Tap("#refineryView .assignMaterial");
        await Assert("!targets().includes('Iron')&&book.recipes[0].done.includes('Iron')","explicit assignment updates blueprint progress");
        await Tap("#refineryView .reopenOrder");
        await Assert("!book.refinery[1].complete&&!$('refineryReady').hidden","reopen restores ready order");
        await Tap("#refineryView .activeOrders");
        await Tap("#refineryView .collectOrder");
        await Tap("#refineryView [data-close]");
        await Assert("page.id==='flight'&&$('refineryReady').hidden","manager closes on original screen");
        await Assert("parseBinds('<ActionMaps><actionmap name=\"flight\"><action name=\"test\"><rebind input=\"js1_button1\"/></action></actionmap></ActionMaps>')[0][2]==='js1_button1'","read-only exported bindings");
        await Js("selectPage(config.pages[0])");
        await Tap("#edit");
        await Assert("document.querySelector('.editing')","touch edit mode");
        await Tap(".altitude");
        await Assert("document.querySelector('#panel').open","panel editor");
        await Js("$('x').value=9;preview()");
        await Assert("$('apply').disabled","overlap refused");
        await Js("$('x').value=7;$('label').value='Height';$('w').value=1;preview();$('apply').click();$('edit').click()");
        await Assert("document.querySelector('.altitude').innerText.toUpperCase().includes('HEIGHT')","resize and label");
        await Js("settingsView.open('set-look');$('name').value='Pilot';$('name').onchange();$('settings').close()");
        await Assert("""
            (()=>{
              const kept=structuredClone(config.pages),p0=page;
              settingsView.open('set-screens');
              const rows=[...$('pages').children],first=rows[0].children;
              first[1].value='';first[1].onchange();const named=config.pages[0].name===kept[0].name&&first[1].value===kept[0].name;
              for(const row of rows.slice(1)){row.children[0].checked=false;row.children[0].onchange()}
              first[0].checked=false;first[0].onchange();
              const one=first[0].checked&&!config.pages[0].hidden&&$('pagesNote').textContent.includes('at least one')&&page===config.pages[0];
              $('settings').close();
              config.pages=kept;page=kept.find(p=>p.id===p0.id&&p.name===p0.name);save();
              return named&&one&&JSON.parse(localStorage.getItem(key)).pages.every((p,i)=>!!p.hidden===!!kept[i].hidden);
            })()
            ""","tab settings refuse a blank name and hiding every screen");
        web.Reload();await Task.Delay(400);
        await Assert("$('brand').textContent==='Pilot' && page.items[2].w===1","layout and callsign saved");
        await Assert("config.auto===false","manual mode survives restart");
        await Assert("book.refinery.length===2&&book.refinery[1].complete&&book.refinery[0].until>Date.now()&&book.recipes[0].done.includes('Iron')","refinery queue, history and blueprint assignment survive reload");
        await Js("blueprints.open()");
        await Assert("$('wikiRows').children.length===2 && $('wikiRecipe').textContent.includes('Sample mission') && book.recipes[1].values[1].includes('0.42') && book.recipes[1].complete","cached mission and corrected recipe survive offline reload");
        await Js("$('blueprintView').close()");
        await Assert("""
            $('decoyKey').value==='H'&&$('noiseKey').value==='J'&&
            [...powerAssignments.keys()].map(id=>$(id).value).filter(Boolean).join()==='F5,F6,F7,F8'&&
            document.querySelectorAll('.keyHint').length===12&&document.querySelector('.bindingSource').textContent.includes('checked')&&
            $('useKeys').checked&&$('usePowerKeys').checked&&$('keyboardOptions').disabled&&!counterKeys.decoy
            ""","single keys default on under the game buttons switch only");
        await Js("$('edit').click();");
        await Tap(".altitude");
        await Js("$('hide').click();$('add').click()");
        await Assert("$('hidden').innerText.toUpperCase().includes('HEIGHT')","hide without losing widget");
        await Js("$('hidden').firstElementChild.click();$('apply').click();$('edit').click()");
        await Assert("document.querySelector('.altitude') && !editing","restore panel");
        async Task Connect(string phrase,bool buttons){
            await Js("$('connect').click();$('phrase').value="+JsonSerializer.Serialize(phrase)+";$('controls').checked="+(buttons?"true":"false")+";$('live').click()");
        }
        await Connect(Guid.NewGuid().ToString("N"),false);
        await Assert("mode==='Offline' && !data.speed && !$('phrase').value && message.includes('rejected')","authentication failure clears data");
        await Assert("!savedLink","rejected passphrase never saved");
        await Connect(Game.Pass,false);
        await Assert("mode==='Live' && data.speed===912 && data.health===50 && Math.round(data.hydrogen)===42 && data.quantum===null && data.altitude===null && document.querySelector('.name').textContent==='Test <vessel>'","gRPC stream, units, missing values, escaped ship name");
        if(Game.Lists!=0) throw new Exception("Read-only mode listed commands");
        await Assert("!document.querySelector('[data-control]')","read-only tiles send no commands");
        await Assert("(()=>{const el=document.createElement('div');el.innerHTML=powerPanel();return el.querySelectorAll('button:disabled').length===14})()","read-only MFD power management");
        await Assert("document.querySelectorAll('.counterBar button:disabled').length===2","read-only Flight countermeasures");
        await Assert("(()=>{const d=document.createElement('div');d.innerHTML=commsPanel();return d.querySelectorAll('button:disabled').length===4&&!d.querySelector('[data-comms]')})()","read-only Comms cannot place calls");
        await Assert("savedLink && !$('phrase').value","authenticated link saved");
        web.Reload();await Task.Delay(500);
        await Assert("mode==='Live' && savedLink && !actions.length && !$('phrase').value && !$('controls').checked&&!counterKeys.decoy&&!counterKeys.power","restart reconnects read only without re-entry");
        await Js("$('commands').click();$('inspect').click()");
        await Assert("points.length===179 && new Set(points.map(p=>p.Path)).size===179 && points.some(p=>p.Path==='vehicle.state.flight.instruments.speed'&&p.Available) && points.some(p=>p.Path==='vehicle.state.flight.instruments.quantum_fuel'&&!p.Available) && catalog.length===8 && actions.length===0","schema presence and action inspection in read-only mode");
        Console.WriteLine("Telemetry paths "+await Js("points.length"));
        await Js("send('tap',{name:'v_lights'});$('inventory').close()");
        await Task.Delay(200);
        if(Game.Taps!=0)throw new Exception("Inspect armed buttons");
        await Assert("data.contract?.title==='Go <north>' && data.events.length===1 && data.faces[1]===50 && data.armament[0].ready && data.alerts[9]===6 && data.ping===41 && data.fps===88","new telemetry, one-shot details and events");
        await Assert("data.shard==='Test <shard>'&&screenWidgets.network.draw().includes('Test &lt;shard&gt;')&&!screenWidgets.network.draw().includes('<shard>')","server name reported and escaped");
        await Assert("""
            (()=>{
              const keep=data;
              data={events:[{time:'23:59:50',name:'ActorEnterSeat',ship:'Test <ship>'},{time:'00:00:20',name:'ActorLeaveSeat'},{time:'00:01:00',name:'ActorDead'}],
                journal:{status:'Local log',flights:[{time:'00:00:21',label:'Left controls',value:'X'},{time:'00:00:10',label:'Jump cut short',value:'Possible interdiction'},
                  {time:'00:00:05',label:'Fuel estimate (raw)',value:'12'}],injuries:[{time:'00:00:40',label:'Head',value:'Tier 1'}],
                  contracts:[{title:'Haul',time:'23:59:00',state:'Complete',done:1,total:1,open:[],ended:'00:00:30'}]}};
              const rows=sessionEvents(90),html=eventList();
              data.journal.status='Log unavailable';const offline=sessionEvents(90);
              data=keep;
              return rows.map(r=>r.text).join('|')==='You died|Head injured. Tier 1|Contract complete. Haul|Left the seat|Jump cut short. Possible interdiction|Boarded Test <ship>|Contract accepted. Haul'&&
                rows.map(r=>r.tone).join()==='bad,bad,good,,note,,info'&&html.includes('Test &lt;ship&gt;')&&offline.length===3;
            })()
            ""","event log reads as plain sentences in order across midnight without repeats");
        await Js("selectPage(config.pages.find(t=>t.id==='contracts'))");
        await Assert("document.querySelector('.mission').textContent.includes('Go <north>') && data.contract.objective==='Land'","tracked contract rendered safely");
        await Assert("""
            (()=>{
              const old=data,row=(title,state,open=[])=>({title,time:'10:00:00',state,done:1,total:2,open});
              const show=contracts=>{data={...old,contract:{title:'Haul',giver:'x',objective:'Load',done:0,total:1},journal:contracts&&{status:'Local log',contracts}};const box=document.createElement('div');box.innerHTML=mission();return box};
              try{
                const one=show([row('Haul','Active',['hidden']),row('<b>Scan</b>','Active',['First','Second','Third']),row('Old','Failed')]),twin=show([row('Haul','Active'),row('Haul','Active')]),none=show([]),off=show(null);
                return one.querySelectorAll('.heldRow').length===3&&one.querySelectorAll('.tracked').length===1&&!one.textContent.includes('hidden')&&!one.querySelector('.heldRow b b')&&
                  one.textContent.includes('<b>Scan</b>')&&one.textContent.includes('Second')&&!one.textContent.includes('Third')&&one.textContent.includes('2 active')&&one.querySelector('.ended b.danger').textContent==='Failed'&&
                  !twin.querySelector('.tracked')&&none.textContent.includes('No other contracts')&&off.textContent.includes('log reader');
              }finally{data=old}
            })()
            ""","contract list marks one tracked contract, escapes names and explains when it is off");
        await Assert("(()=>{const p=document.querySelector('.mission>.scroll p').getBoundingClientRect(),s=document.querySelector('.mission>.scroll').getBoundingClientRect(),h=document.querySelector('.mission>.held').getBoundingClientRect();return p.height>0&&p.bottom<=s.bottom+1&&s.bottom<=h.top+1})()","tracked objective stays visible above the contract list");
        await Js("$('auto').click()");
        await Assert("page.id==='ground'","automatic ground screen");
        await Assert("$('grid').classList.contains('vectorGround') && document.querySelectorAll('.gScope .shieldArc').length===2 && document.querySelector('.gScope .fore').textContent.includes('75%') && document.querySelector('.gScope .aft').textContent.includes('50%') && document.querySelector('.gScope .hull b').textContent==='80%' && document.querySelector('.gDrive').textContent.includes('912')","ground HUD displays live speed, hull and both shield faces");
        await Tap("#layout");
        await Assert("!$('grid').classList.contains('vectorGround') && document.querySelector('.custom')","Ground keeps its editable grid");
        await Tap("#layout");
        await Assert("$('grid').classList.contains('vectorGround')","Ground deck restored");
        Game.Vehicle=VehicleType.Spaceship;
        await Assert("page.id==='flight'","enter pilot seat");
        await Assert("!$('flightWarning').hidden&&$('flightWarning').textContent==='Missile lock'&&$('flightWarning').classList.contains('danger')","live missile annunciator");
        Game.RoverStation="Pilot";
        await Assert("page.id==='ground' && data.ship==null && data.speed==null && !data.powerSeat && $('grid').textContent.includes('RSI Ursa Rover') && $('grid').textContent.includes('Driver') && $('grid').textContent.includes('Cannon') && $('grid').textContent.includes('50%') && !$('grid').querySelector('[data-control]')","Ursa driver without vehicle state follows seat and retains live readings");
        await Assert("document.querySelector('.gScope .ursa') && document.querySelector('.gScope .shield b').textContent==='—' && !document.querySelector('.gScope .shieldArc') && document.querySelectorAll('.gKeys .doorControls :disabled').length===2","read-only Ursa keeps unknown shields and door status neutral");
        using(var screenshot=File.Create(Path.Combine(AppContext.BaseDirectory,"rover.png")))
            await web.CapturePreviewAsync(CoreWebView2CapturePreviewImageFormat.Png,screenshot);
        await Assert("""
            (()=>{
              const unrelated={stance:'Seated',seat:'RSI_Other_SCItem_Seat_Pilot_123456789'};
              const normal={...data,vehicleType:'Ground',roverSeat:null,context:'ground'};
              const changed={kind:'custom',label:'Vehicle',readings:['speed','health']};
              resolveRoverSeat(unrelated);resolveRoverSeat(normal);
              return !unrelated.context&&!unrelated.roverSeat&&!normal.roverSeat&&!groundContent(changed)&&
                !$('grid').textContent.includes('Velocity')&&$('grid').textContent.includes('Unavailable')&&
                [...$('grid').querySelectorAll('article')].every(c=>c.scrollHeight<=c.clientHeight+1);
            })()
            ""","Ursa fallback fits, respects customized readings and leaves other vehicles alone");
        Game.RoverStation="CoPilot";
        await Assert("page.id==='ground' && $('grid').textContent.includes('Passenger') && $('craftTitle').textContent.includes('Ursa')","Ursa copilot without vehicle state");
        Game.RemoteTurret=true;
        await Assert("page.id==='weapons' && data.night==='On'","Ursa remote turret beats passenger seat");
        Game.RemoteTurret=false;
        await Assert("page.id==='ground' && $('grid').textContent.includes('Passenger')","leave turret into Ursa passenger station");
        Game.OnFoot=true;
        await Assert("page.id==='foot' && !data.roverSeat","leaving Ursa overrides lingering seat name");
        Game.OnFoot=false;
        Game.RoverStation=null;
        await Assert("page.id==='flight' && !data.roverSeat && data.speed===912","restored vehicle after Ursa");
        await Js("selectPage(config.pages.find(t=>t.id==='nav'))");
        await Task.Delay(750);
        await Assert("page.id==='nav'","manual selection stays until transition");
        Game.LingeringShip=true;
        Game.OnFoot=true;
        await Assert("page.id==='foot' && data.ship==='Seat test'","stand up inside a ship with lingering vehicle data");
        await Assert("$('flightWarning').hidden","seat exit clears ship warnings");
        await Assert("document.querySelector('.suitBody.beating .pulseBlock b')?.textContent==='90' && document.querySelector('.air .levelCritical') && document.querySelector('.radiation .levelLow') && !document.querySelector('[data-suit]:enabled') && $('journalButton').hidden","live pulse and exposure warnings with read-only SDK and no log permission");
        await Assert("document.querySelector('.trend polyline').points.numberOfItems>=2 && Math.abs(parseFloat(getComputedStyle(document.querySelector('.pulseIcon')).animationDuration)-60/90)<.01 || matchMedia('(prefers-reduced-motion: reduce)').matches && document.querySelector('.trend polyline').points.numberOfItems>=2 && getComputedStyle(document.querySelector('.pulseIcon')).animationName==='none'","pulse history from SDK frames and motion preference");
        Game.OnFoot=false;
        Game.DoorsOpen=true;
        await Assert("page.id==='flight'","re-enter the same pilot seat");
        await Assert("data.doors==='Opened' && document.querySelector('.doorControls button:disabled b')?.textContent==='Checking'","transition door report waits for fresh samples after boarding");
        Game.DoorsOpen=false;
        await Assert("document.querySelector('.doorControls b')?.textContent==='Closed'","closed readings supersede an open report during boarding");
        Game.Role=ActorCrewRole.Gunner;
        await Assert("page.id==='weapons'","transfer to gunner station");
        Game.ShipName="ARGO MOLE";
        Game.Operator=ActorOperatorMode.Mining;
        await Assert("page.id==='mining'&&document.querySelector('.laserChoice')?.textContent.includes('Manual')","mining station beats generic gunner role without guessing the installed head");
        Game.MiningHead="Helix II Mining Laser";
        await Assert("document.querySelector('.headField').textContent.includes('SDK')&&document.querySelector('.laserChoice').textContent.includes('Helix II')","matching SDK weapon name selects the reported mining head");
        Game.MiningHead=null;
        await Assert("!document.querySelector('.headField').textContent.includes('SDK')&&document.querySelector('.laserChoice').textContent.includes('Manual')","no lingering SDK head when report ends");
        await Tap(".laserChoice");
        await Tap("#laserOptions [data-laser='Arbor MH2']");
        Game.ShipName="ARGO MOLE Teach's Special";
        await Assert("data.ship.includes('Teach')&&document.querySelector('.laserChoice').textContent.includes('Manual')","Teach MOLE keeps a separate mining setup");
        await Tap(".laserChoice");
        await Assert("$('laserReport').textContent.includes('Helix II')&&$('laserReport').textContent.includes('Klein S2')","Teach MOLE stock reference leaves the active seat unverified");
        await Tap("#laserOptions [data-laser='Klein S2']");
        Game.ShipName="ARGO_MOLE_Teach";
        await Assert("data.ship==='ARGO_MOLE_Teach'&&document.querySelector('.laserChoice').textContent.includes('Klein S2')","Teach MOLE aliases recall the same choice");
        Game.ShipName="MISC Prospector";
        await Assert("data.ship==='MISC Prospector'&&document.querySelector('.laserChoice').textContent.includes('Manual')","Prospector never inherits MOLE loadout");
        Game.ShipName="ARGO MOLE";
        await Assert("document.querySelector('.headField').textContent.includes('Saved')&&document.querySelector('.laserChoice').textContent.includes('Arbor MH2')","remember manual head separately per ship");
        Game.Role=ActorCrewRole.Pilot;
        Game.Operator=ActorOperatorMode.Flight;
        await Assert("page.id==='flight'&&!$('miningButton').hidden&&document.querySelector('header').scrollWidth<=innerWidth","mining ship shortcut leaves flight instruments visible");
        await Tap("#miningButton");
        await Assert("page.id==='mining'","mining shortcut opens workstation");
        Game.ShipName="Drake Golem Teach's Special";
        Game.MiningHead="KLWE_LaserRepeater_S1_123456789";
        await Assert("data.ship.includes('Teach')&&document.querySelector('.laserChoice')?.textContent.includes('Manual')","Golem repeaters never infer a mining head");
        await Tap(".laserChoice");
        await Assert("$('laserReport').textContent.includes('Pitman S1')&&$('laserReport').textContent.includes('unverified')","Teach's Special offers a labeled stock reference");
        await Tap("#laserPicker [data-close]");
        await Js("selectPage(config.pages.find(t=>t.id==='flight'))");
        await Assert("!$('miningButton').hidden&&document.querySelector('.vehicle .scope')?.dataset.hull==='Golem'","Teach's Special uses Golem schematic and mining shortcut on the edited grid");
        await Tap("#layout");
        await Assert("!$('miningButton').hidden&&document.querySelector('.vScope .scope')?.dataset.hull==='Golem'","Teach's Special uses Golem schematic and mining shortcut on Vector");
        await Tap("#layout");
        Game.MiningHead=null;
        Game.ShipName="Crusader C1 Spirit";
        await Assert("data.ship==='Crusader C1 Spirit'&&$('miningButton').hidden","non-mining ship clears shortcut");
        Game.Operator=ActorOperatorMode.Mining;
        await Assert("page.id==='mining'","mining operator mode");
        Game.Operator=ActorOperatorMode.Flight;
        await Assert("page.id==='flight'","return to piloting");
        await Js("$('edit').click()");
        Game.Eva=true;
        await Assert("data.stance==='Eva' && page.id==='flight' && editing","EVA does not interrupt editor");
        await Js("$('edit').click()");
        await Assert("page.id==='foot' && data.ship!==null","EVA after closing editor");
        await Assert("document.querySelector('.suitLine b')?.textContent==='EVA' && !document.querySelector('.beating')","EVA badge and no false pulse");
        Game.Eva=false;
        Game.Vehicle=VehicleType.Gravlev;
        await Assert("page.id==='ground'","enter gravlev");
        Game.LingeringShip=false;
        Game.OnFoot=true;
        await Assert("page.id==='foot' && !data.contract && !data.armament && !data.faces && data.events.length===1","auto switch and no stale data");
        await Js("$('auto').click();$('tabs').firstElementChild.click()");
        await Assert("data.health===50 && data.speed===null && document.querySelector('.name').textContent==='—'","absent vehicle clears ship");
        await Connect(Game.Pass,true);
        await Assert("actions.includes('test_ping')","live command list");
        Console.WriteLine("Simulated bindings "+await Js("counterKeys"));
        await Assert("""
            counterKeys.decoy==='H'&&counterKeys.noise==='J'&&Object.keys(counterKeys.power).length===4&&
            counterKeys.power.v_engineering_assignment_weapons_increase==='F5'&&
            counterKeys.power.v_engineering_assignment_engine_increase==='F6'&&
            counterKeys.power.v_engineering_assignment_shields_increase==='F7'&&
            counterKeys.power.v_engineering_assignment_reset==='F8'
            ""","standard keyboard fallbacks configured with game buttons");
        await Js("send('tap',{name:'unlisted'});$('tabs').lastElementChild.click();$('grid').firstElementChild.click();$('newPanel').click();$('kind').value='action';$('kind').onchange();$('command').value='test_ping';$('command').onchange();$('apply').click();$('edit').click()");
        await Assert("document.querySelectorAll('.action').length===13 && document.querySelector('.command-panel:last-child .action:enabled')","starter controls and custom touch button");
        if(Game.Taps!=0)throw new Exception("Unexpected action");
        var testButton=await ScreenPoint(".command-panel:last-child .action");
        Pointer(0x246,testButton);
        Pointer(0x247,testButton);
        await Assert("$('toast').textContent.includes('Ok')","single touch RPC");
        await CheckFocus(cockpit,true,"custom touch command leaves window inactive");
        if(Game.Taps!=1||Game.LastAction!="test_ping")throw new Exception("Wrong action count or name");
        Game.OnFoot=false;
        Game.Vehicle=VehicleType.Spaceship;
        await Js("selectPage(config.pages.find(p=>p.id==='flight'))");
        await Tap("#layout");
        await Assert("$('grid').classList.contains('vectorFlight') && document.querySelector('.vScope .airframe')","Vector live telemetry after editing grid");
        await Assert("document.querySelector('button[data-control=lights]') && document.querySelector('button[data-control=ready]') && !document.querySelector('[data-control=vtol],[data-control=gear]')","available controls only, no gear retraction while landed");
        await Assert("document.querySelectorAll('.airframe polygon').length>100 && motion.key===null","landed 3D airframe rests");
        await Assert("$('serviceButton').classList.contains('due')&&$('serviceButton').querySelector('b').textContent==='1'&&!$('serviceDialog').open","stable landing flags hull without opening a modal");
        await Tap("#serviceButton");
        await Assert("$('serviceDialog').open&&document.querySelector('#serviceReadings [data-check=hull] small').textContent==='Damaged'&&document.querySelector('#serviceReadings [data-check=quantum] b').textContent==='—'","live service reads integrity and distinguishes unknown fuel");
        await Assert("[...$('serviceReadings').querySelectorAll('.serviceLabel')].map(e=>e.textContent).join()==='Repair,Restock,Refuel Quantum,Refuel Hydrogen'&&document.querySelector('#serviceReadings .restock').textContent.includes('Ammo & missiles')&&document.querySelector('#serviceReadings .restock [data-check=decoy] b').textContent==='25'&&document.querySelector('#serviceReadings .restock [data-check=noise] b').textContent==='10'","Restock covers ammo, missiles and both live countermeasures");
        using(var serviceFile=File.Create(Path.Combine(AppContext.BaseDirectory,"service.png")))
            await web.CapturePreviewAsync(CoreWebView2CapturePreviewImageFormat.Png,serviceFile);
        Game.Serviced=true;
        await Assert("!$('serviceButton').classList.contains('due')&&document.querySelector('#serviceReadings [data-check=hull] b').textContent==='100%'&&document.querySelector('#serviceReadings [data-check=hull] small').textContent==='Intact'","restored integrity clears reminder live");
        Game.FuelMode=1;
        await Assert("Math.round(data.hydrogen)===62&&Math.round(data.quantum)===33","engines on supplies both tanks");
        Game.FuelMode=2;
        await Assert("data.engines==='Off'&&data.hydrogen===null&&data.quantum===null&&[...document.querySelectorAll('.vTank b')].map(e=>e.textContent).join()==='—,—'&&!$('serviceButton').classList.contains('due')","shutdown zeros hidden across gauges and reminders");
        await Assert("['hydrogen','quantum'].every((k,i)=>{const row=document.querySelector('#serviceReadings [data-check='+k+']');return row.querySelector('b').textContent===['62%','33%'][i]&&row.querySelector('small').textContent==='Last known'})","Service labels pre-shutdown levels");
        Game.FuelMode=4;
        await Assert("data.engines==='Off'&&Math.round(data.quantum)===78&&document.querySelector('#serviceReadings [data-check=quantum] small').textContent==='In range'","positive fuel updates during shutdown stay live");
        Game.ShipName="Drake Cutlass Black";
        await Assert("data.ship==='Drake Cutlass Black'&&document.querySelector('#serviceReadings [data-check=hydrogen] b').textContent==='—'","no fuel history across ships");
        Game.ShipName="Crusader C1 Spirit";
        Game.FuelMode=3;
        await Assert("data.engines==='On'&&data.hydrogen===0&&data.quantum===0&&$('serviceButton').querySelector('b').textContent==='2'","genuine powered zeroes still flag both tanks");
        Game.FuelMode=0;
        await Assert("data.hydrogen===100&&data.quantum===null&&!$('serviceButton').classList.contains('due')","missing quantum capacity stays unknown");
        Game.EmptyDecoy=true;
        await Assert("$('serviceButton').querySelector('b').textContent==='1'&&document.querySelector('#serviceReadings .restock .danger b')?.textContent==='0'","empty decoys flag Restock");
        Game.EmptyDecoy=false;
        await Assert("!$('serviceButton').classList.contains('due')&&document.querySelector('#serviceReadings .restock [data-check=decoy] b').textContent==='25'","restock clears on new telemetry");
        await Tap("#serviceFloat");
        var serviceWindow=await Panel("Ship service","mode==='Live'&&document.querySelector('.serviceRow[data-check=hull] b')?.textContent==='100%'&&document.querySelector('.restock [data-check=noise] b')?.textContent==='10'");
        await Assert("!$('serviceDialog').open&&page.id==='flight'","service window leaves Flight available");
        await serviceWindow.ExecuteScriptAsync("send('close')");
        await Task.Delay(200);
        Game.Serviced=false;
        await Assert("Math.round(data.hull)===80","unserviced hull reading returns before the reference shape");
        await Task.Delay(150);
        await Js(hullProbe+"window.restShape=document.querySelector('.airframe').innerHTML");
        Game.Maneuver=7;
        await Task.Delay(900);
        await Assert("data.altitude===null&&data.heading===null&&motion.turn===0&&vector.draw({kind:'heading'}).includes('—')&&!/NaN|null/.test(content({kind:'heading'}))","heading hides where the game reports no altitude");
        Game.Maneuver=1;
        await Assert("data.speed===0&&data.landed==='Off'&&motion.bank>.05&&document.querySelector('.airframe').innerHTML!==restShape&&!$('serviceButton').classList.contains('due')","hover turn moves actual SVG and clears landing reminder");
        await Assert("data.radar===null&&document.querySelector('.vAux span b').textContent==='—'&&document.querySelector('.vAux').scrollWidth<=document.querySelector('.vAux').clientWidth+1","out-of-range float radar reading leaves room for density and door controls");
        await Assert("""
            (()=>{
              const saved={...motion},v={ship:'Example',seat:'x',vehicleType:'Spaceship',speed:200,climb:-160,heading:90,gear:'Retracted'};
              const angle=o=>{sampleMotion({...v,...o},9000);return motion.climb};
              const dive=angle({}),held=(sampleMotion(v,9100),sampleMotion(v,9900),motion.climb);
              const lift=angle({speed:20,climb:-20}),gear=angle({gear:'Deployed'}),missing=angle({climb:null}),still=angle({speed:0,climb:0});
              Object.assign(motion,saved);
              return Math.abs(dive+Math.asin(.8))<.001&&held===dive&&Math.abs(lift+.35)<.001&&Math.abs(gear+.35)<.001&&missing===0&&still===0;
            })()
            ""","steady dive holds its flight path angle, vertical landings stay near level");
        Game.Maneuver=2;
        await Assert("data.thrust===.75&&motion.pitch>.1&&document.querySelector('.speedLines').style.display==='inline'&&document.querySelector('.airframe polygon')","climbing turn responds to streamed thrust and speed");
        await Assert("data.boostLocked===true","a boost lockout reaches the dashboard");
        await Js("selectPage(config.pages.find(p=>p.id==='mfd'));chooseInstrument(page.items[0]);$('instruments').children[mfdPages.indexOf('defence')].click()");
        await Assert("document.querySelector('.statusScope .airframe polygon')&&motion.pitch>.1&&motion.bank>.05","MFD shows live maneuver");
        await Js("chooseInstrument(page.items[0]);$('instruments').children[mfdPages.indexOf('gunnery')].click();selectPage(config.pages.find(p=>p.id==='flight'))");
        Game.Maneuver=0;
        await Assert("data.radar===0&&document.querySelector('.vAux span b').textContent.includes('0')&&motion.bank===0&&motion.pitch===0&&document.querySelector('.airframe').innerHTML===restShape","landing levels the same hull and retains zero radar altitude");
        Game.Maneuver=4;
        await Assert("data.speed===20&&motion.bank===0&&motion.pitch===0&&hullPoints().length>0","straight level flight");
        await Js("window.coastShape=hullPoints()");
        Game.Maneuver=5;
        await Assert("data.speed===160&&motion.pitch>.05&&motion.bank===0&&hullPoints()!==coastShape","accelerating straight moves hull with no boost or climb");
        Game.Maneuver=6;
        await Assert("data.speed===20&&motion.pitch<-.05&&motion.bank===0&&hullPoints()!==coastShape","braking moves hull in opposite direction");
        Game.Maneuver=0;
        await Assert("data.landed==='On'&&motion.pitch===0&&document.querySelector('.airframe').innerHTML===restShape","landing clears speed response");
        if(Game.Taps!=1)throw new Exception("Service and flight motion sent a game command");
        await Assert("document.querySelector('.vScope .scope').dataset.hull==='Spirit' && motion.stamp.startsWith('Spirit/')","C1 Spirit selected from live ship name");
        Game.ShipName="Drake Cutlass Black";
        await Assert("document.querySelector('.vScope .scope').dataset.hull==='Cutlass' && motion.stamp.startsWith('Cutlass/') && document.querySelector('.airframe polygon')","stationary ship swap refreshes the model");
        Game.ShipName="GLSN_Shiv";
        await Assert("document.querySelector('.vScope .scope').dataset.hull==='Shiv' && motion.stamp.startsWith('Shiv/') && document.querySelectorAll('.shieldArc').length===2","Shiv class replaces stock Cutlass and keeps shield faces");
        Game.ShipName="RSI Constellation Mk V Centaurus";
        await Assert("document.querySelector('.vScope .scope').dataset.hull==='Centaurus' && motion.stamp.startsWith('Centaurus/') && fleet.lookup(data.ship)===fleet.lookup('RSI_Constellation_Mk5_Centaurus') && fleet.lookup(data.ship)!==fleet.lookup('Constellation Andromeda')","Centaurus name and class select a dedicated Mk V schematic");
        Game.ShipName="Unknown <vessel>";
        await Assert("document.querySelector('.vScope .scope').textContent.includes('Diagram unavailable') && !document.querySelector('.airframe') && document.querySelectorAll('.shieldArc').length===2","unknown ship keeps shield faces without a generic fighter");
        Game.ShipName="Crusader C1 Spirit";
        await Assert("document.querySelector('.vScope .scope').dataset.hull==='Spirit' && document.querySelector('.airframe polygon')","ship schematic recovers on a match");
        await Assert("(()=>{const v={ship:'Example',vehicleType:'Spaceship',speed:150,climb:25,heading:359};sampleMotion(v,5000);sampleMotion({...v,heading:1},5100);const ok=motion.turn>0&&motion.turn<.55&&motion.climb>0;sampleMotion({...v,heading:1,climb:-25},5500);const level=motion.turn===0&&motion.climb<0;sampleMotion(data,performance.now());return ok&&level})()","heading wrap, climb, descent and turn decay");
        await Tap(".shipView");
        await Assert("!followShip && !document.querySelector('.airframe') && document.querySelectorAll('.shieldArc').length===2","fixed top view keeps shields");
        await Tap(".shipView");
        await Assert("followShip && document.querySelector('.airframe polygon')","resume follow view");
        await Tap("[data-control=lights]");
        await Assert("$('toast').textContent.includes('v_lights')","lights tap acknowledged");
        if(Game.Taps!=2||Game.LastAction!="v_lights")throw new Exception("Unexpected lights command count");
        async Task Toggle(string selector,string action){
            int before=Game.Taps;
            await Js("$('toast').textContent=''");
            await Tap(selector);
            await Assert($"!$('confirmAction').open && !$('instrument').open && $('toast').textContent.includes('{action} • Ok')","one tap "+selector);
            if(Game.Taps!=before+1||Game.LastAction!=action||Game.Hold!=null)throw new Exception("Incorrect toggle request for "+selector);
        }
        await Toggle("[data-control=engines]","v_power_toggle_thrusters");
        await Toggle("[data-control=shieldGen]","v_power_toggle_shields");
        await Js("selectPage(config.pages.find(p=>p.id==='mfd'))");
        await Toggle(".mfd [data-control=engines]","v_power_toggle_thrusters");
        await Toggle(".mfd [data-control=shieldGen]","v_power_toggle_shields");
        await Assert("document.querySelectorAll('.powerBank [data-power]:enabled').length===4 && document.querySelectorAll('.powerBank [data-power]:disabled').length===6 && !document.querySelector('.powerBank [data-control=weapons]')","only increase and reset have default single taps");
        await Tap(".powerBank [data-power=v_engineering_assignment_reset]");
        await Assert("$('toast').textContent==='Test key F8'","default power reset with no extra setup");
        await Assert("document.querySelector('.powerTitle small').textContent==='On / off only' && document.querySelectorAll('.powerBank [data-control=engines] .energized').length===4 && !document.querySelector('.powerBank [data-control=shieldGen] .energized')","live shows binary power without invented levels");
        await Tap(".powerBank [data-setup-power]");
        await Assert("$('settings').open && !$('set-keys').hidden && $('live').offsetParent && $('keysOff').hidden && $('usePowerKeys').checked&&!$('keyboardOptions').disabled","MFD shortcut shows current keyboard fallback options");
        await Js("$('usePowerKeys').click();$('useKeys').click();$('live').click()");
        await Assert("mode==='Live' && actions.includes('v_lights') && document.querySelectorAll('.powerBank [data-power]:disabled').length===10 && !document.querySelector('.powerBank [data-control=weapons]')","unlisted power commands disabled independently of switches after opt-out");
        await Js("openActions('Power')");
        await CheckFocus(cockpit,true,"Actions commands keep tap protection");
        await Toggle("#commandList [title=v_power_toggle_shields]","v_power_toggle_shields");
        await Js("openActions()");
        await Tap("#commandList [title=test_eject]");
        await Assert("$('confirmAction').open && $('question').textContent.includes('eject')","eject still requires confirmation");
        await CheckFocus(cockpit,true,"confirmation buttons keep tap protection");
        await Tap("#confirmAction [data-close]");
        if(Game.Taps!=7||Game.LastAction!="v_power_toggle_shields")throw new Exception("Unexpected command after cancel");
        await Js("send('tap',{name:'v_lights',hold:500});send('tap',{name:'v_invoke_ping',hold:11000})");
        await Task.Delay(200);
        if(Game.Taps!=7)throw new Exception("Invalid hold sent");
        await Js("requestCommand('v_invoke_ping',false,500)");
        await Assert("$('toast').textContent.includes('v_invoke_ping • Ok')","allowed hold forwarded");
        if(Game.Hold!=500||Game.Taps!=8)throw new Exception("Incorrect hold");
        await Js("selectPage(config.pages.find(p=>p.id==='flight'))");
        await Assert("document.querySelectorAll('.counterBar button:disabled').length===2 && document.querySelector('.counterBar').innerText.includes('25')","unlisted countermeasures still report counts");
        await Assert("document.querySelectorAll('.vehicle .shieldArc').length===2","two shield faces from game");
        await Js("$('connect').click();$('controls').checked=true;$('useKeys').checked=true;$('decoyKey').value='H';$('noiseKey').value='H';$('live').click()");
        await Assert("$('settings').open && $('linkInfo').textContent.includes('unique')","duplicate countermeasure keys refused");
        await Js("$('noiseKey').value='J';$('live').click()");
        await Assert("mode==='Live' && fallbackKey(controlNames.decoy)==='H' && document.querySelector('.counterBar [data-control=noise]')","manual key routing after explicit opt-in");
        await Tap(".counterBar [data-control=decoy]");
        await Assert("$('toast').textContent==='Test key H'","decoy uses isolated test key handler");
        Game.Menu=true;
        await Task.Delay(350);
        await Tap(".counterBar [data-control=noise]");
        await Assert("$('toast').textContent.includes('game menu')","menu blocks key requests");
        Game.Menu=false;
        await Task.Delay(350);
        await Tap(".counterBar [data-control=noise]");
        await Assert("$('toast').textContent==='Test key J'","noise uses isolated test key handler");
        if(Game.Taps!=8)throw new Exception("Key path duplicated game commands");
        Game.LaunchActions=true;
        await Js("send('inspect')");
        await Assert("actions.includes(controlNames.decoy) && !fallbackKey(controlNames.decoy)","SDK priority with keys configured");
        await Assert("document.querySelectorAll('.counterBar [data-control]').length===2 && document.querySelector('.counterBar [data-control=noise] b').textContent==='10'","Flight launch buttons reflect the new catalog");
        foreach(var kind in new[]{"decoy","noise"}){
            int before=Game.Taps;
            await Tap($".counterBar [data-control={kind}]");
            if(Game.Taps!=before+1||Game.LastAction!=$"v_weapon_countermeasure_{kind}_launch"||Game.Hold!=null)throw new Exception("Wrong countermeasure request");
            Console.WriteLine("PASS Flight single tap "+kind);
        }
        Game.EmptyDecoy=true;
        await Assert("!document.querySelector('[data-control=decoy]') && document.querySelector('.counterBar button:disabled b').textContent==='0' && document.querySelector('[data-control=noise]')","empty decoy disables independently");
        Game.EmptyDecoy=false;
        await Js("selectPage(config.pages.find(p=>p.id==='weapons'))");
        await Assert("document.querySelectorAll('.pods [data-control]').length===2","Weapons countermeasure buttons");
        int streams = Game.Streams;
        await Js("selectPage(config.pages.find(p=>p.id==='flight'));$('tabs').children[3].scrollIntoView()");
        var coords=await Js("(()=>{const r=$('tabs').children[3].getBoundingClientRect();return {x:r.x+r.width/2,y:r.y+r.height/2}})()");
        using var pos=JsonDocument.Parse(coords);
        foreach(var type in new[]{"mousePressed","mouseReleased"})
            await web.CallDevToolsProtocolMethodAsync("Input.dispatchMouseEvent",JsonSerializer.Serialize(new {
                type,button="right",clickCount=1,x=pos.RootElement.GetProperty("x").GetDouble(),y=pos.RootElement.GetProperty("y").GetDouble()}));
        await Js("$('tabs').querySelector('.active').click();$('separate').checked=true;$('choices').children[12].click()");
        async Task<CoreWebView2> Panel(string title,string condition){
            for(int i=0;i<70;i++){
                var window=app.Windows.OfType<Cockpit>().SingleOrDefault(w=>w.Title.EndsWith("   /   "+title));
                if(window?.Content is WebView2CompositionControl v&&v.CoreWebView2 is {} child&&
                   await child.ExecuteScriptAsync("Boolean("+condition+")")=="true"){
                    Console.WriteLine("PASS independent "+title+" window");
                    return child;
                }
                await Task.Delay(100);
            }
            throw new Exception("Popout "+title+" unavailable. Windows "+string.Join(", ",app.Windows.OfType<Cockpit>().Select(w=>w.Title)));
        }
        var mfd=await Panel("MFD","pinned==='mfd' && mode==='Live' && data.speed===912 && $('connect').disabled && !$('mfdStrip').hidden && document.querySelector('.mfd .counterBar [data-control=noise]')");
        var social=await Panel("Social","pinned==='social' && mode==='Live' && !!document.querySelector('.crew')");
        foreach(var panel in app.Windows.OfType<Cockpit>().Where(w=>w!=cockpit))
            await CheckFocus(panel,true,"pop-out stays protected "+panel.Title);
        await Js("popTab(config.pages.find(p=>p.id==='mfd'))");
        await social.ExecuteScriptAsync("entry('crew');$('inputs').children[0].lastChild.value='Example pilot';$('record').click()");
        await Assert("page.id==='flight' && book.crew[0]?.values[0]==='Example pilot'","planner shared without moving Flight");
        await Js("book.refinery[0].until=Date.now()-100;storeBook()");
        await Panel("Social","!$('refineryReady').hidden&&pinned==='social'");
        await Panel("MFD","!$('refineryReady').hidden&&pinned==='mfd'");
        await Tap("#refineryReady",social);
        await Tap("#refineryView .collectOrder",social);
        await Tap("#refineryView [data-close]",social);
        await Assert("$('refineryReady').hidden&&book.refinery.every(o=>o.complete)&&page.id==='flight'","collection in detached Social clears main ready badge without moving Flight");
        await Panel("MFD","$('refineryReady').hidden&&book.refinery.every(o=>o.complete)&&pinned==='mfd'");
        if(Game.Streams!=streams||app.Windows.Count!=3)throw new Exception("Extra connection or duplicate window");
        await mfd.ExecuteScriptAsync("send('tap',{connection:connection-1,name:'v_lights'})");
        await Task.Delay(200);
        if(Game.Taps!=10)throw new Exception("Stale window command forwarded");
        await mfd.ExecuteScriptAsync("send('tap',{name:'v_lights'})");
        await Assert("$('toast').textContent.includes('v_lights')","shared connection for pop-out actions");
        if(Game.Taps!=11)throw new Exception("Popout tap count");
        await Assert("document.querySelectorAll('.vAux .doorControls button:disabled').length===2 && data.doors==='Closed' && data.locks==='Locked'","door states visible without commands");
        Game.UnknownDoors=true;
        Game.DoorActions=true;
        await Js("send('inspect')");
        await Assert("actions.includes(controlNames.doors) && document.querySelector('.vAux .doorControls button:disabled') && document.querySelector('.vAux [data-control=locks]')","unknown door state disables only the door toggle");
        Game.UnknownDoors=false;
        await Assert("document.querySelector('.vAux [data-control=doors] b')?.textContent==='Closed'","door control returns with telemetry");
        await Js("selectPage(config.pages.find(t=>t.id==='nav'))");
        Game.DoorsOpen=true;
        await Assert("page.id==='nav' && data.doors==='Opened'","open report received away from Flight");
        await Js("selectPage(config.pages.find(t=>t.id==='flight'))");
        await Assert("document.querySelector('.vAux .doorControls button:disabled b')?.textContent==='Checking' && document.querySelector('.vAux [data-control=locks]')","manual Flight entry rechecks doors without disabling locks");
        await Assert("document.querySelector('.vAux [data-control=doors] b.caution')?.textContent==='Open ?'","persistent open report on entry is identified as unconfirmed");
        Game.DoorsOpen=false;
        await Assert("document.querySelector('.vAux [data-control=doors] b')?.textContent==='Closed'","fresh closed report clears entry warning");
        if(Game.Taps!=11)throw new Exception("Flight status check sent a command");
        await Toggle(".vAux [data-control=locks]","v_toggle_all_doorlocks");
        await Toggle(".vAux [data-control=doors]","v_toggle_all_doors");
        await Assert("document.querySelector('.vAux [data-control=doors] b.caution')?.textContent==='Opened' && document.querySelector('.vAux [data-control=locks] b.caution')?.textContent==='Unlocked'","Vector reflects open and unlocked telemetry");
        await Tap("#layout");
        await Toggle(".vehicle [data-control=doors]","v_toggle_all_doors");
        await Toggle(".vehicle [data-control=locks]","v_toggle_all_doorlocks");
        await Assert("document.querySelector('.shipAccess [data-control=doors] b')?.textContent==='Closed' && document.querySelector('.shipAccess [data-control=locks] b')?.textContent==='Locked'","Grid reflects closed and locked telemetry");
        await Tap("#layout");
        Game.DoorsUnlocked=true;
        await Assert("document.querySelector('.vAux [data-control=locks] b')?.textContent==='Unlocked'","in-game lock changes update Flight without a HUD tap");
        Game.FreezeLocks=true;
        int lockTaps=Game.Taps;
        await Toggle(".vAux [data-control=locks]","v_toggle_all_doorlocks");
        await Assert("document.querySelector('.vAux [data-control=locks] span')?.textContent==='Locks …' && data.locks==='Unlocked'","lock request waits for the game state");
        await Assert("$('toast').textContent.includes('No lock change reported') && document.querySelector('.vAux [data-control=locks] b')?.textContent==='Unlocked ?'","accepted lock request without a change remains unconfirmed");
        if(Game.Taps!=lockTaps+1)throw new Exception("Repeated lock command");
        Game.FreezeLocks=false;
        Game.DoorsUnlocked=false;
        await Assert("document.querySelector('.vAux [data-control=locks] b')?.textContent==='Locked' && !$('toast').textContent.includes('No lock change reported')","late lock telemetry clears the warning");
        Game.RejectLocks=true;
        await Tap(".vAux [data-control=locks]");
        await Assert("$('toast').textContent.includes('Filtered') && document.querySelector('.vAux [data-control=locks] span')?.textContent==='Locks' && document.querySelector('.vAux [data-control=locks] b')?.textContent==='Locked'","filtered lock command keeps the reported state");
        Game.RejectLocks=false;
        await Assert("!document.querySelector('[data-control=atc]')","unlisted ATC cannot be called from Flight");
        Game.RoverStation="Pilot";
        await Js("selectPage(config.pages.find(p=>p.id==='ground'))");
        await Assert("data.roverSeat==='Driver' && document.querySelector('.gKeys [data-control=doors] b')?.textContent==='Toggle' && !document.querySelector('.gKeys [data-control=power]')","Ursa offers listed toggles without guessing status or enabling unlisted power");
        await Toggle(".gKeys [data-control=doors]","v_toggle_all_doors");
        await Toggle(".gKeys [data-control=locks]","v_toggle_all_doorlocks");
        await Toggle(".gKeys [data-control=shieldGen]","v_power_toggle_shields");
        await Toggle(".gKeys [data-control=lights]","v_lights");
        await Assert("data.shields==null && data.doors==null && !lockCheck && document.querySelector('.gKeys [data-control=locks] b').textContent==='Toggle'","Ursa command acknowledgements never imply status");
        Game.RemoteTurret=true;
        await Assert("data.context==='weapons' && !document.querySelector('.gKeys [data-control]')","ground commands disarm on remote turret entry");
        Game.RemoteTurret=Game.DoorsOpen=Game.DoorsUnlocked=false;
        Game.RoverStation=null;
        await Js("selectPage(config.pages.find(p=>p.id==='flight'))");
        await Assert("data.context==='flight' && document.querySelector('.vAux [data-control=doors]')","Flight door verification restored after rover");
        Game.AtcAvailable=true;
        await Js("send('inspect')");
        await Assert("document.querySelector('.vectorFlight .flight button[data-control=atc]')?.textContent==='Call ATC' && document.querySelector('.flight [data-control=ready]')","Vector shows Call ATC alongside Flight Ready");
        await Assert("service.summary()?.reminder>0","the landing counts as settled with a repair due");
        await Toggle(".flight [data-control=atc]","v_atc_request");
        await Assert("$('toast').textContent.includes('Before you go: Repair')","a live ATC call on the ground reminds about repairs");
        await Tap("#layout");
        await Assert("document.querySelector('.flight button[data-control=atc]')?.textContent==='Call ATC' && document.querySelector('.flight [data-control=ready]')","Grid shows Call ATC alongside Flight Ready");
        int beforeWheel=Game.Taps;
        await Tap(".vehicle .shipTap");
        await Tap("#shipWheel [data-group=landing]");
        await Assert("$('shipWheel').open&&document.querySelector('#shipWheel [data-group=landing]').getAttribute('aria-pressed')==='true'&&!document.querySelector('#shipWheel [data-group=emergency]')&&!document.querySelector('[data-wheel=v_toggle_docking_request]')","connected ship wheel shows only listed actions");
        if(Game.Taps!=beforeWheel)throw new Exception("Opening the wheel or a group sent an action");
        await Toggle("[data-wheel=atc]","v_atc_request");
        await Tap("#shipWheel [data-group=flight]");
        await Toggle("[data-wheel=lights]","v_lights");
        await Tap("#shipWheel [data-close]");
        await Assert("!$('shipWheel').open&&!$('wheelButton')","ship wheel closes and needs no header button");
        await Tap("#tapLock");
        await Assert("tapLock.on()&&$('tapLock').textContent.trim()==='Locked'&&document.body.classList.contains('tapLocked')&&!!document.querySelector('.flight button[data-control=atc]')","one tap locks the game buttons");
        int beforeLock=Game.Taps;
        await Tap(".flight [data-control=atc]");
        await Assert("$('toast').textContent.includes('Buttons are locked')","a locked button explains itself");
        await Tap(".vehicle .shipTap");
        await Assert("!$('shipWheel').open","the ship wheel stays closed while locked");
        await Js("requestCommand('v_lights')");
        await Tap("#tapLock");
        await Assert("tapLock.on()","a short tap does not unlock");
        await Task.Delay(300);
        if(Game.Taps!=beforeLock)throw new Exception("A locked button sent an action");
        await Tap("#drawerButton");
        await Assert("!$('contractDrawer').hidden&&page.id==='flight'&&$('contractDrawer').getBoundingClientRect().right<=innerWidth&&$('drawerBody').textContent.trim().length>10&&!document.querySelector('dialog[open]')","contracts open beside Flight, also while locked");
        await Js("selectPage(config.pages.find(p=>p.id==='contracts'))");
        await Assert("$('contractDrawer').hidden&&$('drawerButton').hidden","the Contracts screen needs no drawer");
        await Js("selectPage(config.pages.find(p=>p.id==='flight'))");
        await Assert("!$('contractDrawer').hidden","the drawer comes back on the next screen");
        await Tap("#drawerClose");
        await Assert("$('contractDrawer').hidden&&$('drawerButton').getAttribute('aria-expanded')==='false'","contracts drawer closes");
        web.Reload();
        await Assert("mode==='Live'&&actions.length&&tapLock.on()&&!$('tapLock').hidden","the lock survives a restart");
        var padlock=await web.ExecuteScriptAsync("(()=>{const {x,y,width,height}=$('tapLock').getBoundingClientRect();return {x:x+width/2,y:y+height/2}})()");
        await web.CallDevToolsProtocolMethodAsync("Input.dispatchTouchEvent","{\"type\":\"touchStart\",\"touchPoints\":["+padlock+"]}");
        await Task.Delay(950);
        await web.CallDevToolsProtocolMethodAsync("Input.dispatchTouchEvent","{\"type\":\"touchEnd\",\"touchPoints\":[]}");
        await Task.Delay(200);
        await Assert("!tapLock.on()&&!document.body.classList.contains('tapLocked')","holding the padlock unlocks and lifting does not lock again");
        await Js("selectPage(config.pages.find(p=>p.id==='flight'))");
        await Toggle("[data-control=lights]","v_lights");
        await Js("window.keptActions=actions;actions=[];refresh(true)");
        await Tap(".vehicle .shipTap");
        await Assert("!$('shipWheel').open&&$('toast').textContent.includes('Game buttons are off')","tapping the ship explains read-only mode");
        await Js("actions=keptActions;refresh(true)");
        await Js("editing=true;render()");
        await Assert("!document.querySelector('.shipTap')","no ship wheel while editing");
        await Js("editing=false;selectPage(config.pages.find(p=>p.id==='flight'))");
        await Toggle(".flight [data-control=atc]","v_atc_request");
        await Tap("#layout");
        await Js("selectPage(config.pages.find(p=>p.id==='mfd'));chooseInstrument(page.items[0]);$('instruments').children[mfdPages.indexOf('landing')].click()");
        await Assert("document.querySelector('.landingPhase')?.textContent==='Landed'&&!document.querySelector('.landingKeys [data-control=gear]')&&!document.querySelector('.landingKeys [data-control=vtol]')","Landing MFD prevents gear retraction when landed and hides unavailable VTOL action");
        await Toggle(".landingKeys [data-control=atc]","v_atc_request");
        await Toggle(".landingKeys [data-control=lights]","v_lights");
        Game.Maneuver=3;
        await Assert("document.querySelector('.landingPhase')?.textContent==='Gear up'&&document.querySelector('.landingKeys [data-control=gear]')&&document.querySelector('.landingPanel').innerText.includes('42')&&document.querySelector('.landingPanel').innerText.includes('-6.5')","descending below 100 m with gear up gives a visual warning");
        using(var sample=File.Create(Path.Combine(AppContext.BaseDirectory,"landing.png")))
            await web.CapturePreviewAsync(CoreWebView2CapturePreviewImageFormat.Png,sample);
        Game.Maneuver=2;
        await Assert("document.querySelector('.landingPhase')?.textContent==='Climbing'&&document.querySelector('.landingHeight b').textContent==='—'&&!document.querySelector('.landingScale i')","missing radar clears landing scale");
        Game.Maneuver=0;
        await Assert("document.querySelector('.landingPhase')?.textContent==='Landed'","landing clears approach warning");
        await Js("chooseInstrument(page.items[0]);$('instruments').children[mfdPages.indexOf('gunnery')].click();selectPage(config.pages.find(p=>p.id==='flight'))");
        Game.AtcAvailable=false;
        Game.DoorActions=false;
        Game.LaunchActions=false;
        const string plus="v_engineering_assignment_weapons_increase";
        await Js("$('connect').click();$('controls').checked=true;$('usePowerKeys').checked=true;$('"+plus+"').value='H';$('live').click()");
        await Assert("$('settings').open && $('linkInfo').textContent.includes('unique')","power keys cannot conflict with countermeasure bindings");
        await Js("""
            for(const id of powerAssignments.keys()){
              if(id!=='v_engineering_assignment_weapons_increase'&&$(id).value){$(id).value='';$(id).onchange()}
            }
            """);
        await Js("$('useKeys').checked=false;$('"+plus+"').value='F5';$('"+plus+"').onchange();$('live').click()");
        await Assert("mode==='Live' && data.powerSeat && !counterKeys.decoy && fallbackKey('"+plus+"')==='F5'","separate power key opt-in");
        await Js("selectPage(config.pages.find(p=>p.id==='mfd'))");
        await Assert("document.querySelectorAll('.powerBank [data-power]:enabled').length===1 && document.querySelector('.powerBank [data-power]:enabled small').textContent==='F5'","only assigned priority key is enabled");
        await Assert("[...document.querySelectorAll('.powerBank button')].every(b=>b.scrollWidth<=b.clientWidth+1&&b.scrollHeight<=b.clientHeight+1)","live MFD labels fit with a key assigned");
        int beforePower=Game.Taps;
        await Tap(".powerBank [data-power="+plus+"]");
        await Assert("$('toast').textContent==='Test key F5'","one isolated priority key without a game command");
        Game.Menu=true;
        await Assert("!data.powerSeat && !document.querySelector('.powerBank [data-power]:enabled')","game menu disables assignments");
        await Js("send('tap',{name:'"+plus+"'})");
        await Assert("$('toast').textContent.includes('power telemetry')","native check blocks stale power requests");
        if(Game.Taps!=beforePower)throw new Exception("Power keyboard path triggered an SDK action");
        Game.Menu=false;
        Game.PowerActions=true;
        await Js("send('inspect')");
        await Assert("data.powerSeat && !fallbackKey('"+plus+"') && document.querySelectorAll('.powerBank [data-power]:enabled').length===10","SDK power assignments take priority over keys");
        await Panel("MFD","document.querySelectorAll('.powerBank [data-power]:enabled').length===10");
        foreach(var action in Game.AllocationActions)await Toggle(".powerBank [data-power="+action+"]",action);
        await Toggle(".powerBank [data-control=weapons]","v_power_set_weapons_on");
        Game.RejectPriority=true;
        await Tap(".powerBank [data-power="+plus+"]");
        await Assert("$('toast').textContent.includes('Filtered') && data.weapons==='Off'","rejected assignment keeps telemetry and never retries through a key");
        if(Game.Taps!=beforePower+12)throw new Exception("Power action count mismatch");
        Game.RejectPriority=false;
        var beforeDetached=Game.Streams;
        await mfd.ExecuteScriptAsync("document.querySelector('.powerBank').closest('.mfd').querySelector(':scope > button').dispatchEvent(new MouseEvent('contextmenu',{bubbles:true,cancelable:true}))");
        var livePower=await Panel("Power management","pinned==='instrument:systems'&&mode==='Live'&&data.powerSeat&&document.querySelectorAll('[data-power]:enabled').length===10");
        await Js("openInstrument('systems')");
        await Task.Delay(200);
        if(app.Windows.Count!=4||Game.Streams!=beforeDetached)throw new Exception("Duplicate instrument or stream");
        await CheckFocus(app.Windows.OfType<Cockpit>().Single(w=>w.Title.EndsWith("   /   Power management")),true,"detached power tap protection");
        await Tap(".powerBank [data-power="+plus+"]",livePower);
        await Assert("$('toast').textContent.includes('"+plus+" • Ok')","shared power tap from detached instrument");
        if(Game.Taps!=beforePower+13||Game.LastAction!=plus)throw new Exception("Detached power command count");
        await livePower.ExecuteScriptAsync("send('close')");
        Game.PowerActions=false;
        Game.SuitActions=true;
        Game.OnFoot=true;
        await Js("$('connect').click();$('controls').checked=true;$('logOpt').checked=true;$('live').click()");
        await Assert("mode==='Live' && data.suitReady && actions.includes('emote_wave') && data.journal?.equipment?.length===1 && !$('journalButton').hidden","log opt-in with simulated identity");
        await Js("selectPage(config.pages.find(p=>p.id==='foot'))");
        await Tap("#journalButton");
        await Assert("$('journalRows').textContent.includes('test helmet') && !JSON.stringify(data).includes('TestPilot')","only equipment summary enters WebView");
        await Tap("[data-book=flights]");
        await Assert("$('journalRows').textContent.includes('Test Ship')","ship event viewer");
        await Tap("#journalView [data-close]");
        await Toggle("[data-suit=toggle_flashlight]","toggle_flashlight");
        await Toggle("[data-suit=visor_wipe]","visor_wipe");
        await Tap("[data-suit=emotes]");
        await Assert("$('gestures').open && document.querySelectorAll('[data-emote]').length===1","only game-listed emotes");
        await Toggle("[data-emote=emote_wave]","emote_wave");
        await Tap("[data-suit=emotes]");
        Game.Menu=true;
        await Assert("!$('gestures').open && !document.querySelector('[data-suit]:enabled')","menu closes emote wheel");
        var suitTaps=Game.Taps;
        await Js("send('tap',{name:'emote_wave',suit:true})");
        await Task.Delay(250);
        if(Game.Taps!=suitTaps)throw new Exception("Stale suit request sent");
        Game.Menu=Game.OnFoot=Game.SuitActions=false;
        await Js("$('connect').click();$('logOpt').checked=false;$('live').click()");
        await Assert("mode==='Live' && !data.journal && $('journalButton').hidden && !$('journalRows').children.length && data.powerSeat","log opt-out clears summaries");
        await Js("selectPage(config.pages.find(p=>p.id==='controls'))");
        int beforeLayout=Game.Taps;
        await Tap("#controlProfile");
        await Assert("$('deckDialog').open&&$('deckName').textContent==='Crusader C1 Spirit'","profile uses the reported ship name");
        await Js("$('deckSwitch').click();$('edit').click();editor(decks.items().at(-1));$('label').value='C1 custom';$('apply').click();$('edit').click()");
        await Assert("decks.items().at(-1).label==='C1 custom'&&page.items.at(-1).label!=='C1 custom'&&readLayout().shipControls[0].items.at(-1).label==='C1 custom'","ship profile editing preserves shared controls");
        await Js("popTab(page)");
        var controlsPanel=await Panel("Controls","decks.items().at(-1).label==='C1 custom' && $('controlProfile').hidden");
        Game.ShipName="Crusader A1 Spirit";
        await Assert("data.ship==='Crusader A1 Spirit'&&decks.items()===page.items&&$('controlProfile').textContent==='Shared layout'","variant without a profile uses shared controls");
        await Panel("Controls","data.ship==='Crusader A1 Spirit' && decks.items()===page.items");
        await controlsPanel.ExecuteScriptAsync("send('close')");
        Game.ShipName="Crusader C1 Spirit";
        await Assert("decks.items().at(-1).label==='C1 custom'","automatic profile switch on return");
        await Js("$('controlProfile').click();$('deckSwitch').click()");
        await Assert("decks.items()===page.items&&!config.shipControls[0].enabled&&config.shipControls[0].items.at(-1).label==='C1 custom'","switch back without deleting ship profile");
        if(Game.Taps!=beforeLayout)throw new Exception("Layout sent a command");
        await Js("config.flightKeys=['ping','starmap'];selectPage(config.pages.find(p=>p.id==='flight'))");
        await Assert("document.querySelector('.flight .vKeys [data-control=ping]')&&!document.querySelector('[data-control=starmap]')","chosen controls still need a game-listed action");
        Game.PingTap=true;
        await Tap(".flight .vKeys [data-control=ping]");
        await Assert("$('toast').textContent.includes('v_invoke_ping • Ok')","radar ping from the Flight deck");
        if(Game.Taps!=beforeLayout+1||Game.LastAction!="v_invoke_ping")throw new Exception("Flight control command count");
        Game.PingTap=false;
        await Js("delete config.flightKeys;save();selectPage(config.pages.find(p=>p.id==='controls'))");
        if(await Js("JSON.stringify(localStorage).includes("+JsonSerializer.Serialize(Game.Pass)+")")!="false")throw new Exception("Storage failure");
        await Js("$('connect').click();$('demo').click()");
        await Assert("mode==='Demo' && document.querySelector('.command-panel:last-child .action').disabled","disconnect disarms controls");
        await Panel("MFD","mode==='Demo' && !counterKeys.decoy && pinned==='mfd'");
        await social.ExecuteScriptAsync("send('close')");
        await mfd.ExecuteScriptAsync("send('close')");
        await Task.Delay(300);
        if(app.Windows.Count!=1)throw new Exception("Panel close failed");
        await Js("settingsView.open('set-screens');$('newTab').click();$('settings').close();$('tabs').lastElementChild.click();$('grid').firstElementChild.click();$('newPanel').click();$('kind').value='custom';$('kind').onchange();selectors[1].select.value='food';$('apply').click();$('edit').click()");
        await Assert("document.querySelector('.custom').innerText.toUpperCase().includes('NUTRITION') && page.items[0].readings.length===4","new tab and custom readings");
        await Js("$('tabs').firstElementChild.click();$('edit').click()");
        await Tap(".altitude");
        await Js("$('w').value=2;preview();$('apply').click()");
        await web.CallDevToolsProtocolMethodAsync("Input.dispatchTouchEvent","{\"type\":\"touchStart\",\"touchPoints\":[{\"x\":1350,\"y\":160}]}");
        await web.CallDevToolsProtocolMethodAsync("Input.dispatchTouchEvent","{\"type\":\"touchMove\",\"touchPoints\":[{\"x\":1350,\"y\":300}]}");
        await web.CallDevToolsProtocolMethodAsync("Input.dispatchTouchEvent","{\"type\":\"touchEnd\",\"touchPoints\":[]}");
        await Assert("page.items[2].y===2 && page.items[4].y===1","touch swap");
        await Assert("JSON.parse(localStorage.getItem(key)).pages.find(p=>p.id==='mfd').items[0].display==='gunnery' && JSON.parse(localStorage.getItem(bookKey)).recipes[0].done[0]==='Gold'","MFD and local planner persistence");
        var priorTaps=Game.Taps;
        await Assert("rememberedButtons && $('controls').checked && !$('rememberButtons')","one game buttons checkbox persists the choice");
        web.Reload();await Task.Delay(500);
        await Assert("mode==='Live' && rememberedButtons && actions.includes('v_lights') && !counterKeys.decoy && !counterKeys.noise && !$('phrase').value && counterKeys.power?.['"+plus+"']==='F5'","restore SDK and power keys while respecting countermeasure opt-out");
        await Assert("!config.shipControls[0].enabled&&config.shipControls[0].items.at(-1).label==='C1 custom'","profile preference and edits survive reload");
        if(Game.Taps!=priorTaps)throw new Exception("Reconnect triggered an action");
        await Js("$('connect').click()");
        await Assert("$('controls').checked && !$('useKeys').checked","countermeasure opt-out persists");
        await Assert("$('usePowerKeys').checked && Object.keys(counterKeys.power).length===1 && $('"+plus+"').value==='F5'","power setting and choices persist independently");
        await Assert("[...powerAssignments.keys()].filter(id=>$(id).value).length===1&&$('v_engineering_assignment_reset').value===''","intentionally blank power keys remain blank on reload");
        await Js("$('controls').click();$('live').click()");
        await Assert("mode==='Live' && !rememberedButtons && !actions.length","opt out of remembered commands");
        web.Reload();await Task.Delay(500);
        await Assert("mode==='Live' && !rememberedButtons && !actions.length&&!counterKeys.decoy&&!counterKeys.power","read only after opt-out and restart");
        await Js("$('connect').click()");
        await Assert("!$('controls').checked","game buttons stay unchecked after opting out");
        await Js("$('controls').click();$('live').click()");
        await Assert("mode==='Live' && rememberedButtons && actions.includes('v_lights')","one checkbox enables and remembers commands on an existing link");
        web.Reload();await Task.Delay(500);
        await Assert("mode==='Live' && $('controls').checked && actions.includes('v_lights') && !counterKeys.decoy && !counterKeys.noise","one checkbox stays on after another restart");
        if(Game.Taps!=priorTaps)throw new Exception("Saving command preferences triggered an action");
        await Js("settingsView.open('set-devices')");
        await Assert("!$('set-devices').hidden&&!$('deviceOn').checked&&$('devicePair').hidden","phone and tablet window opens switched off");
        await Tap("#deviceOn");
        await Assert("!$('devicePair').hidden&&!!$('deviceCode').querySelector('svg')&&/^[A-Z2-9]{8}$/.test($('deviceTyped').textContent)","switching on shows the scan code");
        using(var phone=DeviceChecks.Browser()){
            var url=JsonSerializer.Deserialize<string>(await Js("$('deviceAddress').textContent"))!;
            var cookie=await DeviceChecks.Pair(phone,url,JsonSerializer.Deserialize<string>(await Js("$('deviceTyped').textContent"))!);
            using var answer=await phone.SendAsync(DeviceChecks.Ask(System.Net.Http.HttpMethod.Get,url+"/events",cookie),System.Net.Http.HttpCompletionOption.ResponseHeadersRead);
            using var feed=new StreamReader(await answer.Content.ReadAsStreamAsync());
            var frame=await DeviceChecks.Hear(feed,"\"type\":\"frame\"");
            DeviceChecks.Verify(frame?.Contains("Crusader C1 Spirit")==true&&!frame.Contains(Game.Pass)&&!frame.Contains("TestPilot"),"gets live readings without the passphrase or player name");
            await Assert("$('deviceList').textContent.includes('iPhone · Connected')","connected phone is listed");
            async Task<System.Net.HttpStatusCode> Press(string name){
                using var press=DeviceChecks.Ask(System.Net.Http.HttpMethod.Post,url+"/tap",cookie,origin:url);
                press.Content=new System.Net.Http.StringContent(JsonSerializer.Serialize(new{connection=int.Parse(await Js("connection")),name,hold=0,suit=false}),System.Text.Encoding.UTF8,"application/json");
                using var done=await phone.SendAsync(press);return done.StatusCode;
            }
            await Js("$('toast').textContent=''");
            DeviceChecks.Verify(await Press("v_not_listed")==System.Net.HttpStatusCode.NoContent,"sends a press to the PC for checking");
            await Task.Delay(300);
            if(Game.Taps!=priorTaps)throw new Exception("A phone ran an action the game does not list");
            await Press("v_lights");
            DeviceChecks.Verify(await DeviceChecks.Hear(feed,"v_lights \\u2022 Ok") is not null,"hears the answer to its press");
            if(Game.Taps!=priorTaps+1||Game.LastAction!="v_lights"||Game.Hold!=null)throw new Exception("A phone press did not run exactly once");
            Console.WriteLine("PASS a phone press runs one listed action once");
            await Js("$('deviceList').querySelector('button').click()");
            await Assert("!$('deviceList').childElementCount&&!$('deviceEmpty').hidden","removed phone leaves the list");
            DeviceChecks.Verify(await DeviceChecks.Hear(feed,"never sent") is null,"loses the feed when removed on the PC");
        }
        await Tap("#deviceOn");
        await Assert("!$('deviceOn').checked&&$('devicePair').hidden","switching off hides the scan code");
        await Js("$('settings').close()");
        if(Game.Taps!=priorTaps+1)throw new Exception("A phone sent an extra command");
        Game.Reject=true;
        web.Reload();await Task.Delay(500);
        await Assert("mode==='Offline' && message.includes('rejected') && !retryTimer","changed passphrase stops automatic retries");
        Game.Reject=false;
    }
}
