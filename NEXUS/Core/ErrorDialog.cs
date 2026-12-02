using System.Runtime.InteropServices;

namespace NEXUS.Core;

/// <summary>Shows a message box on Windows so errors are visible even when the app has no console window.</summary>
public static class ErrorDialog
{
    [DllImport("user32.dll", CharSet = CharSet.Unicode, EntryPoint = "MessageBoxW")]
    private static extern int MessageBox(IntPtr hWnd, string text, string caption, uint type);

    public static void Show(string title, string message)
    {
        Console.Error.WriteLine($"{title}: {message}");
        if (!OperatingSystem.IsWindows()) return;
        try { MessageBox(IntPtr.Zero, message, title, 0x10 /* MB_ICONERROR */); }
        catch { /* nothing more we can do */ }
    }
}
