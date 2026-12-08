namespace ESeriesLink.Services;

/// <summary>A small file log: one file per day in %LOCALAPPDATA%\ESeriesLink\Logs, the last 10 are kept.</summary>
public static class Log
{
    static readonly object Gate = new();

    public static string Folder { get; } = Path.Combine(AppInfo.DataFolder, "Logs");

    public static string CurrentFile { get; } = Path.Combine(Folder, $"ESeriesLink_{DateTime.Now:yyyy-MM-dd}.log");

    public static void Info(string message) => Write("INFO", message);

    public static void Warn(string message) => Write("WARN", message);

    public static void Error(string message, Exception? ex = null) =>
        Write("ERROR", ex == null ? message : $"{message}{Environment.NewLine}{ex}");

    public static void Start()
    {
        try
        {
            Directory.CreateDirectory(Folder);
            foreach (var old in new DirectoryInfo(Folder).GetFiles("ESeriesLink_*.log")
                         .OrderByDescending(f => f.Name).Skip(10))
                old.Delete();
        }
        catch (IOException)
        {
        }
        catch (UnauthorizedAccessException)
        {
        }
        Info($"ESeries Link {AppInfo.VersionText} started ({Environment.OSVersion}, {(Environment.Is64BitProcess ? "64" : "32")}-bit process)");
    }

    static void Write(string level, string message)
    {
        try
        {
            lock (Gate)
            {
                Directory.CreateDirectory(Folder);
                File.AppendAllText(CurrentFile, $"{DateTime.Now:HH:mm:ss.fff} [{level}] {message}{Environment.NewLine}");
            }
        }
        catch (IOException)
        {
            // Logging must never break the app
        }
        catch (UnauthorizedAccessException)
        {
        }
    }
}
