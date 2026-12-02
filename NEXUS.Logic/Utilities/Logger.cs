namespace NEXUS.Utilities;

public enum LogLevel { Info, Warning, Error }

/// <summary>Tiny logger: console + optional file + a short in-memory history.</summary>
public static class Logger
{
    private static readonly object Gate = new();
    private static readonly List<string> Recent = new();

    public static string? FilePath { get; set; }
    public static bool EchoToConsole { get; set; } = true;

    public static IReadOnlyList<string> History
    {
        get { lock (Gate) return Recent.ToArray(); }
    }

    public static void Info(string message) => Write(LogLevel.Info, message);
    public static void Warn(string message) => Write(LogLevel.Warning, message);

    public static void Error(string message, Exception? ex = null)
        => Write(LogLevel.Error, ex == null ? message : $"{message} :: {ex.GetType().Name}: {ex.Message}");

    private static void Write(LogLevel level, string message)
    {
        string line = $"[{DateTime.Now:HH:mm:ss}] [{level}] {message}";
        lock (Gate)
        {
            Recent.Add(line);
            if (Recent.Count > 200) Recent.RemoveAt(0);
        }
        if (EchoToConsole) Console.WriteLine(line);
        if (FilePath != null)
        {
            try { File.AppendAllText(FilePath, line + Environment.NewLine); }
            catch { /* logging must never crash the app */ }
        }
    }
}
