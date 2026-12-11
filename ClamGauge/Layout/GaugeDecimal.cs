namespace ClamGauge.Layout;

internal static class GaugeDecimal
{
    private const int MantissaDigits = 9;

    private const double MantissaNoise = 1e-14;

    private const double SnapTolerance = 1e-9;

    private const double MaxExactInteger = 9007199254740992;

    private static readonly double[] Powers =
    [
        1e0, 1e1, 1e2, 1e3, 1e4, 1e5, 1e6, 1e7, 1e8, 1e9, 1e10, 1e11,
        1e12, 1e13, 1e14, 1e15, 1e16, 1e17, 1e18, 1e19, 1e20, 1e21, 1e22
    ];

    public static double Multiple(double index, double step) =>
        TryDecomposeShort(step, out var mantissa, out var exponent) ? Compose(index * mantissa, exponent) : index * step;

    public static bool TryGetUnits(double start, double step, int count, out double startUnits, out double stepUnits, out int exponent)
    {
        startUnits = 0;
        stepUnits = 0;
        exponent = 0;
        if (!TryDecomposeShort(step, out var stepMantissa, out var stepExponent))
        {
            return false;
        }

        var startMantissa = 0d;
        var startExponent = stepExponent;
        if ((Math.Abs(start) > 0) && !TryDecomposeShort(Math.Abs(start), out startMantissa, out startExponent))
        {
            return false;
        }

        exponent = Math.Min(startExponent, stepExponent);
        if ((startExponent - exponent >= Powers.Length) || (stepExponent - exponent >= Powers.Length))
        {
            return false;
        }

        startUnits = (start < 0 ? -startMantissa : startMantissa) * Powers[startExponent - exponent];
        stepUnits = stepMantissa * Powers[stepExponent - exponent];
        return Math.Abs(startUnits) + (stepUnits * Math.Max(count - 1, 0)) <= MaxExactInteger;
    }

    public static double Compose(double mantissa, int exponent) => exponent >= 0 ? mantissa * Pow10(exponent) : mantissa / Pow10(-exponent);

    public static double Snap(double value, double step) => Math.Abs(value) <= step * SnapTolerance ? 0 : value;

    private static bool TryDecomposeShort(double value, out double mantissa, out int exponent)
    {
        if (!Double.IsFinite(value) || (value <= 0))
        {
            mantissa = 0;
            exponent = 0;
            return false;
        }

        var (raw, power) = Decompose(value);
        for (var digits = 0; digits <= MantissaDigits; digits++)
        {
            var scaled = raw * Powers[digits];
            var rounded = Math.Round(scaled);
            if (Math.Abs(scaled - rounded) <= scaled * MantissaNoise)
            {
                mantissa = rounded;
                exponent = power - digits;
                return true;
            }
        }

        mantissa = 0;
        exponent = 0;
        return false;
    }

    private static (double Mantissa, int Exponent) Decompose(double value)
    {
        var exponent = (int)Math.Floor(Math.Log10(value));
        var mantissa = Compose(value, -exponent);
        if (mantissa >= 10)
        {
            return (mantissa / 10, exponent + 1);
        }

        return mantissa < 1 ? (mantissa * 10, exponent - 1) : (mantissa, exponent);
    }

    private static double Pow10(int exponent) => exponent < Powers.Length ? Powers[exponent] : Math.Pow(10, exponent);
}
