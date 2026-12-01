using System.IO;

namespace DynamicIsland.Services;

/// <summary>Tiny log at %LOCALAPPDATA%\DynamicIsland\log.txt for "it didn't work" moments.</summary>
public static class Log
{
    internal static string FilePath { get; set; } = Path.Combine(
        Environment.GetFolderPath(Environment.SpecialFolder.LocalApplicationData), "Verjot", "log.txt");

    private static volatile string _secret = "";
    private static readonly Dictionary<string, int> Repeats = [];

    /// <summary>
    /// An error where something runs again and again (a poll, a timer): the first 3 times are written, then every
    /// 100th, so a lasting failure doesn't fill the log.
    /// </summary>
    private const long MaxLogBytes = 5 * 1024 * 1024;
    private const int KeepOldLogs = 6;
    private static int _writes;

    /// <summary>The log has no natural end: every 200 lines it is checked, and a 5 MB log becomes
    /// log-&lt;timestamp&gt;.txt — the newest <see cref="KeepOldLogs"/> are kept, the rest go.</summary>
    private static void RotateIfNeeded()
    {
        try
        {
            var file = new FileInfo(FilePath);
            if (!file.Exists || file.Length < MaxLogBytes) return;
            string stamp = DateTime.Now.ToString("yyyyMMdd-HHmmss");
            string rolled = Path.Combine(Path.GetDirectoryName(FilePath)!, $"log-{stamp}.txt");
            File.Move(FilePath, rolled, overwrite: true);
            File.WriteAllText(FilePath, $"-- rolled to {Path.GetFileName(rolled)} at {DateTime.Now:HH:mm:ss}\n");
            var old = new DirectoryInfo(Path.GetDirectoryName(FilePath)!)
                .GetFiles("log-*.txt").OrderByDescending(f => f.Name).Skip(KeepOldLogs);
            foreach (var f in old) f.Delete();
        }
        catch { /* rotation is housekeeping, never a reason to fail a log line */ }
    }

    public static void Error(string where, Exception e)
    {
        int n;
        lock (Repeats) Repeats[where] = n = Repeats.GetValueOrDefault(where) + 1;
        if (n > 3 && n % 100 != 0) return;
        Write($"{where} (#{n}): {e.GetType().Name}: {e.Message}");
    }

    /// <summary>A secret (the Gemini key) that must never reach the log: it is cut out of every line.</summary>
    public static void Hide(string secret) => _secret = secret.Trim().Length >= 8 ? secret.Trim() : "";

    public static void Write(string message)
    {
        try
        {
            var secret = _secret;
            if (secret.Length > 0) message = message.Replace(secret, "<key>");
            Directory.CreateDirectory(Path.GetDirectoryName(FilePath)!);
            if (++_writes % 200 == 1) RotateIfNeeded();   // the first line too, so a huge old log is rolled at once
            File.AppendAllText(FilePath, $"{DateTime.Now:yyyy-MM-dd HH:mm:ss}  {message}{Environment.NewLine}");
        }
        catch { /* the log itself never breaks the app */ }
    }
}
