using System.Diagnostics;
using System.IO;
using System.Windows;
using System.Windows.Input;
using Microsoft.Win32;
using ESeriesLink.Localization;
using ESeriesLink.Mvvm;
using ESeriesLink.Services;

namespace ESeriesLink.ViewModels;

public sealed class SettingsViewModel : PageViewModel
{
    readonly LinkService link;

    public SettingsViewModel(LinkService link) : base("Nav.Settings")
    {
        this.link = link;
        OpenDataFolderCommand = new RelayCommand(() => MainViewModel.OpenFolder(AppInfo.DataFolder));
        SaveDiagnosticsCommand = new RelayCommand(SaveDiagnostics);
        Loc.Instance.LanguageChanged += (_, _) =>
        {
            OnPropertyChanged(nameof(IsEnglish));
            OnPropertyChanged(nameof(IsHungarian));
        };
    }

    public static void SetLanguage(AppLanguage language)
    {
        AppSettings.Current.Language = language;
        AppSettings.Save();
        Loc.Instance.SetLanguage(language);
    }

    public bool IsEnglish
    {
        get => Loc.Instance.Language == AppLanguage.English;
        set { if (value) SetLanguage(AppLanguage.English); }
    }

    public bool IsHungarian
    {
        get => Loc.Instance.Language == AppLanguage.Hungarian;
        set { if (value) SetLanguage(AppLanguage.Hungarian); }
    }

    public bool ThemeSystem
    {
        get => AppSettings.Current.Theme == ThemeChoice.System;
        set { if (value) SetTheme(ThemeChoice.System); }
    }

    public bool ThemeLight
    {
        get => AppSettings.Current.Theme == ThemeChoice.Light;
        set { if (value) SetTheme(ThemeChoice.Light); }
    }

    public bool ThemeDark
    {
        get => AppSettings.Current.Theme == ThemeChoice.Dark;
        set { if (value) SetTheme(ThemeChoice.Dark); }
    }

    public bool ExitAsk
    {
        get => AppSettings.Current.ExitRelease == ExitReleaseAction.Ask;
        set { if (value) SetExit(ExitReleaseAction.Ask); }
    }

    public bool ExitRelease
    {
        get => AppSettings.Current.ExitRelease == ExitReleaseAction.Release;
        set { if (value) SetExit(ExitReleaseAction.Release); }
    }

    public bool ExitKeep
    {
        get => AppSettings.Current.ExitRelease == ExitReleaseAction.Keep;
        set { if (value) SetExit(ExitReleaseAction.Keep); }
    }

    public bool EdiabasSync
    {
        get => AppSettings.Current.EdiabasSync;
        set
        {
            AppSettings.Current.EdiabasSync = value;
            AppSettings.Save();
            OnPropertyChanged(nameof(EdiabasSync));
        }
    }

    public bool EdiabasAsk
    {
        get => AppSettings.Current.EdiabasSwitch == EdiabasSwitchMode.Ask;
        set { if (value) SetEdiabasSwitch(EdiabasSwitchMode.Ask); }
    }

    public bool EdiabasAutomatic
    {
        get => AppSettings.Current.EdiabasSwitch == EdiabasSwitchMode.Automatic;
        set { if (value) SetEdiabasSwitch(EdiabasSwitchMode.Automatic); }
    }

    public bool EdiabasNever
    {
        get => AppSettings.Current.EdiabasSwitch == EdiabasSwitchMode.Never;
        set { if (value) SetEdiabasSwitch(EdiabasSwitchMode.Never); }
    }

    public bool EdiabasRestore
    {
        get => AppSettings.Current.EdiabasRestoreOnRelease;
        set
        {
            AppSettings.Current.EdiabasRestoreOnRelease = value;
            AppSettings.Save();
        }
    }

    void SetEdiabasSwitch(EdiabasSwitchMode mode)
    {
        AppSettings.Current.EdiabasSwitch = mode;
        AppSettings.Save();
        OnPropertyChanged(nameof(EdiabasAsk));
        OnPropertyChanged(nameof(EdiabasAutomatic));
        OnPropertyChanged(nameof(EdiabasNever));
    }

    public bool CloseToTray
    {
        get => AppSettings.Current.CloseToTray;
        set
        {
            AppSettings.Current.CloseToTray = value;
            AppSettings.Save();
        }
    }

    public bool Notifications
    {
        get => AppSettings.Current.Notifications;
        set
        {
            AppSettings.Current.Notifications = value;
            AppSettings.Save();
        }
    }

    public string DataFolder => AppInfo.DataFolder;

    public ICommand OpenDataFolderCommand { get; }

    public ICommand SaveDiagnosticsCommand { get; }

    /// <summary>Saves the diagnostic report where the user chooses, then shows it in Explorer.</summary>
    void SaveDiagnostics()
    {
        var dialog = new SaveFileDialog
        {
            Title = Loc.T("Settings.Diagnostics.Save"),
            FileName = DiagnosticReport.SuggestedFileName(),
            DefaultExt = ".txt",
            Filter = Loc.T("Settings.Diagnostics.Filter") + " (*.txt)|*.txt",
            InitialDirectory = Environment.GetFolderPath(Environment.SpecialFolder.MyDocuments),
        };
        if (dialog.ShowDialog() != true)
            return;
        try
        {
            File.WriteAllText(dialog.FileName, DiagnosticReport.Build(link));
            Log.Info($"Diagnostic report saved: {dialog.FileName}");
            Process.Start(new ProcessStartInfo("explorer.exe", $"/select,\"{dialog.FileName}\"") { UseShellExecute = true });
        }
        catch (Exception ex) when (ex is IOException or UnauthorizedAccessException)
        {
            Log.Error("Diagnostic report could not be saved", ex);
            MessageBox.Show(Loc.T("Settings.Diagnostics.Failed", ex.Message), Loc.T("App.Name"), MessageBoxButton.OK, MessageBoxImage.Warning);
        }
    }

    void SetTheme(ThemeChoice theme)
    {
        AppSettings.Current.Theme = theme;
        AppSettings.Save();
        App.ApplyTheme(theme);
        OnPropertyChanged(nameof(ThemeSystem));
        OnPropertyChanged(nameof(ThemeLight));
        OnPropertyChanged(nameof(ThemeDark));
    }

    void SetExit(ExitReleaseAction action)
    {
        AppSettings.Current.ExitRelease = action;
        AppSettings.Save();
        OnPropertyChanged(nameof(ExitAsk));
        OnPropertyChanged(nameof(ExitRelease));
        OnPropertyChanged(nameof(ExitKeep));
    }
}
