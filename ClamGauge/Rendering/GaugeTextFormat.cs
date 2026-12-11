namespace ClamGauge.Rendering;

using System.Text;

internal sealed class GaugeTextFormat : IEquatable<GaugeTextFormat>
{
    private readonly string? format;
    private readonly CompositeFormat? composite;

    public static GaugeTextFormat Default { get; } = new(null, null);

    public bool IsDefault => ReferenceEquals(this, Default);

    private GaugeTextFormat(string? format, CompositeFormat? composite)
    {
        this.format = format;
        this.composite = composite;
    }

    public static GaugeTextFormat Parse(string? format)
    {
        if (String.IsNullOrEmpty(format))
        {
            return Default;
        }

        if (!format.Contains('{', StringComparison.Ordinal))
        {
            return new GaugeTextFormat(format, null);
        }

        var composite = CompositeFormat.Parse(format);
        if (composite.MinimumArgumentCount > 1)
        {
            throw new FormatException("The composite format can refer only to the value as {0}.");
        }

        return new GaugeTextFormat(null, composite);
    }

    public string Format<T>(T value, IFormatProvider provider)
        where T : IFormattable =>
        composite is null ? value.ToString(format, provider) : String.Format(provider, composite, value);

    public string Format(object? value, IFormatProvider provider)
    {
        if (value is null)
        {
            return String.Empty;
        }

        if (composite is not null)
        {
            return String.Format(provider, composite, value);
        }

        return value is IFormattable formattable ? formattable.ToString(format, provider) : Convert.ToString(value, provider) ?? String.Empty;
    }

    public bool Equals(GaugeTextFormat? other) => (other is not null) && (format == other.format) && (composite?.Format == other.composite?.Format);

    public override bool Equals(object? obj) => (obj is GaugeTextFormat other) && Equals(other);

    public override int GetHashCode() => HashCode.Combine(format, composite?.Format);
}
