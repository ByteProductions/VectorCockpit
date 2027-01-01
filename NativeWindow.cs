using System.Runtime.InteropServices;

namespace VectorCockpit;

// Window calls that WPF cannot make without activating the window.
internal static class NativeWindow
{
    [StructLayout(LayoutKind.Sequential)]
    internal struct Edges {public int Left,Top,Right,Bottom;}

    [DllImport("user32.dll")]
    internal static extern bool GetWindowRect(IntPtr hwnd,out Edges rect);
    [DllImport("dwmapi.dll")]
    internal static extern int DwmSetWindowAttribute(IntPtr hwnd, int attribute, ref int value, int size);
    [DllImport("user32.dll")]
    internal static extern int GetWindowLongW(IntPtr hwnd, int index);
    [DllImport("user32.dll")]
    internal static extern int SetWindowLongW(IntPtr hwnd, int index, int value);
    [DllImport("user32.dll")]
    internal static extern bool ShowWindow(IntPtr hwnd, int command);
    [DllImport("user32.dll")]
    internal static extern bool SetWindowPos(IntPtr hwnd, IntPtr after, int x, int y, int width, int height, uint flags);
}
