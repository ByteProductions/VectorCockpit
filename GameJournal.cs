using System.Globalization;
using System.IO;
using System.Text;
using System.Text.RegularExpressions;

namespace VectorCockpit;

// Optional local history. No log text, player handles or entity IDs leave this reader.
internal sealed class GameJournal(string path)
{
    internal static string LivePath => Path.Combine(Environment.GetFolderPath(Environment.SpecialFolder.ProgramFiles),
        "Roberts Space Industries","StarCitizen","LIVE","Game.log");
    internal record Entry(string time,string label,string value);
    internal record Snapshot(string status,Entry[] equipment,Entry[] flights,Entry[] injuries);
    static readonly Snapshot Waiting=new("Waiting for local player",[],[],[]);
    readonly Dictionary<string,(string id,Entry item)> slots=new();
    readonly List<Entry> flights=[], injuries=[];
    static readonly Dictionary<string,string> Ports=new(StringComparer.OrdinalIgnoreCase){
        ["Armor_Helmet"]="Helmet",["Armor_Undersuit"]="Undersuit",["Armor_Torso"]="Torso",
        ["wep_sidearm"]="Sidearm",["wep_stocked_1"]="Rack 1",["wep_stocked_2"]="Rack 2",
        ["wep_stocked_3"]="Rack 3",["wep_melee"]="Melee",["utility_attach_1"]="Utility",
        ["weapon_attach_hand_right"]="Right hand",["weapon_attach_hand_left"]="Left hand"
    };
    static Regex Pattern(string pattern)=>new(pattern,RegexOptions.CultureInvariant|RegexOptions.IgnoreCase,TimeSpan.FromMilliseconds(50));
    static readonly Regex Login=Pattern(@"\bhandle\[([a-z0-9_-]{1,64})\]");
    static readonly Regex Current=Pattern(@" - name ([a-z0-9_-]{1,64}) - state STATE_CURRENT\b");
    static readonly Regex Attach=Pattern(@"^<AttachmentReceived> Player\[([a-z0-9_-]+)\] Attachment\[[^,\]]+, ([a-z0-9_]{1,100}), (\d+)\] Status\[(local|persistent)\] Port\[(\w+)\]");
    static readonly Regex Store=Pattern(@"^<StoreItem> Request\[\d+\] store '[^']+' \[(\d+)\] by '([^']+)'");
    static readonly Regex Release=Pattern(@"^<Vehicle Control Flow> CVehicleMovementBase::ClearDriver: Local client node \[[^\]]*\] releasing control token for '([a-z0-9_]{1,90})_\d+'");
    static readonly Regex Nav=Pattern(@"\| ([a-z0-9_]{1,90}_\d+)\[\d+\]\|CSCItemNavigation::\w+\|");
    static readonly Regex Fuel=Pattern(@"Successfully calculated route to \S+ fuel estimate (\d+(?:\.\d+)?)");
    static readonly Regex Injury=Pattern(@"Added notification ""[a-z]+ Injury Detected - (Left Arm|Right Arm|Left Leg|Right Leg|Torso|Chest|Head) - Tier ([123])\b");
    string? login,route,lastReader,abort;
    long offset,created;
    string tail="";
    bool skipLong;
    string? requested;
    Task<Snapshot>? work;
    Snapshot latest=Waiting;
    long nextRead;

    // Called from the UI thread, with at most one background read in flight.
    internal Snapshot Poll(string? player)
    {
        if (requested!=player) { requested=player; latest=Waiting; nextRead=0; }
        if (work is { IsCompleted:false }) return latest;
        if (work!=null){
            if(nextRead!=0)latest=work.Result;
            work=null;
        }
        if(!string.IsNullOrEmpty(player)&&Environment.TickCount64>=nextRead){
            nextRead=Environment.TickCount64+750;
            work=Task.Run(()=>Read(player));
        }
        return latest;
    }

    void ClearSession(){
        slots.Clear();flights.Clear();injuries.Clear();route=null;login=null;abort=null;
    }
    void Rewind(){
        ClearSession();offset=0;tail="";skipLong=false;
    }
    internal Snapshot Read(string player)
    {
        try {
            using var file=new FileStream(path,FileMode.Open,FileAccess.Read,FileShare.ReadWrite|FileShare.Delete);
            var stamp=File.GetCreationTimeUtc(path).Ticks;
            if(stamp!=created||file.Length<offset||player!=lastReader){Rewind();created=stamp;lastReader=player;}
            if(offset!=0&&file.Length==offset)return Report(player);
            file.Position=offset;
            using var reader=new StreamReader(file,Encoding.UTF8,false,16384);
            char[] buffer=new char[16384];
            int count;
            while((count=reader.Read(buffer))>0){
                var lines=(tail+new string(buffer,0,count)).Split('\n');
                for(int i=0;i<lines.Length-1;i++){
                    if(!skipLong && lines[i].Length<=4096)Parse(lines[i],player);
                    skipLong=false;
                }
                tail=lines[^1];
                if(tail.Length>4096||skipLong){tail="";skipLong=true;}
            }
            offset=file.Position;
            return Report(player);
        }
        catch(Exception e) when(e is IOException or UnauthorizedAccessException or RegexMatchTimeoutException){
            Rewind();
            return new("Log unavailable",[],[],[]);
        }
    }

    Snapshot Report(string player)=>Same(login,player)
        ? new("Local log",slots.Values.Select(s=>s.item).ToArray(),flights.ToArray(),injuries.ToArray()) : Waiting;
    static bool Same(string? a,string b)=>!string.IsNullOrEmpty(b)&&string.Equals(a,b,StringComparison.OrdinalIgnoreCase);
    static void Add(List<Entry> dest,Entry item){
        dest.Insert(0,item);
        if(dest.Count>12)dest.RemoveAt(12);
    }
    static string Name(string token)=>token.Replace('_',' ');
    void Remove(string id){
        foreach(var key in slots.Where(s=>s.Value.id==id).Select(s=>s.Key).ToArray())slots.Remove(key);
    }
    void Parse(string line,string player)
    {
        if(!line.StartsWith('<') || line.Length<34)return;
        int prefix=line.IndexOf("> [Notice] <",StringComparison.Ordinal);
        if(prefix is <19 or >32)return;
        string text=line[(prefix+11)..];
        if(text.StartsWith("<CLoginSession>",StringComparison.Ordinal)){
            ClearSession();
            if(Login.Match(text) is {Success:true} match && Same(match.Groups[1].Value,player))login=player;
            return;
        }
        if(text.StartsWith("<AccountLoginCharacterStatus_Character>",StringComparison.Ordinal) && Current.Match(text) is {Success:true} current){
            ClearSession();
            if(Same(current.Groups[1].Value,player))login=player;
            return;
        }
        if(!Same(login,player))return;
        if(!DateTimeOffset.TryParse(line.AsSpan(1,prefix-1),CultureInfo.InvariantCulture,DateTimeStyles.AssumeUniversal,out var at))return;
        string time=at.LocalDateTime.ToString("HH:mm:ss");
        if(Attach.Match(text) is {Success:true} a && Same(a.Groups[1].Value,player) &&
           Ports.TryGetValue(a.Groups[5].Value,out string? slot)){
            var type=a.Groups[2].Value;
            if(Same(type,"Default")){slots.Remove(slot);return;}
            var id=a.Groups[3].Value;
            Remove(id);
            slots[slot]=(id,new(time,slot,Name(type)));
        }
        else if(Store.Match(text) is {Success:true} stored && Same(stored.Groups[2].Value,player))
            Remove(stored.Groups[1].Value);
        else if(Release.Match(text) is {Success:true} release){
            route=null;
            Add(flights,new(time,"Left controls",Name(release.Groups[1].Value)));
        }
        else if(text.StartsWith("<Player Selected Quantum Target - Local>",StringComparison.Ordinal) && Nav.Match(text) is {Success:true} selected){
            route=selected.Groups[1].Value;
            Add(flights,new(time,"Route selected",Name(route[..route.LastIndexOf('_')])));
        }
        else if(route!=null && text.StartsWith("<Calculate Route>",StringComparison.Ordinal) &&
            Nav.Match(text).Groups[1].Value==route && Fuel.Match(text) is {Success:true} fuel &&
            double.TryParse(fuel.Groups[1].Value,NumberStyles.AllowDecimalPoint,CultureInfo.InvariantCulture,out var estimate)){
            Add(flights,new(time,"Fuel estimate (raw)",estimate.ToString("0.###",CultureInfo.InvariantCulture)));
        }
        else if(route!=null && text.StartsWith("<Quantum Drive Arrived - Arrived at Final Destination>",StringComparison.Ordinal) &&
            Nav.Match(text).Groups[1].Value==route){
            Add(flights,new(time,"Quantum arrival",Name(route[..route.LastIndexOf('_')])));
            route=null;
        }
        // The drive reports why it stopped, then the exit reason. That second field can describe an earlier jump, so it only counts alone.
        else if(text.StartsWith("<QT Abort Reason ",StringComparison.Ordinal))abort=text;
        else if(text.StartsWith("<QT Replica Abort In Flight>",StringComparison.Ordinal)){
            var why=abort?.StartsWith("<QT Abort Reason Engage Toggle>",StringComparison.Ordinal)==true?"Cancelled":
                abort?.StartsWith("<QT Abort Reason Spool Changed>",StringComparison.Ordinal)==true?"Drive shut down":
                text.Contains("LastExitReason: Interdiction",StringComparison.Ordinal)?"Possible interdiction":"Unknown reason";
            Add(flights,new(time,"Jump cut short",why));
            abort=null;
        }
        else if(text.Contains("Injury Detected",StringComparison.Ordinal) && Injury.Match(text) is {Success:true} injury)
            Add(injuries,new(time,injury.Groups[1].Value,"Tier "+injury.Groups[2].Value));
    }
}
