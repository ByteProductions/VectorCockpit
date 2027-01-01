using System.Diagnostics;
using System.Runtime.InteropServices;

namespace VectorCockpit;

// Only explicit single-key assignments. No strings of input or repeats.
internal sealed record CounterKeys(string Decoy, string Noise, Dictionary<string,string>? Power=null)
{
    private static readonly HashSet<string> PowerActions =
        (from system in new[]{"weapons","engine","shields"}
         from adjustment in new[]{"increase","decrease","max"}
         select $"v_engineering_assignment_{system}_{adjustment}").Append("v_engineering_assignment_reset").ToHashSet();
    internal static bool IsPowerAction(string name) => PowerActions.Contains(name);
    public static readonly CounterKeys Off = new("", "");
    public static readonly string[] Options = Enumerable.Range('A',26).Concat(Enumerable.Range('0',10))
        .Select(n=>((char)n).ToString()).Concat(Enumerable.Range(1,12).Select(n=>"F"+n)).ToArray();

    public bool Valid {
        get {
            if (Power != null && Power.Any(k=>!IsPowerAction(k.Key) || !Options.Contains(k.Value))) return false;
            var assigned = new[]{Decoy,Noise}.Concat(Power?.Values.AsEnumerable() ?? []).Where(k=>k!="").ToArray();
            return assigned.All(Options.Contains) && assigned.Distinct().Count()==assigned.Length;
        }
    }

    public string? Binding(string name) => name switch {
        "v_weapon_countermeasure_decoy_launch" => Decoy,
        "v_weapon_countermeasure_noise_launch" => Noise,
        _ => IsPowerAction(name) ? Power?.GetValueOrDefault(name) : null
    };

    // Windows INPUT on x64 has a 32-byte union aligned after the input type.
    [StructLayout(LayoutKind.Explicit,Size=40)]
    struct Input
    {
        [FieldOffset(0)] public uint Type;
        [FieldOffset(10)] public ushort Scan;
        [FieldOffset(12)] public uint Flags;
    }
    [DllImport("user32.dll")] static extern IntPtr GetForegroundWindow();
    [DllImport("user32.dll")] static extern uint GetWindowThreadProcessId(IntPtr hwnd,out int pid);
    [DllImport("user32.dll")] static extern short GetAsyncKeyState(int key);
    [DllImport("user32.dll")] static extern uint MapVirtualKeyW(uint code,uint type);
    [DllImport("user32.dll")] static extern uint SendInput(uint count,Input[] inputs,int size);

    internal static int Code(string key)=>key.Length==1?key[0]:111+int.Parse(key.AsSpan(1));
    internal static bool GameInFront()
    {
        var window=GetForegroundWindow();
        return window!=IntPtr.Zero&&GetWindowThreadProcessId(window,out int pid)!=0&&IsGameWindow(window,pid);
    }

    internal static bool IsGameWindow(IntPtr window,int pid)
    {
        try{
            using var game=Process.GetProcessById(pid);
            return game.ProcessName.Equals("StarCitizen",StringComparison.OrdinalIgnoreCase) && game.MainWindowHandle==window;
        }catch(Exception ex) when(ex is ArgumentException or InvalidOperationException or System.ComponentModel.Win32Exception){return false;}
    }

    public static string Tap(string key)
    {
        if(!Options.Contains(key))return "Choose a single key first.";
        var window=GetForegroundWindow();
        const string focus="Keep Star Citizen in front to use assigned keys.";
        if(window==IntPtr.Zero||GetWindowThreadProcessId(window,out int pid)==0)return focus;
        if(!IsGameWindow(window,pid))return focus;
        int code=Code(key);
        if(new[]{16,17,18,91,92,code}.Any(k=>GetAsyncKeyState(k)<0))return "Release modifiers and the assigned key first.";
        var scan=(ushort)MapVirtualKeyW((uint)code,0);
        if(scan==0||GetForegroundWindow()!=window)return focus;
        Input up=new(){Type=1,Scan=scan,Flags=0x0008|0x0002};
        var sent=SendInput(2,[new Input{Type=1,Scan=scan,Flags=0x0008},up],Marshal.SizeOf<Input>());
        if(sent==1)SendInput(1,[up],Marshal.SizeOf<Input>());
        return sent==2?$"{key} sent · check the game display":"Windows did not accept the key tap.";
    }
}
