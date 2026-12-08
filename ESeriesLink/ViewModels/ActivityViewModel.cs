using System.Collections.ObjectModel;
using System.Windows;
using System.Windows.Input;
using ESeriesLink.Mvvm;
using ESeriesLink.Services;

namespace ESeriesLink.ViewModels;

/// <summary>What happened in this session: devices found and lost, reservations, errors.</summary>
public sealed class ActivityViewModel : PageViewModel
{
    readonly ActivityLog log;

    public ActivityViewModel(ActivityLog log) : base("Nav.Activity")
    {
        this.log = log;
        log.Entries.CollectionChanged += (_, _) => OnPropertyChanged(nameof(IsEmpty));
        ClearCommand = new RelayCommand(log.Clear, () => log.Entries.Count > 0);
        CopyCommand = new RelayCommand(Copy, () => log.Entries.Count > 0);
        OpenLogsCommand = new RelayCommand(() => MainViewModel.OpenFolder(Log.Folder));
    }

    public ObservableCollection<ActivityEntry> Entries => log.Entries;

    public bool IsEmpty => log.Entries.Count == 0;

    public ICommand ClearCommand { get; }

    public ICommand CopyCommand { get; }

    public ICommand OpenLogsCommand { get; }

    void Copy()
    {
        try
        {
            // Oldest first, as one reads a log
            Clipboard.SetText(string.Join(Environment.NewLine, log.Entries.Reverse().Select(e => e.ToString())));
        }
        catch (System.Runtime.InteropServices.ExternalException ex)
        {
            Log.Warn($"Clipboard: {ex.Message}");
        }
    }
}
