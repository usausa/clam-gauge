namespace ClamGauge.Tests.Rendering;

using SkiaSharp;
using SkiaSharp.Views.Maui;

public sealed class GaugeRendererTests
{
    private const int Size = 300;

    [Fact]
    public void LabelsPreferTheFormatterThenTheConverterThenTheFormat()
    {
        // Arrange
        using var renderer = new GaugeRenderer("sans-serif");
        using var view = new ClamGaugeView();
        view.LabelFormat = "{0:N0}%";

        // Act & Assert
        Assert.Equal("40%", renderer.FormatLabel(view.CreateRenderState(), 40));

        // Act & Assert
        view.LabelConverter = new CompassConverter();
        Assert.Equal("E", renderer.FormatLabel(view.CreateRenderState(), 90));
        Assert.Equal(String.Empty, renderer.FormatLabel(view.CreateRenderState(), 45));
        Assert.Equal(1.5.ToString(CultureInfo.CurrentCulture), renderer.FormatLabel(view.CreateRenderState(), 1500));
        Assert.Equal(String.Empty, renderer.FormatLabel(view.CreateRenderState(), -1));
        Assert.Equal(String.Empty, renderer.FormatLabel(view.CreateRenderState(), -2));

        // Act & Assert
        view.LabelFormatter = static value => $"<{value.ToString(CultureInfo.InvariantCulture)}>";
        Assert.Equal("<90>", renderer.FormatLabel(view.CreateRenderState(), 90));
    }

    [Fact]
    public void CenterValueIsTheDisplayedValueInTheFormat()
    {
        // Arrange
        var culture = CultureInfo.CurrentCulture;
        CultureInfo.CurrentCulture = CultureInfo.InvariantCulture;
        try
        {
            using var renderer = new GaugeRenderer("sans-serif");
            using var view = new ClamGaugeView();
            view.MaxValue = 2000;
            view.Value = 1013.4;

            // Act & Assert
            Assert.Equal("1,013.4", renderer.FormatValue(view.CreateRenderState()));

            // Act & Assert
            view.ValueFormat = "{0:N0}";
            Assert.Equal("1,013", renderer.FormatValue(view.CreateRenderState()));
        }
        finally
        {
            CultureInfo.CurrentCulture = culture;
        }
    }

    [Fact]
    public void FormatsWithABraceAreCompositeAndOthersAreFormatStrings()
    {
        // Arrange
        var culture = CultureInfo.CurrentCulture;
        CultureInfo.CurrentCulture = CultureInfo.InvariantCulture;
        try
        {
            using var renderer = new GaugeRenderer("sans-serif");
            using var view = new ClamGaugeView();
            view.MaxValue = 2000;
            view.Value = 1013.4;
            view.LabelFormat = "N1";
            view.ValueFormat = "{0:N0} hPa";

            // Act & Assert
            Assert.Equal("40.0", renderer.FormatLabel(view.CreateRenderState(), 40));
            Assert.Equal("1,013 hPa", renderer.FormatValue(view.CreateRenderState()));

            // Act & Assert
            view.ValueFormat = String.Empty;
            Assert.Equal("1013.4", renderer.FormatValue(view.CreateRenderState()));
        }
        finally
        {
            CultureInfo.CurrentCulture = culture;
        }
    }

    [Fact]
    public void ValuesRoundingToZeroHaveNoMinusSign()
    {
        // Arrange
        var culture = CultureInfo.CurrentCulture;
        CultureInfo.CurrentCulture = CultureInfo.InvariantCulture;
        try
        {
            using var renderer = new GaugeRenderer("sans-serif");
            using var view = new ClamGaugeView();
            view.MinValue = -100;
            view.Value = -0.04;
            view.LabelFormat = "N1";

            // Act & Assert
            Assert.Equal("0.0", renderer.FormatValue(view.CreateRenderState()));
            Assert.Equal("0.0", renderer.FormatLabel(view.CreateRenderState(), -0.04));
            Assert.Equal("0.0", renderer.FormatLabel(view.CreateRenderState(), Double.NegativeZero));

            // Act & Assert
            view.Value = -0.06;
            Assert.Equal("-0.1", renderer.FormatValue(view.CreateRenderState()));

            // Act & Assert
            view.ValueFormat = "{0:N0} km/h";
            view.Value = -0.4;
            Assert.Equal("0 km/h", renderer.FormatValue(view.CreateRenderState()));
        }
        finally
        {
            CultureInfo.CurrentCulture = culture;
        }
    }

    [Fact]
    public void PivotHighlightIsLighterWithTheSameAlpha()
    {
        // Act & Assert
        Assert.Equal(new SKColor(255, 90, 80), GaugeRenderer.GetPivotHighlight(new SKColor(0xCC, 0x28, 0x28)));
        Assert.Equal(new SKColor(80, 50, 40, 128), GaugeRenderer.GetPivotHighlight(new SKColor(0, 0, 0, 128)));
        Assert.Equal(0, GaugeRenderer.GetPivotHighlight(SKColors.Transparent).Alpha);
    }

    [Fact]
    public void RangeColorsAreTakenAtTheVisibleEnds()
    {
        // Arrange
        var scale = new GaugeScale(0, 100, 225, 270);
        var red = Colors.Red.ToSKColor();
        var blue = Colors.Blue.ToSKColor();

        // Act & Assert
        Assert.Equal((new SKColor(170, 0, 85), new SKColor(85, 0, 170)), GaugeRenderer.GetRangeColors(new GaugeRange { StartValue = -100, EndValue = 200, StartColor = Colors.Red, EndColor = Colors.Blue }.Segment, scale));
        Assert.Equal((red, blue), GaugeRenderer.GetRangeColors(new GaugeRange { StartValue = 20, EndValue = 80, StartColor = Colors.Red, EndColor = Colors.Blue }.Segment, scale));
        Assert.Equal((red, blue), GaugeRenderer.GetRangeColors(new GaugeRange { StartValue = Double.NegativeInfinity, EndValue = Double.PositiveInfinity, StartColor = Colors.Red, EndColor = Colors.Blue }.Segment, scale));
        Assert.Equal((new SKColor(128, 0, 128), new SKColor(128, 0, 128)), GaugeRenderer.GetRangeColors(new GaugeRange { StartValue = Double.MinValue, EndValue = Double.MaxValue, StartColor = Colors.Red, EndColor = Colors.Blue }.Segment, scale));
        Assert.Equal((red, red), GaugeRenderer.GetRangeColors(new GaugeRange { StartValue = -100, EndValue = 200, StartColor = Colors.Red }.Segment, scale));
    }

    [Fact]
    public void RenderDrawsEveryPartWithoutError()
    {
        // Arrange
        var views = new[]
        {
            new ClamGaugeView { Value = 60, GaugeBackgroundStartColor = Colors.Navy, GaugeBackgroundEndColor = Colors.White, BezelInnerThickness = 3, Unit = "km/h" },
            new ClamGaugeView { Value = 30, GaugeBackgroundStartColor = Colors.Black, Unit = "%", UnitPosition = GaugeUnitPosition.Right, LabelFormat = "{0:N0}%" },
            new ClamGaugeView { Value = 270, MaxValue = 360, StartAngle = 0, SweepAngle = 360, ValueVisible = false, LabelInterval = 90, LabelConverter = new CompassConverter(), AnimationDuration = 0 },
            new ClamGaugeView { Value = 7, MaxValue = 8, StartAngle = -150, MinorTickInterval = 0.25, MajorTickInterval = 1, LabelInterval = 2, LabelFormatter = static value => $"{value:N0}k" }
        };
        views[0].Ranges.Add(new GaugeRange { StartValue = 0, EndValue = 80, StartColor = Colors.Green, EndColor = Colors.Yellow });
        views[0].Ranges.Add(new GaugeRange { StartValue = 80, EndValue = 140, StartColor = Colors.Orange });
        views[0].Ranges.Add(new GaugeRange { StartValue = 140, EndValue = 400, StartColor = Colors.Red });

        // Act & Assert
        foreach (var view in views)
        {
            using var bitmap = Render(view);
            Assert.NotEqual(0, bitmap.GetPixel(Size / 2, Size / 2).Alpha);
        }

        using var renderer = new GaugeRenderer("sans-serif");
        using var surface = SKSurface.Create(new SKImageInfo(Size, Size));
        renderer.Render(surface.Canvas, 0, 0, views[0].CreateRenderState());
        surface.Canvas.Scale(2.625f);
        renderer.Render(surface.Canvas, Size / 2.625f, Size / 2.625f, views[1].CreateRenderState());
    }

    [Theory]
    [InlineData(0, 0)]
    [InlineData(1, 0)]
    [InlineData(0, 1)]
    [InlineData(4, 2)]
    public void BackgroundStaysInsideTheDialAtAnyBezelThickness(double outer, double inner)
    {
        // Arrange
        using var view = new ClamGaugeView();
        view.GaugeBackgroundStartColor = Colors.Navy;
        view.BezelOuterThickness = outer;
        view.BezelInnerThickness = inner;

        // Act
        using var bitmap = Render(view);

        // Assert
        Assert.NotEqual(0, bitmap.GetPixel(Size / 2, 0).Alpha);
        Assert.Equal(0, bitmap.GetPixel((Size / 2) + 20, 0).Alpha);
        Assert.Equal(0, bitmap.GetPixel(0, (Size / 2) + 20).Alpha);
    }

    [Fact]
    public void NothingIsDrawnWithoutAScaleOrARadius()
    {
        // Arrange
        using var view = new ClamGaugeView();
        view.Value = 50;
        view.GaugeBackgroundStartColor = Colors.Black;
        using var renderer = new GaugeRenderer(view.FontFamily);
        using var surface = SKSurface.Create(new SKImageInfo(Size, Size));
        renderer.Render(surface.Canvas, Size, Size, view.CreateRenderState());

        // Act
        view.MaxValue = view.MinValue;
        renderer.Render(surface.Canvas, Size, Size, view.CreateRenderState());

        // Assert
        Assert.True(IsBlank(surface));

        // Act
        view.MaxValue = 100;
        view.BezelOuterThickness = Size;
        renderer.Render(surface.Canvas, Size, Size, view.CreateRenderState());

        // Assert
        Assert.True(IsBlank(surface));
    }

    [Fact]
    public void ZeroThicknessesAndEmptyArcsDrawNothing()
    {
        // Arrange
        using var view = new ClamGaugeView();
        view.BezelOuterThickness = 0;
        view.BezelInnerThickness = 0;
        view.ArcInnerExtent = 0.8;
        view.ArcOuterExtent = 0.8;
        view.MajorTickThickness = 0;
        view.MinorTickThickness = 0;
        view.LabelInterval = 0;
        view.ValueVisible = false;
        view.NeedleLeftColor = Colors.Transparent;
        view.NeedleRightColor = Colors.Transparent;
        view.PivotColor = Colors.Transparent;

        // Act
        using var empty = Render(view);
        view.ArcInnerExtent = 0.9;
        using var inverted = Render(view);
        view.Ranges.Add(new GaugeRange { StartValue = 0, EndValue = 50, StartColor = Colors.Red, EndColor = Colors.Blue });
        using var ranged = Render(view);

        // Assert
        Assert.True(IsBlank(empty));
        Assert.True(IsBlank(inverted));
        Assert.True(IsBlank(ranged));
    }

    [Theory]
    [InlineData(Double.NaN)]
    [InlineData(Double.PositiveInfinity)]
    [InlineData(Double.NegativeInfinity)]
    public void NonFiniteValuesDrawNoNeedleAndNoValue(double value)
    {
        // Arrange
        using var view = new ClamGaugeView();
        view.Value = value;
        view.Unit = "km/h";
        using var empty = new ClamGaugeView();
        empty.ValueVisible = false;
        empty.NeedleLeftColor = Colors.Transparent;
        empty.NeedleRightColor = Colors.Transparent;

        // Act
        using var drawn = Render(view);
        using var expected = Render(empty);

        // Assert
        Assert.Equal(expected.Pixels, drawn.Pixels);
    }

    [Fact]
    public void TextIsShapedByTheFontResolverOnceForRepeatedFrames()
    {
        // Arrange
        using var view = new ClamGaugeView();
        view.Value = 60;
        view.Unit = "回転/分";
        view.LabelFormatter = static value => $"{value:N0}℃";
        using var renderer = new GaugeRenderer(view.FontFamily);
        using var surface = SKSurface.Create(new SKImageInfo(Size, Size));

        // Act
        renderer.Render(surface.Canvas, Size, Size, view.CreateRenderState());
        var shaped = renderer.Measurements;
        renderer.Render(surface.Canvas, Size, Size, view.CreateRenderState());

        // Assert
        Assert.True(shaped > 0);
        Assert.Equal(shaped, renderer.Measurements);
    }

    [Fact]
    public void RepeatedFramesDoNotAllocate()
    {
        // Arrange
        using var view = new TestGaugeView();
        view.Value = 60;
        view.Unit = "km/h";
        view.GaugeBackgroundStartColor = Colors.Navy;
        view.GaugeBackgroundEndColor = Colors.White;
        view.Ranges.Add(new GaugeRange { StartValue = 0, EndValue = 80, StartColor = Colors.Green, EndColor = Colors.Yellow });
        view.Ranges.Add(new GaugeRange { StartValue = 80, EndValue = 100, StartColor = Colors.Red });
        view.Resize();
        var info = new SKImageInfo(Size, Size);
        using var surface = SKSurface.Create(info);
        var args = new SKPaintSurfaceEventArgs(surface, info);

        // Act
        var allocated = MeasureFrames(view, args);

        // Assert
        Assert.Equal(0, allocated);
    }

    [Fact]
    public void MovingNeedleFramesDoNotAllocate()
    {
        // Arrange
        using var view = new ClamGaugeView();
        view.ValueVisible = false;
        view.ArcEndColor = Colors.Red;
        using var renderer = new GaugeRenderer(view.FontFamily);
        using var surface = SKSurface.Create(new SKImageInfo(Size, Size));
        var state = view.CreateRenderState();

        // Act
        var allocated = MeasureMovingNeedle(renderer, surface.Canvas, state);

        // Assert
        Assert.Equal(0, allocated);
    }

    [Fact]
    public void ChangesAfterAFrameAreDrawnInTheNextFrame()
    {
        // Arrange
        using var view = new TestGaugeView();
        view.GaugeBackgroundStartColor = Colors.Navy;
        view.Resize();
        using var first = view.Snapshot();

        // Act
        view.GaugeBackgroundStartColor = Colors.Teal;
        using var solid = view.Snapshot();
        view.GaugeBackgroundEndColor = Colors.Black;
        using var dark = view.Snapshot();
        view.GaugeBackgroundEndColor = Colors.White;
        using var light = view.Snapshot();

        // Assert
        Assert.Equal(Colors.Navy.ToSKColor(), Pixel(first, 180, 0.9f));
        Assert.Equal(Colors.Teal.ToSKColor(), Pixel(solid, 180, 0.9f));
        Assert.True(Pixel(light, 135, 0.3f).Red > Pixel(dark, 135, 0.3f).Red);
    }

    [Fact]
    public void FormatAndRangeChangesAfterAFrameAreDrawnInTheNextFrame()
    {
        // Arrange
        using var view = new TestGaugeView();
        view.Value = 60;
        view.Resize();
        using var first = view.Snapshot();

        // Act
        view.LabelFormat = "{0:N0}%";
        using var labels = view.Snapshot();
        view.ValueFormat = "{0:N0}%";
        using var value = view.Snapshot();
        view.Ranges = [new GaugeRange { StartValue = 0, EndValue = 100, StartColor = Colors.Red }];
        using var ranges = view.Snapshot();

        // Assert
        Assert.NotEqual(first.Pixels, labels.Pixels);
        Assert.NotEqual(labels.Pixels, value.Pixels);
        Assert.NotEqual(value.Pixels, ranges.Pixels);
    }

    [Fact]
    public void BackgroundFillsTheDialAndLeavesTheCornersTransparent()
    {
        // Arrange
        var background = Color.FromArgb("#123456");
        using var view = new ClamGaugeView();
        view.GaugeBackgroundStartColor = background;

        // Act
        using var bitmap = Render(view);

        // Assert
        Assert.Equal(background.ToSKColor(), Pixel(bitmap, 180, 0.9f));
        Assert.Equal(0, bitmap.GetPixel(2, 2).Alpha);
    }

    [Fact]
    public void GradientBackgroundRunsFromTheTopLeft()
    {
        // Arrange
        using var view = new ClamGaugeView();
        view.Value = 50;
        view.GaugeBackgroundStartColor = Colors.Black;
        view.GaugeBackgroundEndColor = Colors.White;
        view.MajorTickInterval = 0;
        view.MinorTickInterval = 0;
        view.LabelInterval = 0;
        view.ValueVisible = false;

        // Act
        using var bitmap = Render(view);

        // Assert
        Assert.True(Pixel(bitmap, 315, 0.3f).Red < Pixel(bitmap, 135, 0.3f).Red);
    }

    [Fact]
    public void RangesReplaceTheArcFill()
    {
        // Arrange
        using var view = new ClamGaugeView();
        view.ArcTrackColor = Colors.Transparent;
        var state = view.CreateRenderState();
        var scale = new GaugeScale(state.MinValue, state.MaxValue, state.StartAngle, state.SweepAngle);
        var arc = (state.ArcInnerExtent + state.ArcOuterExtent) / 2;

        // Act
        using var filled = Render(view);

        // Assert
        Assert.Equal(Colors.DodgerBlue.ToSKColor(), Pixel(filled, scale.ToAngle(75), arc));

        // Act
        view.Ranges.Add(new GaugeRange { StartValue = 0, EndValue = 50, StartColor = Colors.Red });
        using var ranged = Render(view);

        // Assert
        Assert.Equal(Colors.Red.ToSKColor(), Pixel(ranged, scale.ToAngle(25), arc));
        Assert.Equal(0, Pixel(ranged, scale.ToAngle(75), arc).Alpha);
    }

    [Fact]
    public void RangeGradientsShowTheColorsAtTheVisibleEnds()
    {
        // Arrange
        using var view = new ClamGaugeView();
        view.ArcTrackColor = Colors.Transparent;
        view.Ranges.Add(new GaugeRange { StartValue = -100, EndValue = 200, StartColor = Colors.Red, EndColor = Colors.Blue });
        var state = view.CreateRenderState();
        var scale = new GaugeScale(state.MinValue, state.MaxValue, state.StartAngle, state.SweepAngle);
        var arc = (state.ArcInnerExtent + state.ArcOuterExtent) / 2;

        // Act
        using var bitmap = Render(view);

        // Assert
        AssertNear(new SKColor(170, 0, 85), Pixel(bitmap, scale.ToAngle(1), arc));
        AssertNear(new SKColor(85, 0, 170), Pixel(bitmap, scale.ToAngle(99), arc));
    }

    [Fact]
    public void FullCircleGradientsRunFromTheStartColorToTheEndColor()
    {
        // Arrange
        using var view = new ClamGaugeView();
        view.StartAngle = 0;
        view.SweepAngle = 360;
        view.ArcTrackColor = Colors.Transparent;
        view.ArcStartColor = Colors.Red;
        view.ArcEndColor = Colors.Blue;
        var state = view.CreateRenderState();
        var scale = new GaugeScale(state.MinValue, state.MaxValue, state.StartAngle, state.SweepAngle);
        var arc = (state.ArcInnerExtent + state.ArcOuterExtent) / 2;

        // Act
        using var filled = Render(view);
        view.Ranges.Add(new GaugeRange { StartValue = 0, EndValue = 100, StartColor = Colors.Red, EndColor = Colors.Blue });
        using var ranged = Render(view);

        // Assert
        AssertNear(Colors.Red.ToSKColor(), Pixel(filled, scale.ToAngle(1), arc));
        AssertNear(Colors.Blue.ToSKColor(), Pixel(filled, scale.ToAngle(99), arc));
        AssertNear(Colors.Red.ToSKColor(), Pixel(ranged, scale.ToAngle(1), arc));
        AssertNear(Colors.Blue.ToSKColor(), Pixel(ranged, scale.ToAngle(99), arc));
    }

    [Fact]
    public void LabelsAtTheEndOfAFullCircleAreSkippedWhenTheyMeetTheFirst()
    {
        // Arrange
        var labels = new List<double>();
        using var view = new ClamGaugeView();
        view.MaxValue = 360;
        view.StartAngle = 0;
        view.SweepAngle = 360;
        view.LabelInterval = 90;
        view.LabelFormatter = value =>
        {
            labels.Add(value);
            return "N";
        };

        // Act
        using var full = Render(view);
        var fullLabels = labels.ToArray();
        labels.Clear();
        view.SweepAngle = 270;
        using var partial = Render(view);

        // Assert
        Assert.Equal([0d, 90, 180, 270], fullLabels);
        Assert.Equal([0d, 90, 180, 270, 360], labels);
    }

    [Fact]
    public void NeedleHalvesHaveTheirOwnColors()
    {
        // Arrange
        using var view = new ClamGaugeView();
        view.StartAngle = 0;
        view.SweepAngle = 360;
        view.ValueVisible = false;
        view.NeedleLeftColor = Colors.Blue;
        view.NeedleRightColor = Colors.Lime;

        // Act
        using var bitmap = Render(view);

        // Assert
        Assert.Equal(Colors.Blue.ToSKColor(), bitmap.GetPixel((Size / 2) - 2, (Size / 2) - 30));
        Assert.Equal(Colors.Blue.ToSKColor(), bitmap.GetPixel((Size / 2) - 1, (Size / 2) - 30));
        Assert.Equal(Colors.Lime.ToSKColor(), bitmap.GetPixel(Size / 2, (Size / 2) - 30));
        Assert.Equal(Colors.Lime.ToSKColor(), bitmap.GetPixel((Size / 2) + 1, (Size / 2) - 30));
    }

    [Fact]
    public void NeedleKeepsItsAngleOnScalesFarFromZero()
    {
        // Arrange
        using var view = new ClamGaugeView();
        view.MinValue = 1e8;
        view.MaxValue = 1e8 + 100;
        view.Value = 1e8 + 50;
        view.MajorTickInterval = 0;
        view.MinorTickInterval = 0;
        view.LabelInterval = 0;
        view.ValueVisible = false;
        view.NeedleLeftColor = Colors.Blue;
        view.NeedleRightColor = Colors.Lime;

        // Act
        using var bitmap = Render(view);

        // Assert
        Assert.Equal(Colors.Lime.ToSKColor(), bitmap.GetPixel(Size / 2, (Size / 2) - 80));
    }

    private static SKBitmap Render(ClamGaugeView view)
    {
        using var renderer = new GaugeRenderer(view.FontFamily);
        using var surface = SKSurface.Create(new SKImageInfo(Size, Size));
        renderer.Render(surface.Canvas, Size, Size, view.CreateRenderState());
        using var image = surface.Snapshot();
        return SKBitmap.FromImage(image);
    }

    private static long MeasureFrames(TestGaugeView view, SKPaintSurfaceEventArgs args) =>
        GaugeAllocation.Measure(() => view.Paint(args));

    private static long MeasureMovingNeedle(GaugeRenderer renderer, SKCanvas canvas, GaugeRenderState state) =>
        GaugeAllocation.Measure(() =>
        {
            state.DisplayValue = (state.DisplayValue + 7) % 100;
            renderer.Render(canvas, Size, Size, state);
        });

    private static bool IsBlank(SKSurface surface)
    {
        using var image = surface.Snapshot();
        using var bitmap = SKBitmap.FromImage(image);
        return IsBlank(bitmap);
    }

    private static bool IsBlank(SKBitmap bitmap) => bitmap.Pixels.All(static pixel => pixel.Alpha == 0);

    private static void AssertNear(SKColor expected, SKColor actual)
    {
        Assert.InRange(actual.Red - expected.Red, -4, 4);
        Assert.InRange(actual.Green - expected.Green, -4, 4);
        Assert.InRange(actual.Blue - expected.Blue, -4, 4);
        Assert.Equal(expected.Alpha, actual.Alpha);
    }

    // Pixel at an angle clockwise from 12 o'clock and an extent of the radius inside the default bezels
    private static SKColor Pixel(SKBitmap bitmap, float angle, float extent)
    {
        var point = new GaugeGeometry(Size, Size, 4, 2, 0.77f, 0.87f).GetPoint(angle, extent);
        return bitmap.GetPixel((int)point.X, (int)point.Y);
    }

    private sealed class CompassConverter : IValueConverter
    {
        public object? Convert(object? value, Type targetType, object? parameter, CultureInfo culture) =>
            value switch
            {
                90d => "E",
                >= 1000d => (double)value / 1000,
                -1d => Binding.DoNothing,
                -2d => BindableProperty.UnsetValue,
                _ => null
            };

        public object ConvertBack(object? value, Type targetType, object? parameter, CultureInfo culture) => throw new NotSupportedException();
    }
}
