namespace ClamGauge.Tests.Layout;

public sealed class GaugeScaleTests
{
    [Fact]
    public void ValuesMapLinearlyFromTheStartAngleOverTheSweep()
    {
        // Arrange
        var scale = new GaugeScale(0, 100, 225, 270);
        var tachometer = new GaugeScale(0, 8, -150, 270);

        // Act & Assert
        Assert.Equal(225, scale.ToAngle(0));
        Assert.Equal(360, scale.ToAngle(50));
        Assert.Equal(495, scale.ToAngle(100));
        Assert.Equal(52.5f, tachometer.ToAngle(6));
    }

    [Fact]
    public void ScalesSpanningTheWholeDoubleRangeDoNotOverflow()
    {
        // Arrange
        var scale = new GaugeScale(Double.MinValue, Double.MaxValue, 225, 270);

        // Act
        var marks = scale.GetMarks(1);

        // Assert
        Assert.Equal(225, scale.ToAngle(Double.MinValue));
        Assert.Equal(360, scale.ToAngle(0));
        Assert.Equal(495, scale.ToAngle(Double.MaxValue));
        Assert.True(scale.TryGetArc(Double.MinValue, 0, out var start, out var sweep));
        Assert.Equal(225, start);
        Assert.Equal(135, sweep);
        Assert.InRange(marks.Count, 2, GaugeScale.MaxMarkCount);
        Assert.Equal(Double.MinValue, marks.GetValue(0));
        for (var i = 1; i < marks.Count; i++)
        {
            Assert.True(marks.GetValue(i) > marks.GetValue(i - 1));
        }

        Assert.Equal(Double.MaxValue, marks.GetValue(marks.Count - 1), Double.MaxValue * 1e-9);
    }

    [Fact]
    public void MarksStepByTheIntervalUpToTheMaximum()
    {
        // Act & Assert
        Assert.Equal([0d, 20, 40, 60, 80, 100], GetMarks(new GaugeScale(0, 100, 225, 270), 20));
        Assert.Equal([950d, 970, 990, 1010, 1030, 1050], GetMarks(new GaugeScale(950, 1050, 225, 270), 20));
        Assert.Equal([0d, 3, 6, 9], GetMarks(new GaugeScale(0, 10, 225, 270), 3));
        Assert.Equal([0d, 6], GetMarks(new GaugeScale(0, 10, 225, 270), 6));
        Assert.Equal([0d], GetMarks(new GaugeScale(0, 10, 225, 270), 30));
        Assert.Equal(33, new GaugeScale(0, 8, -150, 270).GetMarks(0.25).Count);
        Assert.Equal(0, new GaugeScale(0, 100, 225, 270).GetMarks(0).Count);
        Assert.Equal(0, new GaugeScale(0, 100, 225, 270).GetMarks(-5).Count);
    }

    [Fact]
    public void MarksAreExactDecimalsAndZeroHasNoSign()
    {
        // Act
        var symmetric = GetMarks(new GaugeScale(-0.9, 0.9, 225, 270), 0.3);
        var tenths = GetMarks(new GaugeScale(0, 1, 225, 270), 0.1);
        var shifted = GetMarks(new GaugeScale(0.1, 0.4, 225, 270), 0.1);
        var irrational = GetMarks(new GaugeScale(-(Math.PI * 9 * 7 / 10), Math.PI * 9 * 7 / 10, 225, 270), Math.PI * 9 / 10);

        // Assert
        Assert.Equal([-0.9, -0.6, -0.3, 0, 0.3, 0.6, 0.9], symmetric);
        Assert.False(Double.IsNegative(symmetric[3]));
        Assert.Equal([0, 0.1, 0.2, 0.3, 0.4, 0.5, 0.6, 0.7, 0.8, 0.9, 1], tenths);
        Assert.Equal([0.1, 0.2, 0.3, 0.4], shifted);
        Assert.Equal(15, irrational.Length);
        Assert.Equal(0, irrational[7]);
        Assert.False(Double.IsNegative(irrational[7]));
    }

    [Fact]
    public void MarksAreCappedByWideningTheIntervalToAMultiple()
    {
        // Act
        var million = new GaugeScale(0, 1e6, 225, 270).GetMarks(2);
        var huge = new GaugeScale(0, 1e10, 225, 270).GetMarks(2);
        var thousand = new GaugeScale(0, 1000, 225, 270).GetMarks(1);
        var limit = new GaugeScale(0, 999, 225, 270).GetMarks(1);

        // Assert
        Assert.Equal(1002, million.Interval);
        Assert.Equal(999, million.Count);
        Assert.Equal(998 * 1002, million.GetValue(998));
        Assert.Equal(10010012, huge.Interval);
        Assert.Equal(GaugeScale.MaxMarkCount, huge.Count);
        Assert.Equal(998d * 10010012, huge.GetValue(998));
        Assert.Equal(1e10, huge.GetValue(999));
        Assert.Equal(2, thousand.Interval);
        Assert.Equal(501, thousand.Count);
        Assert.Equal(1, limit.Interval);
        Assert.Equal(GaugeScale.MaxMarkCount, limit.Count);
    }

    [Fact]
    public void LastMarkOvershootingByRoundingIsClampedToTheMaximum()
    {
        // Act
        var marks = GetMarks(new GaugeScale(0, 0.3, 225, 270), 0.1);
        var tolerated = GetMarks(new GaugeScale(0, 9.9995, 225, 270), 1);

        // Assert
        Assert.Equal(4, marks.Length);
        Assert.Equal(0.3, marks[^1]);
        Assert.Equal(11, tolerated.Length);
        Assert.Equal(9.9995, tolerated[^1]);
    }

    [Fact]
    public void LastMarkOfAFullCircleIsSkippedOnlyWhenItMeetsTheFirst()
    {
        // Act & Assert
        Assert.Equal([0d, 90, 180, 270], GetMarks(new GaugeScale(0, 360, 0, 360), 90));
        Assert.Equal([0d, 90, 180, 270, 360], GetMarks(new GaugeScale(0, 360, 0, 270), 90));
        Assert.Equal([0d, 0.1, 0.2], GetMarks(new GaugeScale(0, 0.3, 0, 360), 0.1));
        Assert.Equal([0d, 1, 2, 3, 4, 5, 6, 7, 8, 9], GetMarks(new GaugeScale(0, 9.9995, 0, 360), 1));
        Assert.Equal([0d, 3, 6, 9], GetMarks(new GaugeScale(0, 10, 0, 360), 3));
        Assert.Equal([0d], GetMarks(new GaugeScale(0, 10, 0, 360), 30));
    }

    [Fact]
    public void RangeArcsAreClampedToTheScale()
    {
        // Arrange
        var scale = new GaugeScale(0, 100, 225, 270);

        // Act & Assert
        Assert.True(scale.TryGetArc(-10, 50, out var start, out var sweep));
        Assert.Equal(225, start);
        Assert.Equal(135, sweep);
        Assert.True(scale.TryGetArc(80, 200, out start, out sweep));
        Assert.Equal(441, start, 3);
        Assert.Equal(54, sweep, 3);
        Assert.False(scale.TryGetArc(60, 40, out _, out _));
        Assert.False(scale.TryGetArc(120, 150, out _, out _));
        Assert.False(new GaugeScale(0, 100, 225, -270).TryGetArc(0, 50, out _, out _));
    }

    private static double[] GetMarks(GaugeScale scale, double interval)
    {
        var marks = scale.GetMarks(interval);
        var values = new double[marks.Count];
        for (var i = 0; i < values.Length; i++)
        {
            values[i] = marks.GetValue(i);
        }

        return values;
    }
}
