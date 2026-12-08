using System.ComponentModel;
using System.Windows;
using ESeriesLink.Localization;
using ESeriesLink.Services;
using ESeriesLink.ViewModels;

namespace ESeriesLink;

public partial class MainWindow : Window
{
    readonly LinkService link;
    readonly MainViewModel viewModel;
    readonly TrayIcon tray;
    bool closingChecked;
    /// <summary>Quitting for real (tray menu, Windows shutdown), not just closing the window into the tray.</summary>
    bool exiting;

    /// <summary>Windows is shutting down or the user logs off: close at once, without questions.</summary>
    public bool SessionEnding { get; set; }

    public MainWindow()
    {
        InitializeComponent();
        link = new LinkService(Dispatcher);
        viewModel = new MainViewModel(link);
        DataContext = viewModel;
        tray = new TrayIcon(this, viewModel.Devices, link);

        // Size and position from the last session, limited to what the current screens offer
        WindowPlacement.Apply(this, AppSettings.Current.Window);
        SourceInitialized += (_, _) => WindowPlacement.EnsureOnScreen(this);
        SizeChanged += (_, _) => viewModel.AvailableWidth = ActualWidth;
        // The two navigation lists share one selection: the list without the page must show nothing selected
        viewModel.PropertyChanged += (_, e) =>
        {
            if (e.PropertyName != nameof(MainViewModel.Selected))
                return;
            foreach (var list in new[] { TopNav, BottomNav })
            {
                if (!list.Items.Contains(viewModel.Selected))
                    list.SelectedIndex = -1;
            }
        };
        Loaded += async (_, _) =>
        {
            viewModel.AvailableWidth = ActualWidth;
            link.Start();
            await viewModel.CheckForUpdateAsync();
        };
    }

    /// <summary>Brings the window back from the tray (or from behind other windows).</summary>
    public void ShowFromTray()
    {
        Show();
        if (WindowState == WindowState.Minimized)
            WindowState = WindowState.Normal;
        Activate();
    }

    /// <summary>Quits from the tray menu, with the question about the reserved ICOMs.</summary>
    public void ExitFromTray()
    {
        exiting = true;
        if (link.OwnReserved().Count > 0 && AppSettings.Current.ExitRelease == ExitReleaseAction.Ask)
            ShowFromTray();
        Close();
    }

    protected override async void OnClosing(CancelEventArgs e)
    {
        if (!exiting && !SessionEnding && AppSettings.Current.CloseToTray)
        {
            // Keeps searching and keeps the reservations in the notification area
            e.Cancel = true;
            AppSettings.Current.Window = WindowPlacement.Capture(this);
            AppSettings.Save();
            Hide();
            if (!AppSettings.Current.TrayNoticeShown)
            {
                tray.ShowTrayNotice();
                AppSettings.Current.TrayNoticeShown = true;
                AppSettings.Save();
            }
            return;
        }
        if (SessionEnding)
        {
            closingChecked = true;
            if (link.OwnReserved().Count > 0)
                Log.Info("Windows is shutting down with ICOM(s) still reserved by this app");
        }
        if (!closingChecked)
        {
            // The ICOM keeps a reservation after the app is gone: nobody else could use it until it is released
            var own = link.OwnReserved();
            var action = own.Count == 0 ? ExitReleaseAction.Keep : AppSettings.Current.ExitRelease;
            if (action == ExitReleaseAction.Ask)
            {
                string list = string.Join(Environment.NewLine, own.Select(d => "• " + LinkService.Describe(d) + $" ({d.Address})"));
                var answer = MessageBox.Show(this, Loc.T("Exit.Release", own.Count, list), Loc.T("App.Name"), MessageBoxButton.YesNoCancel,
                    MessageBoxImage.Question);
                if (answer == MessageBoxResult.Cancel)
                {
                    e.Cancel = true;
                    exiting = false;
                    return;
                }
                action = answer == MessageBoxResult.Yes ? ExitReleaseAction.Release : ExitReleaseAction.Keep;
            }
            if (action == ExitReleaseAction.Release)
            {
                // Closed again once the releases are done
                e.Cancel = true;
                IsEnabled = false;
                Cursor = System.Windows.Input.Cursors.Wait;
                var failed = new List<string>();
                foreach (var device in own)
                {
                    if (!(await link.ReleaseAsync(device)).Success)
                        failed.Add(LinkService.Describe(device));
                }
                Cursor = null;
                IsEnabled = true;
                if (failed.Count > 0 && MessageBox.Show(this, Loc.T("Exit.ReleaseFailed", string.Join(", ", failed)), Loc.T("App.Name"),
                        MessageBoxButton.OKCancel, MessageBoxImage.Warning) != MessageBoxResult.OK)
                {
                    exiting = false;
                    return;
                }
                closingChecked = true;
                Close();
                return;
            }
            if (own.Count > 0)
                Log.Info($"Closing with {own.Count} ICOM(s) still reserved by this app");
        }

        if (IsVisible)
            AppSettings.Current.Window = WindowPlacement.Capture(this);
        AppSettings.Save();
        tray.Dispose();
        link.Dispose();
        base.OnClosing(e);
    }
}
