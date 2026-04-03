using System.IO;

namespace ClaudeCodeImageClipboardHelper.Services;

public static class LoggingService
{
    private static readonly string LogPath;
    private static readonly object LockObj = new();

    static LoggingService()
    {
        var logDir = Path.Combine(
            Environment.GetFolderPath(Environment.SpecialFolder.LocalApplicationData),
            "ClaudeCodeImageClipboardHelper", "logs");
        Directory.CreateDirectory(logDir);
        LogPath = Path.Combine(logDir, $"app_{DateTime.Now:yyyyMMdd}.log");
    }

    public static void Info(string msg) => Log("INFO", msg);
    public static void Error(string msg) => Log("ERROR", msg);
    public static void Error(string msg, Exception ex) => Log("ERROR", $"{msg}\n{ex}");

    private static void Log(string level, string msg)
    {
        var line = $"[{DateTime.Now:HH:mm:ss.fff}] [{level}] {msg}";
        lock (LockObj)
        {
            try { File.AppendAllText(LogPath, line + Environment.NewLine); }
            catch { }
        }
        System.Diagnostics.Debug.WriteLine(line);
    }
}
