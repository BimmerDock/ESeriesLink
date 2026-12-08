using System.Diagnostics;
using System.Windows;
using System.Windows.Input;
using ESeriesLink.Localization;
using ESeriesLink.Mvvm;
using ESeriesLink.Services;

namespace ESeriesLink.ViewModels;

public sealed class MainViewModel : ObservableObject
{
    /// <summary>Below this window width the navigation pane shows icons only.</summary>
    const double CompactBelowWidth = 1000;

    NavItem selected;
    PageViewModel currentPage;
    bool navigationExpanded = AppSettings.Current.NavigationExpanded;
    double availableWidth = double.MaxValue;
    UpdateInfo? update;

    public MainViewModel(LinkService link)
    {
        Link = link;
        Devices = new DevicesViewModel(link);
        TopItems =
        [
            new NavItem("Nav.Devices", "", Devices),
            new NavItem("Nav.Network", "", new NetworkViewModel(link)),
            new NavItem("Nav.Activity", "", new ActivityViewModel(link.Activity)),
        ];
        BottomItems =
        [
            new NavItem("Nav.Settings", "", new SettingsViewModel(link)),
            new NavItem("Nav.About", "", new AboutViewModel()),
        ];
        selected = TopItems[0];
        currentPage = Devices;
        Navigation.Requested += page =>
        {
            if (TopItems.Concat(BottomItems).FirstOrDefault(i => i.Page.GetType() == page) is { } item)
                Selected = item;
        };

        ToggleNavigationCommand = new RelayCommand(() =>
        {
            NavigationExpanded = !NavigationExpanded;
            AppSettings.Current.NavigationExpanded = NavigationExpanded;
        });
        DownloadUpdateCommand = new RelayCommand(() => { if (update != null) OpenUrl(update.Url); });
        DismissUpdateCommand = new RelayCommand(() => Update = null);
        OpenUrlCommand = new RelayCommand(p => { if (p is string url) OpenUrl(url); });

        Loc.Instance.LanguageChanged += (_, _) =>
        {
            OnPropertyChanged(nameof(UpdateText));
            OnPropertyChanged(nameof(IsEnglish));
            OnPropertyChanged(nameof(IsHungarian));
        };
    }

    public LinkService Link { get; }

    public DevicesViewModel Devices { get; }

    public IReadOnlyList<NavItem> TopItems { get; }

    public IReadOnlyList<NavItem> BottomItems { get; }

    /// <summary>The selected navigation entry. Null is ignored: the two lists share one selection.</summary>
    public NavItem? Selected
    {
        get => selected;
        set
        {
            if (value == null || !SetProperty(ref selected, value))
                return;
            CurrentPage = value.Page;
        }
    }

    public PageViewModel CurrentPage
    {
        get => currentPage;
        private set
        {
            if (SetProperty(ref currentPage, value))
                value.OnNavigatedTo();
        }
    }

    public bool NavigationExpanded
    {
        get => navigationExpanded;
        set
        {
            if (SetProperty(ref navigationExpanded, value))
                OnNavigationLayoutChanged();
        }
    }

    /// <summary>Set by the window when its size changes.</summary>
    public double AvailableWidth
    {
        get => availableWidth;
        set
        {
            bool wasCompact = availableWidth < CompactBelowWidth;
            availableWidth = value;
            if (wasCompact != value < CompactBelowWidth)
                OnNavigationLayoutChanged();
        }
    }

    public bool ShowNavigationLabels => navigationExpanded && availableWidth >= CompactBelowWidth;

    public double NavigationWidth => ShowNavigationLabels ? 232 : 56;

    public bool IsEnglish
    {
        get => Loc.Instance.Language == AppLanguage.English;
        set { if (value) SettingsViewModel.SetLanguage(AppLanguage.English); }
    }

    public bool IsHungarian
    {
        get => Loc.Instance.Language == AppLanguage.Hungarian;
        set { if (value) SettingsViewModel.SetLanguage(AppLanguage.Hungarian); }
    }

    public UpdateInfo? Update
    {
        get => update;
        private set
        {
            if (SetProperty(ref update, value))
            {
                OnPropertyChanged(nameof(HasUpdate));
                OnPropertyChanged(nameof(UpdateText));
            }
        }
    }

    public bool HasUpdate => update != null;

    public string UpdateText => update == null ? "" : Loc.T("Update.Available", update.Version.ToString(3), AppInfo.VersionText);

    public string VersionText => $"v{AppInfo.VersionText}";

    public string WebsiteUrl => AppInfo.WebsiteUrl;

    public ICommand ToggleNavigationCommand { get; }

    public ICommand DownloadUpdateCommand { get; }

    public ICommand DismissUpdateCommand { get; }

    public ICommand OpenUrlCommand { get; }

    public async Task CheckForUpdateAsync() => Update = await UpdateChecker.CheckAsync();

    void OnNavigationLayoutChanged()
    {
        OnPropertyChanged(nameof(ShowNavigationLabels));
        OnPropertyChanged(nameof(NavigationWidth));
    }

    public static void OpenUrl(string url)
    {
        try
        {
            Process.Start(new ProcessStartInfo(url) { UseShellExecute = true });
        }
        catch (Exception ex) when (ex is System.ComponentModel.Win32Exception or InvalidOperationException)
        {
            Log.Warn($"Could not open {url}: {ex.Message}");
        }
    }

    public static void OpenFolder(string folder)
    {
        try
        {
            Directory.CreateDirectory(folder);
            Process.Start(new ProcessStartInfo("explorer.exe", $"\"{folder}\"") { UseShellExecute = true });
        }
        catch (Exception ex) when (ex is IOException or UnauthorizedAccessException or System.ComponentModel.Win32Exception)
        {
            MessageBox.Show(Loc.T("Error.OpenFolder", folder), Loc.T("App.Name"), MessageBoxButton.OK, MessageBoxImage.Warning);
        }
    }
}
