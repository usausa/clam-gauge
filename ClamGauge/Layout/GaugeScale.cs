namespace ClamGauge.Layout;

internal readonly record struct GaugeScale(double MinValue, double MaxValue, float StartAngle, float SweepAngle)
{
    public const int MaxMarkCount = 1000;

    private const double MarkTolerance = 0.001;

    private double HalfSpan => (MaxValue / 2) - (MinValue / 2);

    public float ToAngle(double value)
    {
        var fraction = ((value / 2) - (MinValue / 2)) / HalfSpan;
        return StartAngle + (float)(fraction * SweepAngle);
    }

    public GaugeMarks GetMarks(double interval)
    {
        if (!(interval > 0))
        {
            return default;
        }

        var count = GetMarkCount(interval);
        if (count > MaxMarkCount)
        {
            interval = Widen(interval, count);
            count = GetMarkCount(interval);
        }

        if ((SweepAngle >= 360) && (count > 1) && (GetSteps(interval) - (count - 1) <= MarkTolerance))
        {
            count--;
        }

        return new GaugeMarks(MinValue, MaxValue, interval, (int)count);
    }

    public bool TryGetArc(double startValue, double endValue, out float startAngle, out float sweepAngle)
    {
        var start = Math.Clamp(startValue, MinValue, MaxValue);
        var end = Math.Clamp(endValue, MinValue, MaxValue);
        if (start >= end)
        {
            startAngle = 0;
            sweepAngle = 0;
            return false;
        }

        startAngle = ToAngle(start);
        sweepAngle = ToAngle(end) - startAngle;
        return sweepAngle > 0;
    }

    private double GetSteps(double interval) => HalfSpan / interval * 2;

    private double GetMarkCount(double interval) => Math.Floor(GetSteps(interval) + MarkTolerance) + 1;

    private double Widen(double interval, double count)
    {
        var widened = GaugeDecimal.Multiple(Math.Ceiling(count / (MaxMarkCount - 1)), interval);
        return Double.IsFinite(widened) ? widened : HalfSpan / (MaxMarkCount - 1) * 2;
    }
}
