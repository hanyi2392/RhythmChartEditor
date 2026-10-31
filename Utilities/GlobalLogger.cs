using log4net;
using log4net.Config;
using System.IO;

namespace RhythmChartEditor.Utilities;

public static class GlobalLogger
{
    private static readonly ILog Logger = LogManager.GetLogger(typeof(GlobalLogger));
    private static int _isConfigured;
    private static int _errorCount;

    public static int ErrorCount => Volatile.Read(ref _errorCount);
    public static event Action<int>? ErrorCountChanged;

    public static void Initialize()
    {
        if (Interlocked.Exchange(ref _isConfigured, 1) != 0)
            return;

        var configPath = Path.Combine(AppContext.BaseDirectory, "log4net.config");
        if (File.Exists(configPath))
            XmlConfigurator.ConfigureAndWatch(LogManager.GetRepository(typeof(GlobalLogger).Assembly), new FileInfo(configPath));
        else
            XmlConfigurator.Configure(LogManager.GetRepository(typeof(GlobalLogger).Assembly));
    }

    public static void LogException(Exception exception, string context = "Unhandled exception")
    {
        Initialize();
        Logger.Error(context, exception);

        var errorCount = Interlocked.Increment(ref _errorCount);
        ErrorCountChanged?.Invoke(errorCount);
    }
}
