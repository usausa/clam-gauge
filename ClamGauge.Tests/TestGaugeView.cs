namespace ClamGauge.Tests;

using SkiaSharp;
using SkiaSharp.Views.Maui;

internal sealed class TestGaugeView : ClamGaugeView
{
    public const int Size = 300;

    public int Invalidations => ((TestViewHandler)Handler!).Invalidations;

    public void Attach(bool animationsEnabled = true) => Handler = new TestViewHandler { AnimationsEnabled = animationsEnabled };

    public void FinishAnimations()
    {
        var animations = ((TestViewHandler)Handler!).Animations;
        while (animations.FirstOrDefault(static x => !x.HasFinished) is { } animation)
        {
            animation.Tick(16);
        }
    }

    public void Resize() => Arrange(new Rect(0, 0, Size, Size));

    public void Paint(SKPaintSurfaceEventArgs args) => OnPaintSurface(args);

    public SKBitmap Snapshot()
    {
        var info = new SKImageInfo(Size, Size);
        using var surface = SKSurface.Create(info);
        OnPaintSurface(new SKPaintSurfaceEventArgs(surface, info));
        using var image = surface.Snapshot();
        return SKBitmap.FromImage(image);
    }
}
