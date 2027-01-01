using System.IO;
using System.Xml;
using System.Xml.Linq;

namespace VectorCockpit;

// The active profile contains overrides only. Keep the stock reference distinct
// from an explicit keyboard binding. Never treat a joystick input as a key.
internal sealed record KeyHints(string source,Dictionary<string,KeyHints.Hint> items)
{
    internal sealed record Hint(string key,string note);
    static Dictionary<string,Hint> Standard()
    {
        var result=new Dictionary<string,Hint>{
            ["v_weapon_countermeasure_decoy_launch"]=new("H","Default H · tap"),
            ["v_weapon_countermeasure_noise_launch"]=new("J","Default J · tap"),
            ["v_engineering_assignment_reset"]=new("F8","Default F8 · tap")
        };
        foreach(var (system,key) in new[]{("weapons","F5"),("engine","F6"),("shields","F7")}){
            var prefix="v_engineering_assignment_"+system+"_";
            result[prefix+"increase"]=new(key,"Default "+key+" · tap");
            result[prefix+"decrease"]=new("","Default Left Alt + "+key+" · manual");
            result[prefix+"max"]=new("","Default hold "+key+" · manual");
        }
        return result;
    }

    static string LiveProfile=>Path.Combine(Path.GetDirectoryName(GameJournal.LivePath)!,"USER","Client","0","Profiles","default","actionmaps.xml");

    static readonly object starMapGate=new();
    static DateTime starMapRead;
    static long starMapLook=long.MinValue;
    static int[] starMapKeys=[];
    // Looks again when the player changes a key in the game.
    internal static int[] LiveStarMap()
    {
        lock(starMapGate){
            if(Environment.TickCount64<starMapLook)return starMapKeys;
            starMapLook=Environment.TickCount64+2000;
            return LookUpStarMap();
        }
    }
    static int[] LookUpStarMap()
    {
        try {
            var changed=File.GetLastWriteTimeUtc(LiveProfile);
            if(changed!=starMapRead){
                using var file=new FileStream(LiveProfile,FileMode.Open,FileAccess.Read,FileShare.ReadWrite|FileShare.Delete);
                starMapKeys=StarMap(file).Select(CounterKeys.Code).ToArray();
                starMapRead=changed;
            }
        }
        // Without a saved profile the game uses its own F2. One that is being written is read next time.
        catch(Exception ex) when(ex is FileNotFoundException or DirectoryNotFoundException){starMapKeys=[CounterKeys.Code("F2")];}
        catch(Exception ex) when(ex is IOException or UnauthorizedAccessException or XmlException or InvalidDataException){}
        return starMapKeys;
    }

    // Empty when the keyboard key was removed or is a combination.
    internal static string[] StarMap(Stream file)
    {
        var inputs=Saved(file).Descendants("action").Where(a=>(string?)a.Attribute("name")=="v_starmap").Elements("rebind")
            .Select(r=>((string?)r.Attribute("input")??"").Trim().ToUpperInvariant()).Where(i=>i.StartsWith("KB",StringComparison.Ordinal)).Distinct().ToArray();
        if(inputs.Length==0)return ["F2"];
        var found=inputs.Select(i=>i.StartsWith("KB1_",StringComparison.Ordinal)?i[4..]:"").ToArray();
        return found.All(CounterKeys.Options.Contains)?found:[];
    }

    internal static KeyHints Read(string? testProfile)
    {
        var path=testProfile==null?LiveProfile:Path.Combine(testProfile,"actionmaps.xml");
        try {
            using var file=new FileStream(path,FileMode.Open,FileAccess.Read,FileShare.ReadWrite|FileShare.Delete);
            return Parse(file);
        }
        catch(Exception ex) when(ex is IOException or UnauthorizedAccessException or XmlException or InvalidDataException){
            return new("LIVE profile unavailable. Check the defaults in game.",Standard());
        }
    }

    static XElement Saved(Stream file)
    {
        using var reader=XmlReader.Create(file,new XmlReaderSettings{
            DtdProcessing=DtdProcessing.Prohibit,XmlResolver=null,MaxCharactersInDocument=2*1024*1024
        });
        var root=XDocument.Load(reader).Root;
        if(root?.Name!="ActionMaps"||!root.Descendants("actionmap").Any())throw new InvalidDataException();
        return root;
    }

    internal static KeyHints Parse(Stream file)
    {
        var root=Saved(file);
        var changes=root.Descendants("actionmap").Elements("action").Elements("rebind")
            .Select(r=>new {
                name=(string?)r.Parent?.Attribute("name")??"",
                input=((string?)r.Attribute("input")??"").Trim().ToUpperInvariant(),
                mode=((string?)r.Attribute("activationMode")??"").ToLowerInvariant()
            }).Where(r=>r.input.StartsWith("KB",StringComparison.Ordinal)).ToList();
        var result=Standard();
        foreach(var id in result.Keys.ToArray()){
            var bindings=changes.Where(b=>b.name==id).ToArray();
            var hint=result[id];
            if(bindings.Length>0){
                var b=bindings[0];
                var key=b.input.StartsWith("KB1_",StringComparison.Ordinal)?b.input[4..]:"";
                var single=bindings.Length==1&&CounterKeys.Options.Contains(key)&&
                    (b.mode=="tap"||b.mode=="press"||b.mode==""&&!id.EndsWith("_max",StringComparison.Ordinal));
                hint=single?new(key,"LIVE override "+key):new("","LIVE unbound or complex · check in game");
            }
            if(hint.key!=""&&changes.Any(b=>b.name!=id&&b.input=="KB1_"+hint.key))
                hint=new("","LIVE key conflict · "+hint.key);
            result[id]=hint;
        }
        foreach(var group in result.Where(p=>p.Value.key!="").GroupBy(p=>p.Value.key).Where(g=>g.Count()>1).ToArray())
            foreach(var pair in group)result[pair.Key]=new("","Shared key · "+group.Key);
        return new("Standard keys checked against saved LIVE keyboard overrides. Review before enabling.",result);
    }
}
