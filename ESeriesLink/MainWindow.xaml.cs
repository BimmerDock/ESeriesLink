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
    bool closingChecked;

    public MainWindow()
    {
        InitializeComponent();
        link = new LinkService(Dispatcher);
        viewModel = new MainViewModel(link);
        DataContext = viewModel;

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

    protected override async void OnClosing(CancelEventArgs e)
    {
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
                    return;
                closingChecked = true;
                Close();
                return;
            }
            if (own.Count > 0)
                Log.Info($"Closing with {own.Count} ICOM(s) still reserved by this app");
        }

        AppSettings.Current.Window = WindowPlacement.Capture(this);
        AppSettings.Save();
        link.Dispose();
        base.OnClosing(e);
    }
}
