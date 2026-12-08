using ESeriesLink.Core.Icom;
using ESeriesLink.Services;
using ESeriesLink.ViewModels;

namespace ESeriesLink.Tests;

public class VoltageHistoryTests
{
    static readonly DateTimeOffset T0 = new(2026, 12, 8, 12, 0, 0, TimeSpan.Zero);

    [Fact]
    public void Keeps_at_most_one_reading_per_interval()
    {
        var history = new VoltageHistory();
        Assert.True(history.Add(T0, 12.6));
        Assert.False(history.Add(T0.AddMilliseconds(400), 12.5));
        Assert.True(history.Add(T0.AddSeconds(1.5), 12.4));
        Assert.Equal(2, history.Samples.Count);
        Assert.Equal(2, history.Revision);
    }

    [Fact]
    public void Drops_readings_older_than_the_span()
    {
        var history = new VoltageHistory();
        for (int i = 0; i <= 12 * 60; i += 2)
            history.Add(T0.AddSeconds(i), 12.0 + i / 10000.0);
        Assert.True(history.Samples[^1].Time - history.Samples[0].Time <= history.Span);
        Assert.Equal(T0.AddMinutes(2), history.Samples[0].Time);
    }

    [Fact]
    public void Min_max_and_clear()
    {
        var history = new VoltageHistory();
        Assert.Null(history.Min);
        history.Add(T0, 12.4);
        history.Add(T0.AddSeconds(2), 11.8);
        history.Add(T0.AddSeconds(4), 12.6);
        Assert.Equal(11.8, history.Min);
        Assert.Equal(12.6, history.Max);
        history.Clear();
        Assert.Empty(history.Samples);
        Assert.Null(history.Max);
    }

    [Fact]
    public void Time_axis_grows_from_two_to_ten_minutes()
    {
        var history = new VoltageHistory();
        Assert.Equal(TimeSpan.FromMinutes(2), history.Shown(T0));
        history.Add(T0, 12.5);
        Assert.Equal(TimeSpan.FromMinutes(2), history.Shown(T0.AddSeconds(30)));
        Assert.Equal(TimeSpan.FromMinutes(5), history.Shown(T0.AddMinutes(5)));
        Assert.Equal(TimeSpan.FromMinutes(10), history.Shown(T0.AddMinutes(30)));
    }

    [Theory]
    [InlineData(new DeviceStatus[0], TrayState.None)]
    [InlineData(new[] { DeviceStatus.Silent }, TrayState.None)]
    [InlineData(new[] { DeviceStatus.Reserved, DeviceStatus.Silent }, TrayState.Reserved)]
    [InlineData(new[] { DeviceStatus.Reserved, DeviceStatus.Free }, TrayState.Free)]
    [InlineData(new[] { DeviceStatus.Free, DeviceStatus.Mine, DeviceStatus.Reserved }, TrayState.Mine)]
    public void Tray_shows_the_most_important_state(DeviceStatus[] statuses, TrayState expected) =>
        Assert.Equal(expected, TrayIcon.StateOf(statuses));
}
