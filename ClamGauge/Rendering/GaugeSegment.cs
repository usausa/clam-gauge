namespace ClamGauge.Rendering;

internal readonly record struct GaugeSegment(double StartValue, double EndValue, Color StartColor, Color? EndColor);
