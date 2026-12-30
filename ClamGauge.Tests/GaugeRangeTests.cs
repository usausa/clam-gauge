namespace ClamGauge.Tests;

using System.Reflection;
using System.Runtime.CompilerServices;

using SkiaSharp;
using SkiaSharp.Views.Maui;

public sealed class GaugeRangeTests
{
    [Fact]
    public void PropertiesAreBindableWithTheirDefaults()
    {
        // Arrange
        var range = new GaugeRange();

        // Act
        var properties = typeof(GaugeRange).GetFields(BindingFlags.Public | BindingFlags.Static | BindingFlags.DeclaredOnly).ToDictionary(static x => x.Name, static x => (BindableProperty)x.GetValue(null)!);

        // Assert
        Assert.Equal(4, properties.Count);
        AssertProperty(properties, nameof(GaugeRange.StartValue), typeof(double), 0d);
        AssertProperty(properties, nameof(GaugeRange.EndValue), typeof(double), 0d);
        AssertProperty(properties, nameof(GaugeRange.StartColor), typeof(Color), Colors.Transparent);
        AssertProperty(properties, nameof(GaugeRange.EndColor), typeof(Color), null);
        Assert.Equal(0d, range.StartValue);
        Assert.Equal(0d, range.EndValue);
        Assert.Equal(Colors.Transparent, range.StartColor);
        Assert.Null(range.EndColor);
        Assert.Equal(new GaugeSegment(0d, 0d, Colors.Transparent, null), range.Segment);
    }

    [Fact]
    public void ChangesReachTheSegmentThatIsDrawn()
    {
        // Arrange
        var range = new GaugeRange { BindingContext = new GaugeRange { StartValue = 1, EndValue = 2, StartColor = Colors.Red, EndColor = Colors.Blue } };

        // Act
        range.SetBinding(GaugeRange.StartValueProperty, static (GaugeRange x) => x.StartValue);
        range.SetBinding(GaugeRange.EndValueProperty, static (GaugeRange x) => x.EndValue);
        range.SetBinding(GaugeRange.StartColorProperty, static (GaugeRange x) => x.StartColor);
        range.SetBinding(GaugeRange.EndColorProperty, static (GaugeRange x) => x.EndColor);

        // Assert
        Assert.Equal(new GaugeSegment(1d, 2d, Colors.Red, Colors.Blue), range.Segment);

        // Act
        range.BindingContext = new GaugeRange { StartValue = 3, EndValue = 4, StartColor = Colors.Lime };

        // Assert
        Assert.Equal(new GaugeSegment(3d, 4d, Colors.Lime, null), range.Segment);
    }

    [Fact]
    public void ClearedPropertiesReturnToTheirDefaultsInTheSegment()
    {
        // Arrange
        var range = new GaugeRange { StartValue = 1, EndValue = 2, StartColor = Colors.Red, EndColor = Colors.Blue };

        // Act
        range.ClearValue(GaugeRange.StartValueProperty);
        range.ClearValue(GaugeRange.EndValueProperty);
        range.ClearValue(GaugeRange.StartColorProperty);
        range.ClearValue(GaugeRange.EndColorProperty);

        // Assert
        Assert.Equal(new GaugeSegment(0d, 0d, Colors.Transparent, null), range.Segment);
    }

    [Fact]
    public void ANullStartColorIsRefusedAndTheColorCanBeSetAgain()
    {
        // Arrange
        var range = new GaugeRange { StartColor = Colors.Lime };

        // Act & Assert
        Assert.Throws<ArgumentNullException>(() => range.StartColor = null!);
        Assert.Throws<ArgumentNullException>(() => range.SetValue(GaugeRange.StartColorProperty, null));
        Assert.Equal(Colors.Lime, range.StartColor);
        Assert.Equal(Colors.Lime, range.Segment.StartColor);
        range.StartColor = Colors.Red;
        Assert.Equal(Colors.Red, range.Segment.StartColor);
    }

    [Fact]
    public void ChangesOfARangeRedrawEveryAttachedViewThatHasIt()
    {
        // Arrange
        using var first = new TestGaugeView();
        Prepare(first);
        using var second = new TestGaugeView();
        Prepare(second);
        var range = new GaugeRange { EndValue = 100, StartColor = Colors.Red };
        first.Ranges.Add(range);
        second.Ranges.Add(range);
        AssertColor(Colors.Red, first);
        AssertColor(Colors.Red, second);
        var (firstCount, secondCount) = (first.Invalidations, second.Invalidations);

        // Act
        range.StartColor = Colors.Blue;

        // Assert
        Assert.Equal((firstCount + 1, secondCount + 1), (first.Invalidations, second.Invalidations));
        AssertColor(Colors.Blue, first);
        AssertColor(Colors.Blue, second);

        // Act
        second.Dispose();
        range.StartColor = Colors.Lime;

        // Assert
        Assert.Equal((firstCount + 2, secondCount + 1), (first.Invalidations, second.Invalidations));
        AssertColor(Colors.Lime, first);
    }

    [Fact]
    public void ChangesWhileTheViewIsDetachedAreDrawnAfterItIsAttachedAgain()
    {
        // Arrange
        using var view = new TestGaugeView();
        Prepare(view);
        var range = new GaugeRange { EndValue = 100, StartColor = Colors.Red };
        view.Ranges.Add(range);
        AssertColor(Colors.Red, view);

        // Act
        view.Handler = null;
        range.StartColor = Colors.Blue;
        view.Attach();
        var attached = view.Invalidations;

        // Assert
        Assert.NotEqual(0, attached);
        AssertColor(Colors.Blue, view);

        // Act
        range.StartColor = Colors.Lime;

        // Assert
        Assert.Equal(attached + 1, view.Invalidations);
        AssertColor(Colors.Lime, view);
    }

    [Fact]
    public void ChangesInAListThatDoesNotNotifyAreDrawnWithTheNextFrame()
    {
        // Arrange
        using var view = new TestGaugeView();
        Prepare(view);
        var range = new GaugeRange { EndValue = 100, StartColor = Colors.Red };
        var ranges = new List<GaugeRange> { range };
        view.Ranges = ranges;
        AssertColor(Colors.Red, view);

        // Act
        range.StartColor = Colors.Blue;

        // Assert
        AssertColor(Colors.Blue, view);

        // Act
        ranges[0] = new GaugeRange { EndValue = 100, StartColor = Colors.Lime };

        // Assert
        AssertColor(Colors.Lime, view);
    }

    [Fact]
    public void AnAttachedViewDoesNotKeepARemovedRangeAlive()
    {
        // Arrange
        using var view = new TestGaugeView();
        view.Attach();

        // Act
        var reference = AddAndRemoveRange(view);
        Collect(reference);

        // Assert
        Assert.False(reference.IsAlive);
    }

    [Theory]
    [InlineData(false)]
    [InlineData(true)]
    public void ARangeDoesNotKeepADetachedOrDisposedViewAlive(bool dispose)
    {
        // Arrange
        var range = new GaugeRange();
        var ranges = new ObservableCollection<GaugeRange> { range, range };

        // Act
        var reference = CreateReleasedView(static () => new TestGaugeView(), ranges, dispose);
        Collect(reference);

        // Assert
        Assert.False(reference.IsAlive);
        GC.KeepAlive(range);
        GC.KeepAlive(ranges);
    }

    private static void Collect(WeakReference reference)
    {
        for (var i = 0; (i < 10) && reference.IsAlive; i++)
        {
            GC.Collect();
            GC.WaitForPendingFinalizers();
        }
    }

    [MethodImpl(MethodImplOptions.NoInlining)]
    private static WeakReference AddAndRemoveRange(TestGaugeView view)
    {
        var range = new GaugeRange();
        view.Ranges.Add(range);
        view.Ranges.Remove(range);
        return new WeakReference(range);
    }

    [MethodImpl(MethodImplOptions.NoInlining)]
    private static WeakReference CreateReleasedView(Func<TestGaugeView> create, ObservableCollection<GaugeRange> ranges, bool dispose)
    {
        var view = create();
        view.Attach();
        view.Ranges = ranges;
        if (dispose)
        {
            view.Dispose();
        }
        else
        {
            view.Handler = null;
        }

        return new WeakReference(view);
    }

    private static void Prepare(TestGaugeView view)
    {
        view.ArcTrackColor = Colors.Transparent;
        view.Attach();
        view.Resize();
    }

    private static void AssertColor(Color expected, TestGaugeView view)
    {
        var state = view.CreateRenderState();
        var scale = new GaugeScale(state.MinValue, state.MaxValue, state.StartAngle, state.SweepAngle);
        var geometry = new GaugeGeometry(TestGaugeView.Size, TestGaugeView.Size, state.BezelOuterThickness, state.BezelInnerThickness, state.ArcInnerExtent, state.ArcOuterExtent);
        var point = geometry.GetPoint(scale.ToAngle(25), (state.ArcInnerExtent + state.ArcOuterExtent) / 2);
        using var bitmap = view.Snapshot();
        Assert.Equal(expected.ToSKColor(), bitmap.GetPixel((int)point.X, (int)point.Y));
    }

    private static void AssertProperty(Dictionary<string, BindableProperty> properties, string name, Type type, object? value)
    {
        var property = properties[name + "Property"];
        Assert.Equal(name, property.PropertyName);
        Assert.Equal(type, property.ReturnType);
        Assert.Equal(typeof(GaugeRange), property.DeclaringType);
        Assert.Equal(value, property.DefaultValue);
    }
}
