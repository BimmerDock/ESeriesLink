using System.Collections.ObjectModel;
using System.Net;
using System.Windows.Input;
using ESeriesLink.Core.Net;
using ESeriesLink.Localization;
using ESeriesLink.Mvvm;
using ESeriesLink.Services;

namespace ESeriesLink.ViewModels;

/// <summary>A network adapter of this PC, as the network page shows it.</summary>
public sealed record AdapterRow(string Name, string Description, string Address, bool IsLinkLocal, bool IsVirtual, bool IsWireless,
    bool IsSearched)
{
    public string SearchedText => Loc.T(IsSearched ? "Network.Searched" : "Network.NotSearched");
}

/// <summary>The adapters searched on, the addresses asked directly, and help for an ICOM that is not found.</summary>
public sealed class NetworkViewModel : PageViewModel
{
    readonly LinkService link;
    string newAddress = "";
    string? addressError;

    public NetworkViewModel(LinkService link) : base("Nav.Network")
    {
        this.link = link;
        link.AdaptersChanged += Reload;
        RefreshCommand = new RelayCommand(link.RefreshAdapters);
        AddAddressCommand = new RelayCommand(AddAddress, () => newAddress.Trim().Length > 0);
        RemoveAddressCommand = new RelayCommand(p =>
        {
            if (p is not string address)
                return;
            AppSettings.Current.ManualAddresses.Remove(address);
            AppSettings.Save();
            ManualAddresses.Remove(address);
            link.Activity.Add(Ui.ItemStatus.Info, Loc.T("Activity.ManualRemoved", address));
        });
        Reload();
    }

    public ObservableCollection<AdapterRow> Adapters { get; } = [];

    public ObservableCollection<string> ManualAddresses { get; } = new(AppSettings.Current.ManualAddresses);

    public bool HasLinkLocal => Adapters.Any(a => a.IsSearched && a.IsLinkLocal);

    public bool SearchVirtualAdapters
    {
        get => AppSettings.Current.SearchVirtualAdapters;
        set
        {
            if (AppSettings.Current.SearchVirtualAdapters == value)
                return;
            AppSettings.Current.SearchVirtualAdapters = value;
            AppSettings.Save();
            OnPropertyChanged();
            link.RefreshAdapters();
        }
    }

    public string NewAddress
    {
        get => newAddress;
        set
        {
            if (SetProperty(ref newAddress, value))
                AddressError = null;
        }
    }

    public string? AddressError
    {
        get => addressError;
        private set => SetProperty(ref addressError, value);
    }

    public ICommand RefreshCommand { get; }

    public ICommand AddAddressCommand { get; }

    public ICommand RemoveAddressCommand { get; }

    public override void OnNavigatedTo() => Reload();

    protected override void OnLanguageChanged()
    {
        base.OnLanguageChanged();
        Reload();
    }

    void Reload()
    {
        var searched = link.Adapters.Select(a => (a.AdapterId, a.Address)).ToHashSet();
        Adapters.Clear();
        foreach (var a in NetworkAdapters.GetAddresses().OrderByDescending(a => a.IsLinkLocal).ThenBy(a => a.IsVirtual).ThenBy(a => a.AdapterName))
        {
            int prefix = PrefixLength(a.Mask);
            Adapters.Add(new AdapterRow(a.AdapterName, a.Description, $"{a.Address}/{prefix}", a.IsLinkLocal, a.IsVirtual, a.IsWireless,
                searched.Contains((a.AdapterId, a.Address))));
        }
        OnPropertyChanged(nameof(HasLinkLocal));
    }

    void AddAddress()
    {
        string text = newAddress.Trim();
        if (!IPAddress.TryParse(text, out var address) || address.AddressFamily != System.Net.Sockets.AddressFamily.InterNetwork)
        {
            AddressError = Loc.T("Network.Manual.Invalid");
            return;
        }
        text = address.ToString();
        if (!AppSettings.Current.ManualAddresses.Contains(text))
        {
            AppSettings.Current.ManualAddresses.Add(text);
            AppSettings.Save();
            ManualAddresses.Add(text);
            link.Activity.Add(Ui.ItemStatus.Info, Loc.T("Activity.ManualAdded", text));
        }
        NewAddress = "";
        link.Round();
    }

    static int PrefixLength(IPAddress mask) =>
        mask.GetAddressBytes().Sum(b => System.Numerics.BitOperations.PopCount(b));
}
