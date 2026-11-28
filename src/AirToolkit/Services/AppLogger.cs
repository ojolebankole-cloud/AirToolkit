using System.Text.Json;

namespace AirToolkit.Services;

/// <summary>Small structured local logger with bounded rolling files. Never logs document contents.</summary>
public static class AppLogger
{
    private static readonly object Gate = new();
    private const long MaxBytes = MaximumLogFileSizeMegabytes * 1024L * 1024L;
    private const int RetainedFiles = 5;
    public static string LogPath { get; } = Path.Combine(Environment.GetFolderPath(Environment.SpecialFolder.LocalApplicationData), "AirToolkit", "Logs", "airtoolkit.log");
    public static string LogDirectory => Path.GetDirectoryName(LogPath)!;
    public const int MaximumLogFileSizeMegabytes = 2;
    public const int RetainedRotatedLogFiles = RetainedFiles;

    public static void Write(string level, string message, Exception? exception = null, string category = "Application")
    {
        try
        {
            var entry = JsonSerializer.Serialize(new
            {
                timestamp = DateTimeOffset.Now,
                level,
                category,
                message,
                exceptionType = exception?.GetType().FullName,
                exceptionMessage = exception?.Message,
                stackTrace = exception?.StackTrace
            });
            lock (Gate)
            {
                Directory.CreateDirectory(Path.GetDirectoryName(LogPath)!);
                RotateIfNeeded();
                File.AppendAllText(LogPath, entry + Environment.NewLine);
            }
        }
        catch { /* Logging must never crash the application. */ }
    }

    private static void RotateIfNeeded()
    {
        if (!File.Exists(LogPath) || new FileInfo(LogPath).Length < MaxBytes) return;
        for (var i = RetainedFiles - 1; i >= 1; i--)
        {
            var source = LogPath + "." + i;
            var target = LogPath + "." + (i + 1);
            if (File.Exists(target)) File.Delete(target);
            if (File.Exists(source)) File.Move(source, target);
        }
        var first = LogPath + ".1";
        if (File.Exists(first)) File.Delete(first);
        File.Move(LogPath, first);
    }

    public static void Error(string message, Exception exception, string category = "Application") => Write("ERROR", message, exception, category);
    public static void Warning(string message, string category = "Application") => Write("WARNING", message, null, category);
    public static void Info(string message, string category = "Application") => Write("INFO", message, null, category);
}
