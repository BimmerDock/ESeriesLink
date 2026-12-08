using System.Windows;
using System.Windows.Media;
using ESeriesLink.Core.Icom;

namespace ESeriesLink.Ui;

/// <summary>
/// A small line graph of the battery voltage of the last minutes, with the warning levels (12.5 V and 12.0 V) as dashed
/// lines. The time axis ends now and grows with the history (2 to 10 minutes), so the line fills the width from the start.
/// </summary>
public sealed class VoltageGraph : FrameworkElement
{
    public static readonly DependencyProperty HistoryProperty = DependencyProperty.Register(nameof(History), typeof(VoltageHistory),
        typeof(VoltageGraph), new FrameworkPropertyMetadata(null, FrameworkPropertyMetadataOptions.AffectsRender));

    /// <summary>Bound to the history's revision, so the graph is drawn again when a reading comes.</summary>
    public static readonly DependencyProperty RevisionProperty = DependencyProperty.Register(nameof(Revision), typeof(int),
        typeof(VoltageGraph), new FrameworkPropertyMetadata(0, FrameworkPropertyMetadataOptions.AffectsRender));

    public static readonly DependencyProperty LineBrushProperty = DependencyProperty.Register(nameof(LineBrush), typeof(Brush),
        typeof(VoltageGraph), new FrameworkPropertyMetadata(Brushes.Gray, FrameworkPropertyMetadataOptions.AffectsRender));

    public static readonly DependencyProperty GridBrushProperty = DependencyProperty.Register(nameof(GridBrush), typeof(Brush),
        typeof(VoltageGraph), new FrameworkPropertyMetadata(Brushes.Gray, FrameworkPropertyMetadataOptions.AffectsRender));

    public static readonly DependencyProperty LowBrushProperty = DependencyProperty.Register(nameof(LowBrush), typeof(Brush),
        typeof(VoltageGraph), new FrameworkPropertyMetadata(Brushes.Orange, FrameworkPropertyMetadataOptions.AffectsRender));

    public static readonly DependencyProperty CriticalBrushProperty = DependencyProperty.Register(nameof(CriticalBrush), typeof(Brush),
        typeof(VoltageGraph), new FrameworkPropertyMetadata(Brushes.Red, FrameworkPropertyMetadataOptions.AffectsRender));

    public VoltageHistory? History
    {
        get => (VoltageHistory?)GetValue(HistoryProperty);
        set => SetValue(HistoryProperty, value);
    }

    public int Revision
    {
        get => (int)GetValue(RevisionProperty);
        set => SetValue(RevisionProperty, value);
    }

    public Brush LineBrush
    {
        get => (Brush)GetValue(LineBrushProperty);
        set => SetValue(LineBrushProperty, value);
    }

    public Brush GridBrush
    {
        get => (Brush)GetValue(GridBrushProperty);
        set => SetValue(GridBrushProperty, value);
    }

    public Brush LowBrush
    {
        get => (Brush)GetValue(LowBrushProperty);
        set => SetValue(LowBrushProperty, value);
    }

    public Brush CriticalBrush
    {
        get => (Brush)GetValue(CriticalBrushProperty);
        set => SetValue(CriticalBrushProperty, value);
    }

    /// <summary>A reading more than this after the previous one starts a new piece of line (the ICOM did not answer).</summary>
    static readonly TimeSpan Gap = TimeSpan.FromSeconds(10);

    protected override void OnRender(DrawingContext dc)
    {
        double width = ActualWidth, height = ActualHeight;
        if (width < 4 || height < 4)
            return;
        // Transparent background: the tooltip works over the whole area
        dc.DrawRectangle(Brushes.Transparent, null, new Rect(0, 0, width, height));
        dc.DrawLine(new Pen(GridBrush, 1), new Point(0, height - 0.5), new Point(width, height - 0.5));

        var history = History;
        if (history == null || history.Samples.Count == 0)
            return;

        // The range always shows both warning levels, and some room above and below the readings
        double min = Math.Min(history.Min!.Value, IcomDevice.CriticalVoltage - 0.1) - 0.05;
        double max = Math.Max(history.Max!.Value, IcomDevice.LowVoltage + 0.1) + 0.05;
        const double pad = 2;
        double Y(double volts) => pad + (max - volts) / (max - min) * (height - 2 * pad);

        DrawLevel(dc, LowBrush, Y(IcomDevice.LowVoltage), width);
        DrawLevel(dc, CriticalBrush, Y(IcomDevice.CriticalVoltage), width);

        var end = DateTimeOffset.UtcNow;
        var shown = history.Shown(end);
        var start = end - shown;
        double X(DateTimeOffset time) => Math.Clamp((time - start).TotalSeconds / shown.TotalSeconds, 0, 1) * width;

        var geometry = new StreamGeometry();
        using (var context = geometry.Open())
        {
            VoltageSample? previous = null;
            foreach (var sample in history.Samples)
            {
                var point = new Point(X(sample.Time), Y(sample.Volts));
                if (previous == null || sample.Time - previous.Value.Time > Gap)
                    context.BeginFigure(point, false, false);
                else
                    context.LineTo(point, true, true);
                previous = sample;
            }
        }
        geometry.Freeze();
        dc.DrawGeometry(null, new Pen(LineBrush, 1.75) { LineJoin = PenLineJoin.Round }, geometry);

        // The latest reading as a dot, so a single reading is visible too
        var last = history.Samples[^1];
        dc.DrawEllipse(LineBrush, null, new Point(X(last.Time), Y(last.Volts)), 2.5, 2.5);
    }

    static void DrawLevel(DrawingContext dc, Brush brush, double y, double width)
    {
        var pen = new Pen(brush, 1) { DashStyle = new DashStyle([3, 3], 0) };
        dc.DrawLine(pen, new Point(0, Math.Round(y) + 0.5), new Point(width, Math.Round(y) + 0.5));
    }
}
