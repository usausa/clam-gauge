namespace ClamGauge.Rendering;

using SkiaSharp;

internal readonly record struct GaugeShaderKey(float X, float Y, float Size, float Sweep, SKColor StartColor, SKColor EndColor);
