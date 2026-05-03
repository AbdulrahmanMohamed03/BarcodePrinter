// ============================================================
// Helpers/Logger.cs — Simple file-based logger
// ============================================================
namespace BarcodePrinter;

/// <summary>
/// Lightweight logger. Writes to a rotating daily log file next to the EXE.
/// Thread-safe via lock.
/// </summary>
public static class Logger
{
    private static readonly string LogDir =
        Path.Combine(AppContext.BaseDirectory, "Logs");

    private static readonly object _lock = new();

    private static string LogFile =>
        Path.Combine(LogDir, $"barcode_{DateTime.Today:yyyyMMdd}.log");

    static Logger()
    {
        try { Directory.CreateDirectory(LogDir); }
        catch { /* best-effort */ }
    }

    public static void Info(string message)  => Write("INFO ", message, null);
    public static void Warn(string message)  => Write("WARN ", message, null);
    public static void Error(string message, Exception? ex = null) => Write("ERROR", message, ex);

    private static void Write(string level, string message, Exception? ex)
    {
        try
        {
            lock (_lock)
            {
                var line = $"[{DateTime.Now:yyyy-MM-dd HH:mm:ss.fff}] [{level}] {message}";
                if (ex != null)
                    line += $"\n  Exception: {ex.GetType().Name}: {ex.Message}\n  Stack: {ex.StackTrace}";

                File.AppendAllText(LogFile, line + Environment.NewLine);
            }
        }
        catch { /* never throw from logger */ }
    }
}
