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
}
