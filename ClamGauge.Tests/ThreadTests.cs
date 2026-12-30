namespace ClamGauge.Tests;

using System.Reflection;

public sealed class ThreadTests
{
    [Fact]
    public void ChangesFromAnotherThreadAreRejectedAndCanBeRepeatedOnTheUiThread()
    {
        // Arrange
        using var view = new TestGaugeView();
        view.Attach();
        var properties = typeof(ClamGaugeView).GetFields(BindingFlags.Public | BindingFlags.Static | BindingFlags.DeclaredOnly).Select(static x => x.GetValue(null)).OfType<BindableProperty>().ToList();
        var before = properties.Select(view.GetValue).ToList();

        // Act
        var errors = RunOnThread(() => properties.Select(x => Record.Exception(() => view.SetValue(x, CreateValue(x)))).ToList());

        // Assert
        Assert.NotEmpty(errors);
        Assert.All(errors, static x => Assert.IsType<InvalidOperationException>(x));
        Assert.Equal(before, properties.Select(view.GetValue));

        // Act & Assert
        foreach (var property in properties)
        {
            var value = CreateValue(property);
            view.SetValue(property, value);
            Assert.Equal(value, view.GetValue(property));
        }
    }

    [Fact]
    public void ChangesOfTheRangesFromAnotherThreadAreRejected()
    {
        // Arrange
        using var view = new TestGaugeView();
        view.Attach();

        // Act
        var error = RunOnThread(() => Record.Exception(() => view.Ranges.Add(new GaugeRange())));

        // Assert
        Assert.IsType<InvalidOperationException>(error);
    }

    [Fact]
    public void ADisposedViewAcceptsAChangeFromAnotherThread()
    {
        // Arrange
        var view = new TestGaugeView();
        view.Attach();
        view.Dispose();

        // Act
        var error = RunOnThread(() => Record.Exception(() => view.MaxValue = 200));

        // Assert
        Assert.Null(error);
        Assert.Equal(200, view.MaxValue);
    }

    private static object? CreateValue(BindableProperty property) => property.ReturnType switch
    {
        var x when x == typeof(double) => 50d,
        var x when x == typeof(int) => 50,
        var x when x == typeof(bool) => false,
        var x when x == typeof(string) => "0",
        var x when x == typeof(Color) => Colors.Red,
        var x when x == typeof(Easing) => Easing.Linear,
        var x when x == typeof(GaugeUnitPosition) => GaugeUnitPosition.Right,
        var x when x == typeof(IList<GaugeRange>) => Array.Empty<GaugeRange>(),
        var x when x == typeof(Func<double, string>) => (Func<double, string>)(static _ => String.Empty),
        _ => null
    };

    private static T RunOnThread<T>(Func<T> function)
    {
        var result = default(T)!;
        var thread = new Thread(() => result = function());
        thread.Start();
        thread.Join();
        return result;
    }
}
