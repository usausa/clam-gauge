namespace ClamGauge;

public sealed class GaugeRange
{
    public double StartValue { get; set; }

    public double EndValue { get; set; }

    public Color StartColor
    {
        get;
        set => field = value ?? throw new ArgumentNullException(nameof(value));
    } = Colors.Transparent;

    public Color? EndColor { get; set; }
}
