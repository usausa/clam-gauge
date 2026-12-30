namespace ClamGauge.Tests;

public sealed class GaugeCollectionWatcherTests
{
    [Fact]
    public void ChangesAreReportedOnlyWhileActive()
    {
        // Arrange
        var count = 0;
        var watcher = new GaugeCollectionWatcher(() => count++, static () => { }, static () => { });
        var ranges = new ObservableCollection<GaugeRange>();
        watcher.Watch(ranges);

        // Act
        ranges.Add(new GaugeRange());

        // Assert
        Assert.Equal(0, count);

        // Act
        watcher.Activate();
        ranges.Add(new GaugeRange());

        // Assert
        Assert.Equal(1, count);

        // Act
        watcher.Deactivate();
        ranges.Add(new GaugeRange());

        // Assert
        Assert.Equal(1, count);
    }

    [Fact]
    public void ReplacedSourcesAreNoLongerWatched()
    {
        // Arrange
        var count = 0;
        var watcher = new GaugeCollectionWatcher(() => count++, static () => { }, static () => { });
        var first = new ObservableCollection<GaugeRange>();
        var second = new ObservableCollection<GaugeRange>();
        watcher.Activate();
        watcher.Watch(first);

        // Act
        watcher.Watch(second);
        first.Add(new GaugeRange());
        second.Add(new GaugeRange());

        // Assert
        Assert.Equal(1, count);

        // Act
        watcher.Watch(new[] { new GaugeRange() });
        second.Add(new GaugeRange());

        // Assert
        Assert.Equal(1, count);
    }

    [Fact]
    public void ChangesOfTheItemsAreReportedOnlyWhileActiveAndInTheSource()
    {
        // Arrange
        var changing = 0;
        var changed = 0;
        var watcher = new GaugeCollectionWatcher(static () => { }, () => changing++, () => changed++);
        var range = new GaugeRange();
        var added = new GaugeRange();
        var ranges = new ObservableCollection<GaugeRange> { range };
        watcher.Watch(ranges);

        // Act
        range.StartValue = 1;

        // Assert
        Assert.Equal((0, 0), (changing, changed));

        // Act
        watcher.Activate();
        ranges.Add(added);
        range.StartValue = 2;
        added.EndColor = Colors.Red;

        // Assert
        Assert.Equal((2, 2), (changing, changed));

        // Act
        ranges.Remove(range);
        range.StartValue = 3;
        ranges.Clear();
        added.EndColor = Colors.Blue;

        // Assert
        Assert.Equal((2, 2), (changing, changed));

        // Act
        ranges.Add(range);
        watcher.Deactivate();
        range.StartValue = 4;

        // Assert
        Assert.Equal((2, 2), (changing, changed));
    }

    [Fact]
    public void AnItemAddedTwiceIsWatchedUntilBothAreRemoved()
    {
        // Arrange
        var count = 0;
        var watcher = new GaugeCollectionWatcher(static () => { }, static () => { }, () => count++);
        var range = new GaugeRange();
        var ranges = new ObservableCollection<GaugeRange> { range, range };
        watcher.Watch(ranges);
        watcher.Activate();

        // Act
        ranges.RemoveAt(0);
        range.StartValue = 1;

        // Assert
        Assert.Equal(1, count);

        // Act
        ranges.RemoveAt(0);
        range.StartValue = 2;

        // Assert
        Assert.Equal(1, count);
    }

    [Fact]
    public void ReplacedSourcesNoLongerReportTheirItems()
    {
        // Arrange
        var count = 0;
        var watcher = new GaugeCollectionWatcher(static () => { }, static () => { }, () => count++);
        var first = new GaugeRange();
        var second = new GaugeRange();
        watcher.Activate();
        watcher.Watch(new ObservableCollection<GaugeRange> { first });

        // Act
        watcher.Watch(new ObservableCollection<GaugeRange> { second });
        first.StartValue = 1;
        second.StartValue = 1;

        // Assert
        Assert.Equal(1, count);
    }
}
