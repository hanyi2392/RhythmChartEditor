using System.Configuration;
using System.Data;
using System.Windows;
using RhythmChartEditor.Utilities;

namespace RhythmChartEditor;

/// <summary>
/// Interaction logic for App.xaml
/// </summary>
public partial class App : Application
{
    private static readonly string MutexName = "Global\\RhythmChartEditorUniqueKey_2026";
    private Mutex _mutex;

    protected override void OnStartup(StartupEventArgs e)
    {
        GlobalLogger.Initialize();
        DispatcherUnhandledException += OnDispatcherUnhandledException;
        AppDomain.CurrentDomain.UnhandledException += OnUnhandledException;
        TaskScheduler.UnobservedTaskException += OnUnobservedTaskException;

        // mutexCreated가 true이면 처음 실행된 것, false이면 이미 실행 중인 것
        _mutex = new Mutex(true, MutexName, out bool mutexCreated);

        if (!mutexCreated)
        {
            // 이미 실행 중인 프로세스가 있다면 메시지를 띄우고 종료
            MessageBox.Show("Rhythm Chart Editor is already running.", "Notice", MessageBoxButton.OK, MessageBoxImage.Information);

            // 앱 강제 종료
            Application.Current.Shutdown();
            return;
        }

        base.OnStartup(e);
    }

    private static void OnDispatcherUnhandledException(object sender, System.Windows.Threading.DispatcherUnhandledExceptionEventArgs e)
    {
        GlobalLogger.LogException(e.Exception, "Unhandled WPF dispatcher exception");
    }

    private static void OnUnhandledException(object? sender, UnhandledExceptionEventArgs e)
    {
        if (e.ExceptionObject is Exception exception)
            GlobalLogger.LogException(exception, "Unhandled AppDomain exception");
        else
            GlobalLogger.LogException(new Exception(e.ExceptionObject?.ToString()), "Unhandled AppDomain exception");
    }

    private static void OnUnobservedTaskException(object? sender, UnobservedTaskExceptionEventArgs e)
    {
        GlobalLogger.LogException(e.Exception, "Unobserved task exception");
        e.SetObserved();
    }

    protected override void OnExit(ExitEventArgs e)
    {
        // 앱이 완전히 종료될 때 Mutex 리소스 해제
        if (_mutex != null)
        {
            _mutex.ReleaseMutex();
            _mutex.Close();
        }

        base.OnExit(e);
    }
}

