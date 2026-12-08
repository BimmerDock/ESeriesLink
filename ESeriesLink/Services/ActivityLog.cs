using System.Collections.ObjectModel;
using ESeriesLink.Ui;

namespace ESeriesLink.Services;

/// <summary>One line of the activity page: what was found, reserved, released, and what went wrong.</summary>
public sealed record ActivityEntry(DateTime Time, ItemStatus Status, string Text)
{
    public string TimeText => Time.ToString("HH:mm:ss");

    public override string ToString() => $"{Time:yyyy-MM-dd HH:mm:ss} {Status,-7} {Text}";
}

/// <summary>The activity of this session, newest first; every entry also goes to the log file. Used on the UI thread.</summary>
public sealed class ActivityLog
{
    const int MaxEntries = 500;

    public ObservableCollection<ActivityEntry> Entries { get; } = [];

    public void Add(ItemStatus status, string text)
    {
        Entries.Insert(0, new ActivityEntry(DateTime.Now, status, text));
        while (Entries.Count > MaxEntries)
            Entries.RemoveAt(Entries.Count - 1);
        switch (status)
        {
            case ItemStatus.Error:
                Log.Error(text);
                break;
            case ItemStatus.Warning:
                Log.Warn(text);
                break;
            default:
                Log.Info(text);
                break;
        }
    }

    public void Clear() => Entries.Clear();
}
