namespace ClamGauge.Rendering;

using SkiaSharp;

internal sealed class GaugeShaderSlot : IDisposable
{
    private GaugeShaderKey key;
    private SKShader? shader;

    public void Dispose()
    {
        shader?.Dispose();
        shader = null;
    }

    public SKShader? Find(GaugeShaderKey value) => (shader is not null) && (key == value) ? shader : null;

    public SKShader Store(GaugeShaderKey value, SKShader created)
    {
        shader?.Dispose();
        key = value;
        shader = created;
        return created;
    }
}
