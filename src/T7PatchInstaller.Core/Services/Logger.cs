namespace T7PatchInstaller.Core.Services;

public static class Logger
{
    private static readonly object _lock = new();
    private static string? _logPath;

    /// <summary>Optional sink for GUI (or other) log display.</summary>
    public static Action<string, string>? Sink { get; set; }

    public static void Initialize()
    {
        var dir = Path.Combine(
            Environment.GetFolderPath(Environment.SpecialFolder.LocalApplicationData),
            "T7PatchInstaller");
        Directory.CreateDirectory(dir);
        _logPath = Path.Combine(dir, $"t7installer_{DateTime.Now:yyyyMMdd_HHmmss}.log");
        Info($"Log started. OS={Environment.OSVersion}, 64bit={Environment.Is64BitProcess}");
    }

    public static void Info(string message) => Write("INFO", message);
    public static void Warn(string message) => Write("WARN", message);
    public static void Error(string message, Exception? ex = null)
    {
        Write("ERROR", message);
        if (ex == null)
            return;

        var friendly = NetworkErrors.Describe(ex);
        if (friendly != null)
        {
            Write("ERROR", friendly);
            Write("ERROR", ex.ToString(), fileOnly: true);
            return;
        }

        Write("ERROR", ex.ToString());
    }

    private static void Write(string level, string message, bool fileOnly = false)
    {
        var line = $"[{DateTime.Now:yyyy-MM-dd HH:mm:ss}] [{level}] {message}";
        lock (_lock)
        {
            if (!fileOnly)
            {
                // Console output (CLI)
                if (Sink == null)
                {
                    Console.WriteLine(level == "ERROR" ? $"  ! {message}" : message);
                }

                Sink?.Invoke(level, message);
            }

            try
            {
                if (_logPath != null)
                    File.AppendAllText(_logPath, line + Environment.NewLine);
            }
            catch { /* never crash on logging */ }
        }
    }

    public static string? LogPath => _logPath;
}
