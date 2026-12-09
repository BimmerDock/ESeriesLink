using System.Windows;
using System.Windows.Threading;
using ESeriesLink.Localization;
using ESeriesLink.Services;

namespace ESeriesLink;

public partial class App : Application
{
    protected override void OnStartup(StartupEventArgs e)
    {
        if (!SingleInstance.Claim())
        {
            Shutdown();
            return;
        }
        Log.Start();
        // The EDIABAS backups (C:\ProgramData\BimmerDock\Backups) are kept 30 days, the newest 5 of each file always
        _ = Task.Run(() =>
        {
            int removed = BimmerDock.Ediabas.BackupCleanup.Prune(BimmerDock.Ediabas.IniFile.BackupDirectory, BimmerDock.Ediabas.BackupCleanup.DefaultMaxAge);
            if (removed > 0)
                Log.Info($"{removed} EDIABAS backups older than 30 days removed");
        });
        DispatcherUnhandledException += OnUnhandledException;
        AppDomain.CurrentDomain.UnhandledException += (_, args) =>
            Log.Error("Unhandled exception", args.ExceptionObject as Exception);
        TaskScheduler.UnobservedTaskException += (_, args) =>
        {
            Log.Error("Unobserved task exception", args.Exception);
            args.SetObserved();
        };

        AppSettings.Load();
        Loc.Instance.SetLanguage(AppSettings.Current.EffectiveLanguage);
        ApplyTheme(AppSettings.Current.Theme);

        base.OnStartup(e);

        var main = new MainWindow();
        MainWindow = main;
        main.Show();
        // Started again while running (maybe hidden in the tray): show this one
        SingleInstance.ShowRequested += () => Dispatcher.BeginInvoke(main.ShowFromTray);
        SessionEnding += (_, _) => main.SessionEnding = true;
    }

    public static void ApplyTheme(ThemeChoice theme)
    {
        Current.ThemeMode = theme switch
        {
            ThemeChoice.Light => ThemeMode.Light,
            ThemeChoice.Dark => ThemeMode.Dark,
            _ => ThemeMode.System,
        };
    }

    void OnUnhandledException(object sender, DispatcherUnhandledExceptionEventArgs e)
    {
        Log.Error("Unhandled UI exception", e.Exception);
        MessageBox.Show(Loc.T("Error.Unexpected", e.Exception.Message, Log.CurrentFile), Loc.T("Error.Title"),
            MessageBoxButton.OK, MessageBoxImage.Error);
        // Keep running: a reserved ICOM must stay manageable
        e.Handled = true;
    }
}
