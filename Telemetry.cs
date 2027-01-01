using System.Net.Http;
using Grpc.Core;
using Grpc.Net.Client;
using Sc.Game.Telemetry.V1;

namespace VectorCockpit;

public sealed class Telemetry : IDisposable
{
    private readonly GrpcChannel channel;
    private readonly GameTelemetryService.GameTelemetryServiceClient client;
    private readonly Metadata auth;
    private readonly CancellationTokenSource stop = new();
    private readonly Action<object> send;
    private HashSet<string> allowed = [];
    private HashSet<string> holdable = [];
    private bool controlsEnabled, loading;
    private TelemetryStreamResponse? latest;
    private long lastFrame;
    private (string Ship,string Seat)? fuelSource;
    private double? lastHydrogen,lastQuantum;
    private uint? revision;
    private ContractDetails? contract;
    private readonly Queue<object> events = new();
    private bool busy;
    public event Action? Connected;
    public event Action<int,int>? CatalogRead;
    public object? LastCatalog { get; private set; }
    internal GameJournal? Journal { get; init; }
    internal CounterKeys Keys { get; set; } = CounterKeys.Off;
    internal Func<string,string> KeyTap { get; set; } = CounterKeys.Tap;
    internal StarMapCover? Map { get; init; }
    private bool catalogReady;

    public Telemetry(string passphrase, Action<object> send, int port = 2942)
    {
        this.send = send;
        auth = new Metadata { { "authorization", "Bearer " + passphrase } };
        channel = GrpcChannel.ForAddress($"http://127.0.0.1:{port}", new GrpcChannelOptions
        {
            HttpHandler = new SocketsHttpHandler { UseProxy = false, AllowAutoRedirect = false }
        });
        client = new(channel);
    }

    public async Task RunAsync(bool controls)
    {
        controlsEnabled = controls;
        var token = stop.Token;
        try
        {
            using var stream = client.TelemetryStream(new(), auth, cancellationToken: token);
            var reader = stream.ResponseStream;
            while (await reader.MoveNext(token).WaitAsync(TimeSpan.FromSeconds(5), token))
            {
                // Capture delta-only fields before limiting the display update rate.
                var tracked = reader.Current.Actor?.State?.TrackedContract;
                if (tracked?.Revision != revision) contract = null;
                revision = tracked?.Revision;
                if (tracked?.Details != null) contract = tracked.Details;
                if (reader.Current.Events is { } changes)
                    foreach (var item in changes.Events)
                    {
                        if(item.Type is GameEvent.Types.GameEventType.ActorEnterSeat or GameEvent.Types.GameEventType.ActorLeaveSeat)
                            fuelSource=null;
                        events.Enqueue(new { time = DateTime.Now.ToString("HH:mm:ss"), name = item.Type.ToString(),
                            ship = item.Type==GameEvent.Types.GameEventType.ActorEnterSeat ? reader.Current.Vehicle?.State?.Name : null });
                        if (events.Count > 30) events.Dequeue();
                    }
                long now = Environment.TickCount64;
                if (lastFrame != 0 && now - lastFrame < 90) continue;
                bool first = lastFrame == 0;
                if(now-lastFrame>1000)fuelSource=null;
                lastFrame = now;
                latest = reader.Current;
                if (first) Connected?.Invoke();
                send(new { type = "frame", data = Project(reader.Current) });
                if (first && controls) _ = LoadControlsAsync(token);
            }
            Fail("Stream ended. Reconnect when ready.");
        }
        catch (RpcException e) when (e.StatusCode == StatusCode.Unauthenticated)
        { Fail("Passphrase rejected. Copy it again from the game.", false); }
        catch (TimeoutException) { Fail("No fresh frames for 5 seconds. Reconnect."); }
        catch (Exception e) when (e is RpcException or OperationCanceledException or ObjectDisposedException)
        { Fail("Connection lost. Check Game Telemetry and port 2942."); }
    }

    void Fail(string message, bool retry = true)
    {
        if (stop.IsCancellationRequested) return;
        stop.Cancel();
        allowed.Clear();
        send(new { type = "offline", message, retry });
    }

    public async Task InspectAsync()
    {
        if (latest == null || stop.IsCancellationRequested) return;
        send(new { type="points", points=TelemetryInventory.Describe(latest).ToArray() });
        await LoadControlsAsync(stop.Token);
    }

    async Task LoadControlsAsync(CancellationToken token)
    {
        if(loading)return;
        loading=true;
        try
        {
            var response = await client.ListTriggerableActionsAsync(new(), auth, DateTime.UtcNow.AddSeconds(3), token);
            if (token.IsCancellationRequested) return;
            var catalog=response.Actions.Where(a=>a.ActionName.Length>0).DistinctBy(a=>a.ActionName)
                .OrderBy(a=>a.ActionName).Select(a=>new { name=a.ActionName, category=a.Category, holdable=a.Holdable }).ToArray();
            if(controlsEnabled)allowed=catalog.Select(a=>a.name).ToHashSet();
            holdable=catalog.Where(a=>a.holdable).Select(a=>a.name).ToHashSet();
            CatalogRead?.Invoke(catalog.Length,catalog.Count(a=>a.name.Contains("countermeasure",StringComparison.OrdinalIgnoreCase)
                || a.name.Contains("decoy",StringComparison.OrdinalIgnoreCase) || a.name.Contains("noise",StringComparison.OrdinalIgnoreCase)));
            catalogReady=true;
            send(LastCatalog=new { type = "actions", actions = allowed.Order().ToArray(), catalog,
                keys=controlsEnabled?new {decoy=Keys.Decoy,noise=Keys.Noise,power=Keys.Power}:null });
        }
        catch (Exception e) when (e is RpcException or OperationCanceledException or ObjectDisposedException)
        {
            if (token.IsCancellationRequested)return;
            allowed.Clear();
            catalogReady=false;
            send(LastCatalog=new { type="actions", actions=Array.Empty<string>(), catalog=Array.Empty<object>(), failed=true });
        }
        finally { loading=false; }
    }

    static bool CanAssignPower(TelemetryStreamResponse? frame) =>
        frame?.Game is {State:GameState.InGame,MenuOpen:false} &&
        frame.Actor?.State?.Locomotion==ActorLocomotionState.Seated &&
        frame.Vehicle?.State is {Type:VehicleType.Spaceship,Power:not null};

    static bool SuitReady(TelemetryStreamResponse? frame) =>
        frame?.Game is {State:GameState.InGame,MenuOpen:false} &&
        frame.Actor?.State?.Locomotion is ActorLocomotionState.OnFoot or ActorLocomotionState.Eva;

    public async Task TriggerAsync(string name, uint hold=0, bool suit=false)
    {
        if (busy || stop.IsCancellationRequested || !controlsEnabled || !catalogReady || Environment.TickCount64 - lastFrame > 1000) return;
        if(suit && (hold!=0 || !SuitReady(latest) || !allowed.Contains(name) ||
            !(name is "toggle_flashlight" or "visor_wipe" || name.StartsWith("emote_",StringComparison.Ordinal))))return;
        bool allocation=CounterKeys.IsPowerAction(name);
        if(allocation && !CanAssignPower(latest)) {
            send(new {type="notice",message="Check ship seat, game menu and power telemetry."});
            return;
        }
        if (!allowed.Contains(name))
        {
            // A rejected SDK call must never cause a second attempt through the keyboard.
            if(hold!=0||Keys.Binding(name) is not {Length:>0} key)return;
            if(allocation){
                send(new {type="notice",message=KeyTap(key)});
                return;
            }
            var pod=name.Contains("_decoy_") ? Countermeasures.Types.CountermeasureType.Decoy : Countermeasures.Types.CountermeasureType.Noise;
            var safe=latest?.Game is {State:GameState.InGame,MenuOpen:false} &&
                latest.Actor?.State?.Locomotion==ActorLocomotionState.Seated &&
                latest.Vehicle?.State?.Type==VehicleType.Spaceship &&
                latest.Weapons?.Countermeasures.Any(c=>c.Type==pod&&c.Amount>0)==true;
            send(new {type="notice",message=safe?KeyTap(key):"Check seat, game menu and available countermeasures."});
            return;
        }
        if(hold>10000 || (hold>0 && !holdable.Contains(name)))return;
        busy = true;
        bool map=name=="v_starmap",taken=false;
        if(map)Map?.Ask();
        try
        {
            var request=new TriggerGameActionRequest { ActionName=name };
            if(hold>0)request.HoldMs=hold;
            var result = await client.TriggerGameActionAsync(request, auth,
                DateTime.UtcNow.AddSeconds(2), stop.Token);
            taken=result.Status==TriggerGameActionStatus.Ok;
            if (!stop.IsCancellationRequested) send(new { type = "notice", message = name + " • " + result.Status });
        }
        catch (Exception e) when (e is RpcException or OperationCanceledException or ObjectDisposedException)
        { if (!stop.IsCancellationRequested) send(new { type = "notice", message = "Action failed. Check Game Telemetry Actions." }); }
        finally { busy = false; if(map)Map?.Answer(taken); }
    }

    private static string? ScreenFor(ActorState? actor, VehicleState? vehicle, TurretFrame? turret)
    {
        // A ship can remain in the frame while the player walks around inside it.
        if (actor?.Locomotion is ActorLocomotionState.OnFoot or ActorLocomotionState.Eva) return "foot";
        if (actor?.OperatorMode == ActorOperatorMode.Mining) return "mining";
        if (actor?.CrewRole == ActorCrewRole.Gunner || actor?.OperatorMode == ActorOperatorMode.Turret || turret != null)
            return "weapons";
        return vehicle?.Type switch
        {
            VehicleType.Ground or VehicleType.Gravlev or VehicleType.Boat => "ground",
            VehicleType.Spaceship => "flight",
            _ => null
        };
    }

    private object Project(TelemetryStreamResponse frame)
    {
        var v = frame.Vehicle?.State;
        var p = v?.Power;
        var f = v?.Flight;
        var i = f?.Instruments;
        var q = v?.QuantumTravel;
        var a = frame.Actor?.Vitals;
        var env = frame.Actor?.Environment;
        var actor = frame.Actor?.State;
        var weapons = frame.Weapons;
        var debug = frame.Game?.Debug;
        var alarm = v?.Annunciators;
        var settings = f?.Settings;
        var mission = contract;
        // Out of radar range the game can send FLT_MAX, which is finite but not a distance.
        static double? Num(double? n) => n is double x && Math.Abs(x)<float.MaxValue ? x : null;
        static double? Ratio(float? n) => Num(n * 100);
        static double? GaugePct(Gauge? g) => g?.Max > 0 ? Ratio(g.Current / g.Max) : null;
        static string? State(bool? b) => b switch { true => "On", false => "Off", _ => null };
        // Shutdown can zero both instruments. Only Service may show a labeled previous reading.
        (string Ship,string Seat)? source = actor?.Locomotion==ActorLocomotionState.Seated &&
            v?.Type==VehicleType.Spaceship && v.Name.Length>0 ? (v.Name,actor.SeatName) : null;
        if(source==null || source!=fuelSource)lastHydrogen=lastQuantum=null;
        fuelSource=source;
        double? Fuel(float? level,ref double? previous)
        {
            if(level==0 && p?.Engines==false && v?.Type==VehicleType.Spaceship)return null;
            return previous=level is >=0 and <=1 ? Ratio(level) : null;
        }
        var hydrogen=Fuel(i?.HydrogenFuel,ref lastHydrogen);
        var quantum=Fuel(i?.HasQuantumFuel==true ? i.QuantumFuel : null,ref lastQuantum);
        // A compass needs a planet or moon. The game sends altitude only near one, but a heading everywhere.
        return new
        {
            ship = v?.Name, maker = v?.Manufacturer, mode = v?.MasterMode?.Mode.ToString(), modeReady = v?.MasterMode?.Spooled,
            powerSeat = CanAssignPower(frame),
            suitReady = SuitReady(frame),
            journal = Journal?.Poll(frame.Game?.State==GameState.InGame ? actor?.PlayerName : null),
            hull = Ratio(v?.HasHealth == true ? v.Health : null), shields = Ratio(v?.Shields?.Level),
            speed = Num(i?.Speed), altitude = i?.HasAltitude == true ? Num(i.Altitude) : null,
            radar = Num(i?.RadarAltitude), heading = v?.Type==VehicleType.Spaceship && i?.HasAltitude!=true ? null : Num(i?.Heading), climb = Num(i?.VerticalSpeedIndicator),
            gforce = Num(i?.GMeter?.Current), hydrogen, quantum,
            lastFuel = new { hydrogen=hydrogen==null ? lastHydrogen : null, quantum=quantum==null ? lastQuantum : null },
            boost = Ratio(i?.Boost?.Reserves), boosting=i?.Boost?.Engaged==true, boostLocked=i?.Boost?.Critical==true,
            thrust = Num(i?.Boost?.Output),
            gear = f?.State?.HasGear == true ? f.State.Gear.ToString() : null,
            vtol = f?.State?.HasVtol == true ? f.State.Vtol.ToString() : null,
            lights = State(v?.LightsEnabled), coupled = State(f?.Settings?.IfcsCoupled?.Active),
            engines = State(p?.Engines), weapons = State(p?.Weapons), cooling = State(p?.Coolers),
            power = State(p?.Powerplants), sensors = State(p?.Sensors), life = State(p?.LifeSupport),
            destination = q?.Destination?.DisplayName, eta = q?.HasEtaSeconds == true ? Num(q.EtaSeconds) : null,
            distance = q?.HasRemainingDistanceM == true ? Num(q.RemainingDistanceM / 1000) : null,
            health = GaugePct(a?.Health), oxygen = GaugePct(a?.Oxygen), water = GaugePct(a?.Thirst),
            food = GaugePct(a?.Hunger), pulse = Num(a?.HeartRate), temperature = Num(a?.BodyTemperature?.Current),
            gravity = Num(a?.Gravity), pressure = Num(a?.Pressure), outside = Num(env?.ExternalTemperature),
            air = env == null ? null : env.BreathableAtmosphere ? "Safe" : "Unsafe",
            location = actor?.Location?.Hierarchy.LastOrDefault()?.DisplayName,
            context = ScreenFor(actor, v, frame.Turret),
            vehicleType = v?.Type.ToString(), doors = v?.Doors?.OpenState.ToString(), locks = v?.Doors?.LockState.ToString(),
            landed = State(f?.State?.IsLanded), esp = State(settings?.IfcsEsp?.Active), cruise = State(settings?.IfcsCruiseMode?.Active),
            gsafe = State(settings?.IfcsGSafe?.Active), limiter = State(settings?.IfcsSpeedLimiter?.Active),
            faces = v?.Shields?.Faces.Select(x => Ratio(x)).ToArray(),
            alerts = alarm == null ? null : new[] { alarm.Pwr,alarm.Wpn,alarm.Thr,alarm.Shld,alarm.Cool,alarm.Qdrv,alarm.Radr,alarm.Prox,alarm.Hit,alarm.Misl },
            events, travel = q?.State.ToString(), spool = Ratio(q?.SpoolRatio), calibration = Ratio(q?.CalibrationRatio),
            places = actor?.Location?.Hierarchy.Select(n => n.DisplayName).ToArray(),
            jurisdiction = actor?.Location?.Jurisdiction?.DisplayName, armistice = State(actor?.Location?.ArmisticeZone),
            crime = actor?.CrimeStat, radiation = Num(env?.AmbientRadiationRate),
            stance = actor?.Locomotion.ToString(), role = actor?.CrewRole.ToString(), seat = actor?.SeatName,
            intoxication = a?.IntoxicationLevel, balance = actor?.UecBalance, density = Num(i?.AtmosphericDensity),
            gravGen = State(p?.GravityGenerators), shieldGen = State(p?.ShieldGenerators), emitters = State(p?.ShieldEmitters),
            proximity = State(settings?.IfcsProximityAssist?.Active), stability = State(settings?.IfcsStability?.Active),
            wind = State(settings?.IfcsWindCompensation?.Active), gravityComp = State(settings?.IfcsGravityCompensation?.Active),
            precision = State(weapons?.Settings?.PrecisionLines), lag = State(weapons?.Settings?.UseLagPips),
            singlePip = State(weapons?.Settings?.UseSinglePips), fadePips = State(weapons?.Settings?.UseFadingPips),
            magnified = State(weapons?.Settings?.MagnifiedUi), convergence = State(weapons?.Settings?.FallbackConvergenceDistance),
            hudLabels = State(settings?.AdvancedHudLabels), flightNight = State(settings?.FlightLightAmplification),
            advancedHud = v?.MasterMode?.Mode switch {
                VehicleMasterMode.Scm => State(settings?.AdvancedHudEnabledScm),
                VehicleMasterMode.Navigation => State(settings?.AdvancedHudEnabledNav),
                _ => null
            },
            contract = mission == null ? null : new {
                title = mission.Title, giver = mission.GiverName, objective = mission.CurrentObjective?.Text,
                done = mission.ObjectivesCompleted, total = mission.ObjectivesTotal,
                ends = mission.HasEndsAtUnixMs ? (long?)mission.EndsAtUnixMs : null
            },
            preset = weapons?.PresetName, gimbals = State(weapons?.Settings?.GimbalsLocked),
            stagger = State(weapons?.Settings?.StaggeredFire), night = State(frame.Turret?.LightAmplification),
            armament = weapons?.Weapons.Select(w => new { name=w.Name, ready=w.ReadyToFire, powered=w.IsPowered, selected=w.ContainedInPreset }).ToArray(),
            pods = weapons?.Countermeasures.Select(c => new { name=c.Type.ToString(), count=c.Amount }).ToArray(),
            fps = Num(debug?.Fps), frameMs = Num(debug?.FrameTimeMs), gpu = debug?.HasGpuMs == true ? Num(debug.GpuMs) : null,
            mainMs = Num(debug?.MainThreadMs), renderMs = Num(debug?.RenderThreadMs), vram = debug?.Vram?.UsedMb,
            budget = debug?.Vram?.BudgetMb, ping = Num(debug?.Network?.PingMs), loss = Num(debug?.Network?.PacketLossPercent),
            serverFps = Num(debug?.Server?.Fps), hitches = debug?.Server?.HitchCount, shard = debug?.HasShardName==true ? debug.ShardName : null, debugEnabled = debug != null
        };
    }

    public void Dispose()
    {
        stop.Cancel();
        channel.Dispose();
        stop.Dispose();
    }
}
