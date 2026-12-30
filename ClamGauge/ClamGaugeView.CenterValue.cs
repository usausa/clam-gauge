namespace ClamGauge;

public partial class ClamGaugeView
{
    public static readonly BindableProperty ValueVisibleProperty = BindableProperty.Create(nameof(ValueVisible), typeof(bool), typeof(ClamGaugeView), true, validateValue: static (bindable, _) => ValidateThread(bindable), propertyChanged: OnRenderInputChanged);
    public static readonly BindableProperty ValueFormatProperty = BindableProperty.Create(nameof(ValueFormat), typeof(string), typeof(ClamGaugeView), "{0:N1}", validateValue: static (bindable, value) => ValidateFormat(bindable, value), propertyChanged: OnValueFormatChanged);
    public static readonly BindableProperty ValueFontSizeProperty = BindableProperty.Create(nameof(ValueFontSize), typeof(double), typeof(ClamGaugeView), 28d, validateValue: static (bindable, value) => ValidatePositive(bindable, value, nameof(ValueFontSize)), propertyChanged: OnRenderInputChanged);
    public static readonly BindableProperty ValueColorProperty = BindableProperty.Create(nameof(ValueColor), typeof(Color), typeof(ClamGaugeView), Colors.Black, validateValue: static (bindable, value) => ValidateNotNull(bindable, value, nameof(ValueColor)), propertyChanged: OnRenderInputChanged);
    public static readonly BindableProperty UnitProperty = BindableProperty.Create(nameof(Unit), typeof(string), typeof(ClamGaugeView), validateValue: static (bindable, _) => ValidateThread(bindable), propertyChanged: OnRenderInputChanged);
    public static readonly BindableProperty UnitFontSizeProperty = BindableProperty.Create(nameof(UnitFontSize), typeof(double), typeof(ClamGaugeView), 12d, validateValue: static (bindable, value) => ValidatePositive(bindable, value, nameof(UnitFontSize)), propertyChanged: OnRenderInputChanged);
    public static readonly BindableProperty UnitColorProperty = BindableProperty.Create(nameof(UnitColor), typeof(Color), typeof(ClamGaugeView), Colors.DimGray, validateValue: static (bindable, value) => ValidateNotNull(bindable, value, nameof(UnitColor)), propertyChanged: OnRenderInputChanged);
    public static readonly BindableProperty UnitPositionProperty = BindableProperty.Create(nameof(UnitPosition), typeof(GaugeUnitPosition), typeof(ClamGaugeView), GaugeUnitPosition.Bottom, validateValue: static (bindable, _) => ValidateThread(bindable), propertyChanged: OnRenderInputChanged);
    public static readonly BindableProperty ValueOffsetYProperty = BindableProperty.Create(nameof(ValueOffsetY), typeof(double), typeof(ClamGaugeView), 0.3d, validateValue: static (bindable, value) => ValidateFinite(bindable, value, nameof(ValueOffsetY)), propertyChanged: OnRenderInputChanged);

    public bool ValueVisible
    {
        get => (bool)GetValue(ValueVisibleProperty);
        set => SetValue(ValueVisibleProperty, value);
    }

    public string ValueFormat
    {
        get => (string)GetValue(ValueFormatProperty);
        set => SetValue(ValueFormatProperty, value);
    }

    public double ValueFontSize
    {
        get => (double)GetValue(ValueFontSizeProperty);
        set => SetValue(ValueFontSizeProperty, value);
    }

    public Color ValueColor
    {
        get => (Color)GetValue(ValueColorProperty);
        set => SetValue(ValueColorProperty, value);
    }

    public string? Unit
    {
        get => (string?)GetValue(UnitProperty);
        set => SetValue(UnitProperty, value);
    }

    public double UnitFontSize
    {
        get => (double)GetValue(UnitFontSizeProperty);
        set => SetValue(UnitFontSizeProperty, value);
    }

    public Color UnitColor
    {
        get => (Color)GetValue(UnitColorProperty);
        set => SetValue(UnitColorProperty, value);
    }

    public GaugeUnitPosition UnitPosition
    {
        get => (GaugeUnitPosition)GetValue(UnitPositionProperty);
        set => SetValue(UnitPositionProperty, value);
    }

    public double ValueOffsetY
    {
        get => (double)GetValue(ValueOffsetYProperty);
        set => SetValue(ValueOffsetYProperty, value);
    }
}
