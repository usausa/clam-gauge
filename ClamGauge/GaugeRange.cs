namespace ClamGauge;

using ClamGauge.Rendering;

public sealed class GaugeRange : Element
{
    public static readonly BindableProperty StartValueProperty = BindableProperty.Create(nameof(StartValue), typeof(double), typeof(GaugeRange), 0d, validateValue: static (bindable, _) => ValidateChange(bindable), propertyChanged: OnSegmentChanged);
    public static readonly BindableProperty EndValueProperty = BindableProperty.Create(nameof(EndValue), typeof(double), typeof(GaugeRange), 0d, validateValue: static (bindable, _) => ValidateChange(bindable), propertyChanged: OnSegmentChanged);
    public static readonly BindableProperty StartColorProperty = BindableProperty.Create(nameof(StartColor), typeof(Color), typeof(GaugeRange), Colors.Transparent, validateValue: static (bindable, value) => ValidateNotNull(bindable, value, nameof(StartColor)), propertyChanged: OnSegmentChanged);
    public static readonly BindableProperty EndColorProperty = BindableProperty.Create(nameof(EndColor), typeof(Color), typeof(GaugeRange), validateValue: static (bindable, _) => ValidateChange(bindable), propertyChanged: OnSegmentChanged);

    internal event Action? Changing;

    internal event Action? Changed;

    public double StartValue
    {
        get => (double)GetValue(StartValueProperty);
        set => SetValue(StartValueProperty, value);
    }

    public double EndValue
    {
        get => (double)GetValue(EndValueProperty);
        set => SetValue(EndValueProperty, value);
    }

    public Color StartColor
    {
        get => (Color)GetValue(StartColorProperty);
        set => SetValue(StartColorProperty, value);
    }

    public Color? EndColor
    {
        get => (Color?)GetValue(EndColorProperty);
        set => SetValue(EndColorProperty, value);
    }

    internal GaugeSegment Segment { get; private set; } = new(0d, 0d, Colors.Transparent, null);

    private static bool ValidateChange(BindableObject bindable)
    {
        ((GaugeRange)bindable).Changing?.Invoke();
        return true;
    }

    private static bool ValidateNotNull(BindableObject bindable, object? value, string name) => ValidateChange(bindable) && (value is not null ? true : throw new ArgumentNullException(name));

    private static void OnSegmentChanged(BindableObject bindable, object oldValue, object newValue)
    {
        var range = (GaugeRange)bindable;
        range.Segment = new GaugeSegment(range.StartValue, range.EndValue, range.StartColor, range.EndColor);
        range.Changed?.Invoke();
    }
}
