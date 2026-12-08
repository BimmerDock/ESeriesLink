using System.Collections.ObjectModel;
using System.Windows.Input;
using ESeriesLink.Core.Icom;
using ESeriesLink.Localization;
using ESeriesLink.Mvvm;
using ESeriesLink.Services;

namespace ESeriesLink.ViewModels;

/// <summary>The main page: a card for every ICOM found.</summary>
public sealed class DevicesViewModel : PageViewModel
{
    readonly LinkService link;
    readonly Dictionary<IcomDevice, DeviceViewModel> cards = [];

    public DevicesViewModel(LinkService link) : base("Nav.Devices")
    {
        this.link = link;
        link.Directory.Added += OnAdded;
        link.Directory.Changed += OnChanged;
        link.Directory.Removed += OnRemoved;
        link.RoundDone += OnRound;
        link.AdaptersChanged += () => OnPropertyChanged(string.Empty);
        link.OwnershipChanged += OnChanged;

        ToggleSearchCommand = new RelayCommand(() =>
        {
            link.IsSearching = !link.IsSearching;
            OnPropertyChanged(nameof(IsSearching));
            OnPropertyChanged(nameof(SearchText));
        });
        SearchNowCommand = new RelayCommand(link.Round, () => link.IsSearching);
        OpenNetworkCommand = new RelayCommand(Navigation.GoTo<NetworkViewModel>);
    }

    public ObservableCollection<DeviceViewModel> Devices { get; } = [];

    public bool HasDevices => Devices.Count > 0;

    public bool IsSearching => link.IsSearching;

    public string SearchText
    {
        get
        {
            if (!link.IsSearching)
                return Loc.T("Devices.Paused");
            int adapters = link.Adapters.Count;
            int manual = AppSettings.Current.ManualAddresses.Count;
            string text = Loc.T(manual > 0 ? "Devices.SearchingManual" : "Devices.Searching", adapters, manual);
            return link.LastRound is { } last ? $"{text} · {Loc.T("Devices.LastRound", last.ToLocalTime().ToString("HH:mm:ss"))}" : text;
        }
    }

    /// <summary>
    /// A hint when no ICOM can be found the usual way: the ICOM and the PC find each other on 169.254.x.x (automatic
    /// private addresses), so without such an adapter only manual addresses can be asked.
    /// </summary>
    public string? NetworkHint
    {
        get
        {
            if (HasDevices)
                return null;
            if (link.Adapters.Count == 0)
                return Loc.T("Devices.Hint.NoAdapter");
            if (!link.Adapters.Any(a => a.IsLinkLocal) && AppSettings.Current.ManualAddresses.Count == 0)
                return Loc.T("Devices.Hint.NoLinkLocal");
            return null;
        }
    }

    public ICommand ToggleSearchCommand { get; }

    public ICommand SearchNowCommand { get; }

    public ICommand OpenNetworkCommand { get; }

    protected override void OnLanguageChanged()
    {
        base.OnLanguageChanged();
        OnPropertyChanged(string.Empty);
        foreach (var card in Devices)
            card.Refresh();
    }

    void OnAdded(IcomDevice device)
    {
        // Other SLP services (printers, other diagnostic devices) are not shown
        if (!device.IsIcom || cards.ContainsKey(device))
            return;
        var card = new DeviceViewModel(device, link);
        cards[device] = card;
        // Sorted by serial number, so the cards do not jump around between rounds
        int index = 0;
        while (index < Devices.Count && string.Compare(Devices[index].Serial, card.Serial, StringComparison.OrdinalIgnoreCase) < 0)
            index++;
        Devices.Insert(index, card);
        OnPropertyChanged(nameof(HasDevices));
        OnPropertyChanged(nameof(NetworkHint));
    }

    void OnChanged(IcomDevice device)
    {
        if (cards.TryGetValue(device, out var card))
            card.Refresh();
        else
            OnAdded(device);
    }

    void OnRemoved(IcomDevice device)
    {
        if (!cards.Remove(device, out var card))
            return;
        Devices.Remove(card);
        // Moved under its MAC address: the new entry is added by the directory, nothing to tell
        if (link.Directory.Devices.All(d => d.Key != device.Key) && !device.Key.StartsWith("ip:", StringComparison.Ordinal))
            link.Activity.Add(Ui.ItemStatus.Info, Loc.T("Activity.Forgotten", LinkService.Describe(device)));
        OnPropertyChanged(nameof(HasDevices));
        OnPropertyChanged(nameof(NetworkHint));
    }

    void OnRound()
    {
        foreach (var card in Devices)
            card.Refresh();
        OnPropertyChanged(nameof(SearchText));
        OnPropertyChanged(nameof(NetworkHint));
    }
}
