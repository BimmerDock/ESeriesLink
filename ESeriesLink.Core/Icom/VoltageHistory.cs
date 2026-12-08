namespace ESeriesLink.Core.Icom;

/// <summary>One battery reading.</summary>
public readonly record struct VoltageSample(DateTimeOffset Time, double Volts);

/// <summary>
/// The battery voltage of the last minutes, for the graph on the device card: how far it drops while coding or flashing.
/// At most one reading per <see cref="MinInterval"/> (an ICOM answers every 1.5 s); readings older than
/// <see cref="Span"/> are dropped. A gap (the ICOM did not answer, no car) stays a gap.
/// </summary>
public sealed class VoltageHistory
{
    readonly List<VoltageSample> samples = [];

    public TimeSpan Span { get; init; } = TimeSpan.FromMinutes(10);

    public TimeSpan MinInterval { get; init; } = TimeSpan.FromSeconds(1);

    public IReadOnlyList<VoltageSample> Samples => samples;

    /// <summary>Grows with every change, so a view can tell it has to draw again.</summary>
    public int Revision { get; private set; }

    /// <summary>The shortest time axis of the graph: a fresh history is not squeezed into the right edge of the full span.</summary>
    public TimeSpan MinShown { get; init; } = TimeSpan.FromMinutes(2);

    /// <summary>The time axis of the graph at <paramref name="now"/>: as long as the history, between <see cref="MinShown"/> and <see cref="Span"/>.</summary>
    public TimeSpan Shown(DateTimeOffset now) => samples.Count == 0
        ? MinShown
        : TimeSpan.FromTicks(Math.Clamp((now - samples[0].Time).Ticks, MinShown.Ticks, Span.Ticks));

    public double? Min => samples.Count == 0 ? null : samples.Min(s => s.Volts);

    public double? Max => samples.Count == 0 ? null : samples.Max(s => s.Volts);

    /// <summary>Adds a reading; false when it came too soon after the last one.</summary>
    public bool Add(DateTimeOffset time, double volts)
    {
        if (samples.Count > 0 && time - samples[^1].Time < MinInterval)
            return false;
        samples.Add(new VoltageSample(time, volts));
        int old = samples.FindIndex(s => time - s.Time <= Span);
        if (old > 0)
            samples.RemoveRange(0, old);
        Revision++;
        return true;
    }

    public void Clear()
    {
        if (samples.Count == 0)
            return;
        samples.Clear();
        Revision++;
    }
}
