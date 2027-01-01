using System.IO;
using System.Text.Json;
using System.Drawing;

namespace VectorCockpit;

// Physical pixels relative to each monitor's working area, including displays left of primary.
internal record PanelPosition(string Display,int X,int Y,int Width,int Height,bool Full,bool Top=false)
{
    public Rectangle Fit(Rectangle area,int minWidth=900,int minHeight=350)
    {
        int w=Math.Clamp(Width,Math.Min(minWidth,area.Width),area.Width);
        int h=Math.Clamp(Height,Math.Min(minHeight,area.Height),area.Height);
        return new(area.X+Math.Clamp(X,0,area.Width-w),area.Y+Math.Clamp(Y,0,area.Height-h),w,h);
    }
}

internal sealed class PanelLayout
{
    readonly string path;
    internal record Snapshot(Dictionary<string,PanelPosition> Positions,string[] Open,bool MainOnTop=false);
    Snapshot state = new(new(),[]);
    public PanelLayout(string directory)
    {
        path=Path.Combine(directory,"panels.json");
        try {
            if(File.Exists(path)&&new FileInfo(path).Length<65536&&
               JsonSerializer.Deserialize<Snapshot>(File.ReadAllText(path)) is {Positions:not null,Open:not null} saved)
                state=saved;
        }
        catch(Exception ex) when(ex is IOException or UnauthorizedAccessException or JsonException) {}
    }
    public PanelPosition? Get(string id)=>state.Positions.GetValueOrDefault(id);
    public bool MainOnTop { get=>state.MainOnTop; set=>state=state with { MainOnTop=value }; }
    public bool WasOpen(string id)=>state.Open.Contains(id);
    public void Remember(string id,PanelPosition position)=>state.Positions[id]=position;
    public bool Save(IEnumerable<string> open)
    {
        state=state with { Open=open.ToArray() };
        try {
            Directory.CreateDirectory(Path.GetDirectoryName(path)!);
            File.WriteAllText(path,JsonSerializer.Serialize(state));
            return true;
        }
        catch(Exception ex) when(ex is IOException or UnauthorizedAccessException){return false;}
    }
}
