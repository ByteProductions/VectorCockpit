namespace VectorCockpit;

internal static class Program
{
    [STAThread]
    public static void Main()
    {
        using var instance=TryStart(@"Local\ByteProductions.EdgeSystems.V5");
        if(instance is null)return;
        HudTouch.Configure();
        new System.Windows.Application().Run(new Cockpit());
    }

    internal static Mutex? TryStart(string name)
    {
        var instance=new Mutex(false,name,out var first);
        if(first)return instance;
        instance.Dispose();
        return null;
    }
}
