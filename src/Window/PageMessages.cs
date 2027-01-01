using System.Text.Json;

namespace VectorCockpit;

// Turns each message from the page into one call on the part of the app that does the work.
internal sealed class PageMessages(Cockpit window, GameLink link, ShipSpeech speech, DeviceScreen? devices, StreamOverlay? stream, string? testProfile)
{
    bool restored;

    internal async Task Handle(JsonElement m)
    {
        var kind=m.GetProperty("type").GetString();
        if(window.IsPopOut){
            if(kind=="instrument"){window.AskMainForInstrument(m.GetProperty("display").GetString());return;}
            if(kind is not ("startup" or "tap" or "inspect" or "fill" or "top" or "close" or "lock"))return;
        }
        switch (kind)
        {
            case "startup": window.Started(); break;
            case "fill": window.Fill(); break;
            case "top": window.KeepOnTop(m.GetProperty("value").GetBoolean()); break;
            case "close": window.Close(); break;
            case "lock": Lock(m); break;
            case "popout": window.PopOut(Text(m,"id"),Text(m,"label")); break;
            case "restore": Restore(m); break;
            case "devices": Devices(m); break;
            case "flightKeys": devices?.ShowKeys(m.GetProperty("keys").EnumerateArray().Take(16).Select(k=>k.ValueKind==JsonValueKind.String?k.GetString():null)); break;
            case "stream": Stream(m); break;
            case "voice": Voice(m); break;
            case "update": await Update(m.GetProperty("manual").GetBoolean()); break;
            case "release": OpenReleases(); break;
            case "connect": await link.Connect(m); break;
            case "demo": link.Demo(m.GetProperty("connection").GetInt32()); break;
            case "forget": link.Forget(); break;
            case "inspect": await link.Inspect(); break;
            case "tap" when link.Open:
                await link.Tap(m.GetProperty("connection").GetInt32(),Text(m,"name"),
                    m.TryGetProperty("hold",out var hold) ? hold.GetUInt32() : 0,True(m,"suit"));
                break;
        }
    }

    static string Text(JsonElement m,string name)=>m.GetProperty(name).GetString()??"";
    static bool True(JsonElement m,string name)=>m.TryGetProperty(name,out var value)&&value.ValueKind==JsonValueKind.True;

    void Lock(JsonElement m)
    {
        var value=m.GetProperty("value").GetBoolean();
        window.Lock(value,!value&&m.TryGetProperty("typing",out var typing)&&typing.GetBoolean());
    }

    void Restore(JsonElement m)
    {
        if(restored)return;
        restored=true;
        foreach(var item in m.GetProperty("tabs").EnumerateArray().Take(32+19+8)){
            var id=Text(item,"id");
            if(window.WasOpen(id))window.PopOut(id,Text(item,"label"));
        }
    }

    void Devices(JsonElement m)
    {
        if(devices==null)return;
        var wanted=m.GetProperty("action").GetString();
        if(wanted is "open" or "closed")window.Pairing=wanted=="open";
        if(wanted=="closed")devices.ShowCode(false);
        else if(wanted is "on" or "off")devices.Turn(wanted=="on");
        else if(wanted=="remove")devices.Remove(Text(m,"id"));
        window.ShowDevices();
    }

    void Stream(JsonElement m)
    {
        if(stream==null)return;
        switch(m.GetProperty("action").GetString()){
            case "values": stream.Show(m.GetProperty("values")); break;
            case "on": stream.Turn(true); break;
            case "off": stream.Turn(false); break;
            case "new": stream.NewLink(); break;
            case "choose": stream.Choose(m.GetProperty("ship").GetBoolean(),m.GetProperty("speed").GetBoolean(),m.GetProperty("alerts").GetBoolean(),m.GetProperty("cover").GetBoolean()); break;
            case "hold": stream.Cover(true); break;
            case "clear": stream.Cover(false); break;
            case "copy" when testProfile==null&&stream.Link is {} address:
                try { System.Windows.Clipboard.SetText(address); }
                catch(System.Runtime.InteropServices.ExternalException) { window.Notice("The clipboard is busy. Try again."); }
                break;
        }
    }

    void Voice(JsonElement m)
    {
        var cue=Text(m,"cue");
        if(cue=="stop"||True(m,"sample")||link.Mode=="Live"&&m.GetProperty("connection").GetInt32()==link.Connection)speech.Speak(cue);
    }

    async Task Update(bool manual)
    {
        if(testProfile!=null&&Updates.TestSource==null)return;
        var result=await Updates.Check();
        if(window.Ready)window.Post(new { type="update", manual, result });
    }

    void OpenReleases()
    {
        if(testProfile!=null)return;
        try { System.Diagnostics.Process.Start(new System.Diagnostics.ProcessStartInfo(Updates.Page) { UseShellExecute=true })?.Dispose(); }
        catch(System.ComponentModel.Win32Exception) { window.Notice("Could not open your browser."); }
    }
}
