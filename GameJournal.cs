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
    internal record Contract(string title,string time,string state,int done,int total,string[] open,string? ended=null);
    internal record Snapshot(string status,Entry[] equipment,Entry[] flights,Entry[] injuries,Contract[] contracts);
    static readonly Snapshot Waiting=new("Waiting for local player",[],[],[],[]);
    sealed class Held(string title,string time)
    {
        internal string Title=title,Time=time,State="Active";
        internal string? Ended;
        internal readonly List<(string id,string text,bool done)> Steps=[];
    }
    // Mission IDs stay in this reader. They only match objectives and endings to a contract.
    readonly List<(string id,Held item)> held=[];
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
    static readonly Regex Point=Pattern(@"\bselected point ([^\s\]]{1,160})");
    static readonly Regex PointId=Pattern(@"\{[^}]*\}|\.socpak\b|(?<![a-z0-9])\d{6,}");
    static readonly Regex Fuel=Pattern(@"Successfully calculated route to \S+ fuel estimate (\d+(?:\.\d+)?)");
    static readonly Regex Injury=Pattern(@"Added notification ""[a-z]+ Injury Detected - (Left Arm|Right Arm|Left Leg|Right Leg|Torso|Chest|Head) - Tier ([123])\b");
    static readonly Regex Contracts=Pattern(@"^<SHUDEvent_OnNotification> Added notification ""(Contract Accepted|Contract Complete|Contract Failed|Contract Abandoned|New Objective|Objective Complete|Objective Failed|Objective Withdrawn): (.{0,600}?):? ?"" \[\d+\] to queue\b.{0,80}?MissionId: \[([0-9a-f-]{36})\], ObjectiveId: \[([\w-]{0,120})\]");
    static readonly Regex Ended=Pattern(@"^<MissionEnded> .{0,80}?mission_id ([0-9a-f-]{36}) - mission_state MISSION_STATE_(\w{1,40})");
    static readonly Regex Left=Pattern(@"^<EndMission> .{0,80}?MissionId\[([0-9a-f-]{36})\] Player\[([a-z0-9_-]+)\] PlayerId\[\d+\] CompletionType\[(\w{1,40})\]");
    static readonly Regex Markup=Pattern(@"</?\w{1,12}>|~\w{1,30}\([^)]{0,60}\)");
    string? login,route,lastReader,abort,split;
    string target="";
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
        slots.Clear();flights.Clear();injuries.Clear();route=null;target="";login=null;abort=null;split=null;held.Clear();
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
            return new("Log unavailable",[],[],[],[]);
        }
    }

    Snapshot Report(string player)=>Same(login,player)
        ? new("Local log",slots.Values.Select(s=>s.item).ToArray(),flights.ToArray(),injuries.ToArray(),Listed()) : Waiting;
    // Active contracts first, newest at the top, then the last few that ended.
    Contract[] Listed()=>held.AsEnumerable().Reverse().Where(h=>h.item.State=="Active").Take(20)
        .Concat(held.AsEnumerable().Reverse().Where(h=>h.item.State!="Active").Take(4))
        .Select(h=>new Contract(h.item.Title,h.item.Time,h.item.State,h.item.Steps.Count(s=>s.done),h.item.Steps.Count,
            h.item.State!="Active"?[]:h.item.Steps.Where(s=>!s.done).Select(s=>s.text).Reverse().Take(3).ToArray(),h.item.Ended)).ToArray();
    static bool Same(string? a,string b)=>!string.IsNullOrEmpty(b)&&string.Equals(a,b,StringComparison.OrdinalIgnoreCase);
    static void Add(List<Entry> dest,Entry item){
        dest.Insert(0,item);
        if(dest.Count>12)dest.RemoveAt(12);
    }
    static string Name(string token)=>token.Replace('_',' ');
    void Remove(string id){
        foreach(var key in slots.Where(s=>s.Value.id==id).Select(s=>s.Key).ToArray())slots.Remove(key);
    }
    // A delivery notice always starts at zero and is not repeated, so "0/12 SCU" is shown as the 12 SCU needed.
    static string Plain(string text)=>Regex.Replace(Regex.Replace(Markup.Replace(text,""),@"\s+"," "),@"\b0/(?=\d)","").Trim(' ',':');
    void End(string id,string state,string time){
        int i=held.FindIndex(h=>h.id==id);
        // An ended contract moves to the end, so the most recent endings stay listed.
        if(i<0||held[i].item.State!="Active")return;
        var item=held[i];held.RemoveAt(i);
        item.item.Ended=time;
        item.item.State=state.Contains("complet",StringComparison.OrdinalIgnoreCase)?"Complete":
            state.Contains("abandon",StringComparison.OrdinalIgnoreCase)?"Abandoned":
            state.Contains("fail",StringComparison.OrdinalIgnoreCase)?"Failed":"Ended";
        held.Add(item);
        if(held.Count(h=>h.item.State!="Active")>12)held.RemoveAt(held.FindIndex(h=>h.item.State!="Active"));
    }
    void Track(string kind,string text,string id,string step,string time){
        if(id.StartsWith("00000000-0000",StringComparison.Ordinal))return;
        if(kind is "Contract Complete" or "Contract Failed" or "Contract Abandoned"){End(id,kind,time);return;}
        var item=held.FirstOrDefault(h=>h.id==id).item;
        if(item==null){
            // Objectives can arrive for a contract accepted before this log began.
            if(kind is "Objective Withdrawn" || held.Count>=60)return;
            held.Add((id,item=new("Accepted earlier",time)));
        }
        if(kind=="Contract Accepted"){item.Title=text.Length>0?text:"Unnamed contract";return;}
        int at=item.Steps.FindIndex(s=>s.id==step);
        if(kind=="Objective Withdrawn"){if(at>=0)item.Steps.RemoveAt(at);return;}
        if(at<0&&(text.Length==0||item.Steps.Count>=40))return;
        var next=(step,text.Length>0?text:item.Steps[at].text,kind=="Objective Complete");
        if(at<0)item.Steps.Add(next);else item.Steps[at]=next;
    }
    void Parse(string line,string player)
    {
        // A notice can wrap onto a second line, with its IDs at the end.
        if(split!=null){
            int body=line.StartsWith('<')?line.IndexOf("> ",StringComparison.Ordinal)+2:0;
            if(body!=1&&body<=34&&!line.AsSpan(body).StartsWith("["))line=split.TrimEnd()+" "+line[body..].Trim();
            split=null;
        }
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
            // The vehicle comes first in this line. The chosen point follows, sometimes as a bare ID that is not kept.
            target=Name(PointId.Replace(Point.Match(text).Groups[1].Value,"")).Trim();
            Add(flights,new(time,"Route selected",target));
        }
        else if(route!=null && text.StartsWith("<Calculate Route>",StringComparison.Ordinal) &&
            Nav.Match(text).Groups[1].Value==route && Fuel.Match(text) is {Success:true} fuel &&
            double.TryParse(fuel.Groups[1].Value,NumberStyles.AllowDecimalPoint,CultureInfo.InvariantCulture,out var estimate)){
            Add(flights,new(time,"Fuel estimate (raw)",estimate.ToString("0.###",CultureInfo.InvariantCulture)));
        }
        else if(route!=null && text.StartsWith("<Quantum Drive Arrived - Arrived at Final Destination>",StringComparison.Ordinal) &&
            Nav.Match(text).Groups[1].Value==route){
            Add(flights,new(time,"Quantum arrival",target));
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
        else if(text.StartsWith("<SHUDEvent_OnNotification> Added notification \"Contract ",StringComparison.Ordinal)||
            text.StartsWith("<SHUDEvent_OnNotification> Added notification \"Objective ",StringComparison.Ordinal)||
            text.StartsWith("<SHUDEvent_OnNotification> Added notification \"New Objective",StringComparison.Ordinal)){
            if(!text.Contains("MissionId: [",StringComparison.Ordinal))split=line.Length<2048?line:null;
            else if(Contracts.Match(text) is {Success:true} c)
                Track(c.Groups[1].Value,Plain(c.Groups[2].Value),c.Groups[3].Value,c.Groups[4].Value,time);
        }
        else if(text.StartsWith("<MissionEnded>",StringComparison.Ordinal)){
            if(Ended.Match(text) is {Success:true} ended)End(ended.Groups[1].Value,ended.Groups[2].Value,time);
        }
        else if(text.StartsWith("<EndMission>",StringComparison.Ordinal)){
            if(Left.Match(text) is {Success:true} left&&Same(left.Groups[2].Value,player))End(left.Groups[1].Value,left.Groups[3].Value,time);
        }
        else if(text.Contains("Injury Detected",StringComparison.Ordinal) && Injury.Match(text) is {Success:true} injury)
            Add(injuries,new(time,injury.Groups[1].Value,"Tier "+injury.Groups[2].Value));
    }
}
