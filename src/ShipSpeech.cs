using System.Runtime.InteropServices;

namespace VectorCockpit;

// Spoken warnings in the Windows voice.
internal sealed class ShipSpeech(bool muted, Action<string> notice)
{
    dynamic? speaker;
    bool failed;

    internal static string? Phrase(string cue)=>cue switch {
        "incoming"=>"Incoming missile", "missile"=>"Missile lock", "hull"=>"Hull critical",
        "hit"=>"Projectile hit", "proximity"=>"Proximity",
        "terrain"=>"Terrain", "pullup"=>"Pull up", "shields"=>"Shields down", "oxygen"=>"Oxygen low", "jump"=>"Quantum jump cut short", "boostlow"=>"Boost low", "boostout"=>"Boost depleted",
        "service"=>"Check repair, fuel and restock before you leave", "stop"=>"", _=>null
    };

    internal void Speak(string cue)
    {
        if(muted||failed)return;
        var text=Phrase(cue);
        if(text==null||speaker==null&&text.Length==0)return;
        try {
            speaker??=Activator.CreateInstance(Type.GetTypeFromProgID("SAPI.SpVoice",true)!);
            speaker!.Speak(text,19); // Async, purge previous, plain text only.
        }
        catch(Exception ex) when(ex is COMException or TypeLoadException or MissingMethodException or
            Microsoft.CSharp.RuntimeBinder.RuntimeBinderException or System.Reflection.TargetInvocationException){
            failed=true;
            notice("Windows speech unavailable. Visual warnings remain active.");
        }
    }
}
