using System.Runtime.InteropServices;
using System.Windows;
using System.Windows.Controls;
using System.Windows.Controls.Primitives;
using System.Windows.Interop;
using System.Windows.Media;
using System.Windows.Media.Imaging;
using ESeriesLink.Localization;
using ESeriesLink.Ui;
using ESeriesLink.ViewModels;
using Forms = System.Windows.Forms;

namespace ESeriesLink.Services;

/// <summary>The state the tray icon shows, the most important one of all ICOMs.</summary>
public enum TrayState
{
    /// <summary>No ICOM answers.</summary>
    None,
    /// <summary>Reserved by another program or PC, none free.</summary>
    Reserved,
    /// <summary>At least one free ICOM.</summary>
    Free,
    /// <summary>At least one ICOM reserved by this app.</summary>
    Mine,
}

/// <summary>
/// The icon in the notification area: its dot shows the state (yours violet, free green, someone else's red, none grey),
/// the tooltip names the ICOMs, a click opens the window and the right-click menu reserves, releases and quits. It also
/// shows the Windows notifications of the activity log (as balloon tips, which Windows 10 / 11 shows as notifications).
/// </summary>
public sealed class TrayIcon : IDisposable
{
    readonly MainWindow window;
    readonly DevicesViewModel devices;
    readonly Forms.NotifyIcon notifyIcon;
    readonly Dictionary<TrayState, (System.Drawing.Icon Icon, IntPtr Handle)> icons = [];
    TrayState? shown;

    public TrayIcon(MainWindow window, DevicesViewModel devices, LinkService link)
    {
        this.window = window;
        this.devices = devices;
        notifyIcon = new Forms.NotifyIcon { Visible = true };
        notifyIcon.MouseClick += (_, e) =>
        {
            if (e.Button == Forms.MouseButtons.Right)
                ShowMenu();
            else if (e.Button == Forms.MouseButtons.Left)
                window.ShowFromTray();
        };
        notifyIcon.BalloonTipClicked += (_, _) => window.ShowFromTray();
        link.RoundDone += Update;
        link.OwnershipChanged += _ => Update();
        link.Activity.Notify += OnNotify;
        Loc.Instance.LanguageChanged += (_, _) => Update();
        Update();
    }

    public static TrayState StateOf(IEnumerable<DeviceStatus> statuses)
    {
        var list = statuses.ToList();
        return list.Contains(DeviceStatus.Mine) ? TrayState.Mine
            : list.Contains(DeviceStatus.Free) ? TrayState.Free
            : list.Contains(DeviceStatus.Reserved) ? TrayState.Reserved
            : TrayState.None;
    }

    public void Update()
    {
        var cards = devices.Devices.ToList();
        var state = StateOf(cards.Select(c => c.Status));
        if (state != shown)
        {
            notifyIcon.Icon = IconFor(state);
            shown = state;
        }
        string text = cards.Count == 0
            ? Loc.T("Tray.NoIcom")
            : string.Join(Environment.NewLine, cards.Select(c => $"{c.Serial ?? c.Title}: {c.StatusText}"));
        // The tooltip of a tray icon holds at most 127 characters
        string tooltip = Loc.T("App.Name") + Environment.NewLine + text;
        notifyIcon.Text = tooltip.Length <= 127 ? tooltip : tooltip[..126] + "…";
    }

    /// <summary>A notice once, when the window first goes to the tray: closing does not quit any more.</summary>
    public void ShowTrayNotice() =>
        notifyIcon.ShowBalloonTip(5000, Loc.T("Tray.Notice.Title"), Loc.T("Tray.Notice.Text"), Forms.ToolTipIcon.Info);

    void OnNotify(ActivityEntry entry)
    {
        // The window in front already shows it
        if (!AppSettings.Current.Notifications || (window.IsVisible && window.IsActive && window.WindowState != WindowState.Minimized))
            return;
        var icon = entry.Status switch
        {
            ItemStatus.Error => Forms.ToolTipIcon.Error,
            ItemStatus.Warning => Forms.ToolTipIcon.Warning,
            _ => Forms.ToolTipIcon.Info,
        };
        notifyIcon.ShowBalloonTip(8000, Loc.T("App.Name"), entry.Text, icon);
    }

    void ShowMenu()
    {
        var menu = new ContextMenu();
        var open = new MenuItem { Header = Loc.T("Tray.Open"), FontWeight = FontWeights.SemiBold };
        open.Click += (_, _) => window.ShowFromTray();
        menu.Items.Add(open);
        menu.Items.Add(new Separator());

        if (devices.Devices.Count == 0)
            menu.Items.Add(new MenuItem { Header = Loc.T("Tray.NoIcom"), IsEnabled = false });
        foreach (var card in devices.Devices)
        {
            string name = $"{card.Title} {card.Serial}".Trim();
            menu.Items.Add(new MenuItem { Header = $"{name}: {card.StatusText}", IsEnabled = false });
            if (card.ShowReserve)
                menu.Items.Add(CommandItem(Loc.T("Tray.Reserve", name), card.ReserveCommand));
            if (card.ShowRelease)
                menu.Items.Add(CommandItem(Loc.T("Tray.Release", name), card.ReleaseCommand));
        }

        menu.Items.Add(new Separator());
        var exit = new MenuItem { Header = Loc.T("Tray.Exit") };
        exit.Click += (_, _) => window.ExitFromTray();
        menu.Items.Add(exit);

        // A menu of a tray icon only closes on a click elsewhere when its app is in the foreground
        SetForegroundWindow(new WindowInteropHelper(window).EnsureHandle());
        menu.Placement = PlacementMode.MousePoint;
        menu.IsOpen = true;
    }

    static MenuItem CommandItem(string header, System.Windows.Input.ICommand command)
    {
        var item = new MenuItem { Header = header, Command = command };
        item.IsEnabled = command.CanExecute(null);
        return item;
    }

    /// <summary>The app icon with a dot of the state's colour in the lower right corner, at the size of the tray.</summary>
    System.Drawing.Icon IconFor(TrayState state)
    {
        if (icons.TryGetValue(state, out var cached))
            return cached.Icon;
        int size = Math.Max(16, Forms.SystemInformation.SmallIconSize.Width);
        var color = state switch
        {
            TrayState.Mine => Color.FromRgb(0x7C, 0x3A, 0xED),
            TrayState.Free => Color.FromRgb(0x16, 0xA3, 0x4A),
            TrayState.Reserved => Color.FromRgb(0xD1, 0x34, 0x38),
            _ => Color.FromRgb(0x8A, 0x8A, 0x8A),
        };
        var visual = new DrawingVisual();
        using (var dc = visual.RenderOpen())
        {
            var logo = new BitmapImage(new Uri("pack://application:,,,/Assets/icon_64.png"));
            dc.DrawImage(logo, new Rect(0, 0, size, size));
            double radius = size * 0.24;
            var center = new Point(size - radius - 0.5, size - radius - 0.5);
            dc.DrawEllipse(new SolidColorBrush(Color.FromRgb(0x1F, 0x1F, 0x1F)), null, center, radius + size * 0.07, radius + size * 0.07);
            dc.DrawEllipse(new SolidColorBrush(color), null, center, radius, radius);
        }
        var bitmap = new RenderTargetBitmap(size, size, 96, 96, PixelFormats.Pbgra32);
        bitmap.Render(visual);
        var encoder = new PngBitmapEncoder();
        encoder.Frames.Add(BitmapFrame.Create(bitmap));
        using var stream = new MemoryStream();
        encoder.Save(stream);
        stream.Position = 0;
        using var gdi = new System.Drawing.Bitmap(stream);
        IntPtr handle = gdi.GetHicon();
        var icon = System.Drawing.Icon.FromHandle(handle);
        icons[state] = (icon, handle);
        return icon;
    }

    public void Dispose()
    {
        notifyIcon.Visible = false;
        notifyIcon.Dispose();
        foreach (var (icon, handle) in icons.Values)
        {
            icon.Dispose();
            DestroyIcon(handle);
        }
        icons.Clear();
    }

    [DllImport("user32.dll")]
    static extern bool SetForegroundWindow(IntPtr window);

    [DllImport("user32.dll")]
    static extern bool DestroyIcon(IntPtr icon);
}
