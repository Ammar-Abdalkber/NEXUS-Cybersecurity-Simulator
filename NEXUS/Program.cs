using NEXUS.Core;
using NEXUS.Utilities;
using OpenTK.Mathematics;
using OpenTK.Windowing.Common;
using OpenTK.Windowing.Common.Input;
using OpenTK.Windowing.Desktop;

// OpenGL 3.3 Core: modern pipeline (VAO / VBO / GLSL) supported by almost every student laptop.
var nativeSettings = new NativeWindowSettings
{
    ClientSize = new Vector2i(1600, 900),
    MinimumClientSize = new Vector2i(960, 540),
    Title = "NEXUS - Cybersecurity Network Defense Simulator",
    APIVersion = new Version(3, 3),
    Profile = ContextProfile.Core,
    Flags = ContextFlags.ForwardCompatible,
    NumberOfSamples = 4,
    Icon = LoadIcon()
};

Logger.FilePath = Path.Combine(AppContext.BaseDirectory, "nexus.log");

// Try 4x MSAA first. Some drivers refuse it, so fall back to no MSAA before giving up.
NexusWindow? window = null;
Exception? lastError = null;
foreach (int samples in new[] { 4, 0 })
{
    try
    {
        nativeSettings.NumberOfSamples = samples;
        window = new NexusWindow(GameWindowSettings.Default, nativeSettings);
        break;
    }
    catch (Exception ex)
    {
        lastError = ex;
        Logger.Warn($"Could not create the window with {samples}x MSAA: {ex.Message}");
    }
}

if (window == null)
{
    Logger.Error("Window creation failed", lastError);
    ErrorDialog.Show("NEXUS could not open a window",
        (lastError?.Message ?? "unknown error") + "\n\nThis usually means the graphics driver does not support OpenGL 3.3. Update the driver, then try again.\nDetails are in nexus.log next to NEXUS.exe.");
    return 1;
}

try
{
    using (window) window.Run();
}
catch (Exception ex)
{
    Logger.Error("Fatal error", ex);
    ErrorDialog.Show("NEXUS crashed", ex.Message + "\n\nDetails are in nexus.log next to NEXUS.exe.");
    return 1;
}
return 0;

// Window icon: 64x64 RGBA bytes embedded in the exe (Assets/icon64.rgba). A missing icon is never fatal.
static WindowIcon? LoadIcon()
{
    try
    {
        using var stream = typeof(NexusWindow).Assembly.GetManifestResourceStream("Icon.rgba");
        if (stream == null) return null;
        var bytes = new byte[64 * 64 * 4];
        int read = 0;
        while (read < bytes.Length)
        {
            int n = stream.Read(bytes, read, bytes.Length - read);
            if (n <= 0) break;
            read += n;
        }
        return read == bytes.Length ? new WindowIcon(new Image(64, 64, bytes)) : null;
    }
    catch (Exception ex)
    {
        Logger.Warn("Window icon could not be loaded: " + ex.Message);
        return null;
    }
}
