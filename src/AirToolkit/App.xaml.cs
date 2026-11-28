using System.Windows;
using System.Windows.Threading;
using AirToolkit.Services;

namespace AirToolkit;

public partial class App : Application
{
    protected override void OnStartup(StartupEventArgs e)
    {
        base.OnStartup(e);
        try
        {
            AppSession.Initialize();
            AppServices.Configure();
            DispatcherUnhandledException += (_, args) =>
            {
                AppLogger.Error("Unhandled UI exception", args.Exception);
                MessageBox.Show("AirToolkit encountered an unexpected problem. Details were saved to the local log file.\n\n" + args.Exception.Message,
                    "AirToolkit error", MessageBoxButton.OK, MessageBoxImage.Error);
                // Unknown dispatcher failures may leave the UI in an inconsistent state; do not silently continue.
                args.Handled = false;
            };
            AppDomain.CurrentDomain.UnhandledException += (_, args) =>
                AppLogger.Error("Fatal application exception", args.ExceptionObject as Exception ?? new Exception(args.ExceptionObject?.ToString()), "Fatal");
            TaskScheduler.UnobservedTaskException += (_, args) =>
            {
                AppLogger.Error("Unobserved background task exception", args.Exception, "BackgroundTask");
                args.SetObserved();
            };
            var window = new MainWindow(); MainWindow = window; window.Show();
            ThemeService.Apply(AppSession.Settings.Theme);
        }
        catch (Exception ex)
        {
            AppLogger.Error("Application startup failed", ex);
            MessageBox.Show("AirToolkit could not initialise its local data store.\n\n" + ex.Message, "Startup error", MessageBoxButton.OK, MessageBoxImage.Error);
            Shutdown(-1);
        }
    }
    protected override void OnExit(ExitEventArgs e) { AppLogger.Info("Application exited."); AppServices.Dispose(); base.OnExit(e); }
}
