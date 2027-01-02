namespace ClamGauge.Tests;

[Collection(nameof(AnimationTestGroup))]
public sealed class ClamGaugeViewNeedleTests
{
    [Theory]
    [InlineData(Double.NaN)]
    [InlineData(Double.PositiveInfinity)]
    [InlineData(Double.NegativeInfinity)]
    public void NeedleMovesAtOnceToAndFromANonFiniteValue(double value)
    {
        // Arrange
        using var view = new TestGaugeView();
        view.Value = 60;
        view.Attach();
        view.Value = 80;

        // Act
        view.Value = value;

        // Assert
        Assert.Equal(value, view.DisplayValue);

        // Act
        view.Value = 40;

        // Assert
        Assert.Equal(40, view.DisplayValue);

        // Act
        view.Value = 20;

        // Assert
        Assert.Equal(40, view.DisplayValue);
    }

    [Fact]
    public void ClosingWhileTheNeedleMovesEndsTheMove()
    {
        // Arrange
        using var view = new TestGaugeView();
        view.Value = 60;
        view.Attach();
        view.Value = 80;

        // Assert
        Assert.Equal(60, view.DisplayValue);

        // Act
        ((TestViewHandler)view.Handler!).PlatformView = null;
        view.Handler = null;

        // Assert
        Assert.Equal(80, view.DisplayValue);
    }

    [Fact]
    public void AZeroFromTheApplicationIsTheFirstValue()
    {
        AssertNeedleMoves(static view => view.Value = 0, static view => view.Value = 60);
        AssertNeedleMoves(static view => view.Style = CreateStyle(0), static view => view.Value = 60);
        AssertNeedleMoves(static view => Bind(view, new Source()), static view => ((Source)view.BindingContext).Speed = 60);
        AssertNeedleMoves(static view => Bind(view, new Source()), static view => view.BindingContext = new Source { Speed = 60 });
        AssertNeedleMoves(
            static view =>
            {
                view.Value = 0;
                view.ClearValue(ClamGaugeView.ValueProperty);
            },
            static view => view.Value = 60);
    }

    [Fact]
    public void TheFirstValueIsShownAtOnceWhenTheApplicationHasGivenNone()
    {
        AssertNeedleJumps(static _ => { }, static view => view.Value = 60);
        AssertNeedleJumps(static view => _ = view.Value, static view => view.Value = 60);
        AssertNeedleJumps(static view => Bind(view, null), static view => view.BindingContext = new Source { Speed = 60 });
        AssertNeedleJumps(static view => view.SetBinding(ClamGaugeView.ValueProperty, static (Source x) => x.Speed), static view => view.BindingContext = new Source { Speed = 60 });
        AssertNeedleJumps(static _ => { }, static view => view.Style = CreateStyle(60));
    }

    [Theory]
    [InlineData(75.29, 17.55)]
    [InlineData(95, 9.3)]
    [InlineData(79.4, 30.7)]
    public void TheAnimationEndsAtTheExactValue(double first, double second)
    {
        // Arrange
        using var view = new TestGaugeView();
        view.Value = first;
        view.Attach();

        // Act
        view.Value = second;

        // Assert
        Assert.Equal(first, view.DisplayValue);

        // Act
        view.FinishAnimations();

        // Assert
        Assert.Equal(second, view.DisplayValue);
    }

    [Theory]
    [InlineData(75.29, 17.55)]
    [InlineData(95, 9.3)]
    [InlineData(79.4, 30.7)]
    public void TheExactValueIsShownWhenTheDeviceTurnsAnimationsOff(double first, double second)
    {
        // Arrange
        using var view = new TestGaugeView();
        view.Value = first;
        view.Attach(false);

        // Act
        view.Value = second;
        view.FinishAnimations();

        // Assert
        Assert.Equal(second, view.DisplayValue);
    }

    [Fact]
    public void ANewValueDuringTheAnimationStartsFromTheCurrentPosition()
    {
        // Arrange
        using var view = new TestGaugeView();
        view.Value = 10;
        view.Attach();
        view.Value = 90;
        ((TestViewHandler)view.Handler!).Animations[0].Tick(100);
        var position = view.DisplayValue;

        // Act
        view.Value = 20;

        // Assert
        Assert.InRange(position, 11, 89);
        Assert.Equal(position, view.DisplayValue);

        // Act
        view.FinishAnimations();

        // Assert
        Assert.Equal(20, view.DisplayValue);
    }

    [Fact]
    public void NeedleAndValueAreDrawnAgainAfterANonFiniteValue()
    {
        // Arrange
        using var view = new TestGaugeView();
        view.Value = 60;
        view.Unit = "km/h";
        view.Attach();
        view.Resize();
        using var shown = view.Snapshot();

        // Act
        view.Value = Double.NaN;
        using var empty = view.Snapshot();
        view.Value = 60;
        using var again = view.Snapshot();

        // Assert
        Assert.NotEqual(shown.Pixels, empty.Pixels);
        Assert.Equal(shown.Pixels, again.Pixels);
    }

    private static void AssertNeedleMoves(Action<TestGaugeView> before, Action<TestGaugeView> change)
    {
        // Arrange
        using var view = new TestGaugeView();
        before(view);
        view.Attach();

        // Act
        change(view);

        // Assert
        Assert.Equal(60, view.Value);
        Assert.Equal(0, view.DisplayValue);

        // Act
        view.FinishAnimations();

        // Assert
        Assert.Equal(60, view.DisplayValue);
    }

    private static void AssertNeedleJumps(Action<TestGaugeView> before, Action<TestGaugeView> change)
    {
        // Arrange
        using var view = new TestGaugeView();
        before(view);
        view.Attach();

        // Act
        change(view);

        // Assert
        Assert.Equal(60, view.DisplayValue);

        // Act
        view.Value = 80;

        // Assert
        Assert.Equal(60, view.DisplayValue);
    }

    private static Style CreateStyle(double value) =>
        new(typeof(ClamGaugeView)) { Setters = { new Setter { Property = ClamGaugeView.ValueProperty, Value = value } } };

    private static void Bind(ClamGaugeView view, Source? source)
    {
        view.SetBinding(ClamGaugeView.ValueProperty, nameof(Source.Speed));
        view.BindingContext = source;
    }

    internal sealed class Source : INotifyPropertyChanged
    {
        public event PropertyChangedEventHandler? PropertyChanged;

        public double Speed
        {
            get;
            set
            {
                field = value;
                PropertyChanged?.Invoke(this, new PropertyChangedEventArgs(nameof(Speed)));
            }
        }
    }
}
