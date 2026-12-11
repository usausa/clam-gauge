namespace ClamGauge.Layout;

internal readonly struct GaugeMarks
{
    private readonly double start;
    private readonly double maximum;
    private readonly double startUnits;
    private readonly double intervalUnits;
    private readonly int exponent;
    private readonly bool exact;

    public double Interval { get; }

    public int Count { get; }

    public GaugeMarks(double start, double maximum, double interval, int count)
    {
        this.start = start;
        this.maximum = maximum;
        Interval = interval;
        Count = count;
        exact = GaugeDecimal.TryGetUnits(start, interval, count, out startUnits, out intervalUnits, out exponent);
    }

    public double GetValue(int index)
    {
        var value = exact ? GaugeDecimal.Compose(startUnits + (index * intervalUnits), exponent) : GaugeDecimal.Snap(((start / 2) + (index * (Interval / 2))) * 2, Interval);
        return Math.Min(value, maximum);
    }
}
