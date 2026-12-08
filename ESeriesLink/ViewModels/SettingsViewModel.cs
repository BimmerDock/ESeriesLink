using System.Windows.Input;
using ESeriesLink.Localization;
using ESeriesLink.Mvvm;
using ESeriesLink.Services;

namespace ESeriesLink.ViewModels;

public sealed class SettingsViewModel : PageViewModel
{
    public SettingsViewModel() : base("Nav.Settings")
    {
        OpenDataFolderCommand = new RelayCommand(() => MainViewModel.OpenFolder(AppInfo.DataFolder));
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

    public string DataFolder => AppInfo.DataFolder;

    public ICommand OpenDataFolderCommand { get; }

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
