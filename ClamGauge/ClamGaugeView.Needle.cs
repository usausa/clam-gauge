namespace ClamGauge;

public partial class ClamGaugeView
{
    public static readonly BindableProperty NeedleEndExtentProperty = BindableProperty.Create(nameof(NeedleEndExtent), typeof(double), typeof(ClamGaugeView), 0.75d, validateValue: static (bindable, value) => ValidateNonNegative(bindable, value, nameof(NeedleEndExtent)), propertyChanged: OnRenderInputChanged);
    public static readonly BindableProperty NeedleStartWidthProperty = BindableProperty.Create(nameof(NeedleStartWidth), typeof(double), typeof(ClamGaugeView), 10d, validateValue: static (bindable, value) => ValidateNonNegative(bindable, value, nameof(NeedleStartWidth)), propertyChanged: OnRenderInputChanged);
    public static readonly BindableProperty NeedleEndWidthProperty = BindableProperty.Create(nameof(NeedleEndWidth), typeof(double), typeof(ClamGaugeView), 2d, validateValue: static (bindable, value) => ValidateNonNegative(bindable, value, nameof(NeedleEndWidth)), propertyChanged: OnRenderInputChanged);
    public static readonly BindableProperty NeedleLeftColorProperty = BindableProperty.Create(nameof(NeedleLeftColor), typeof(Color), typeof(ClamGaugeView), Color.FromArgb("#CC2828"), validateValue: static (bindable, value) => ValidateNotNull(bindable, value, nameof(NeedleLeftColor)), propertyChanged: OnRenderInputChanged);
    public static readonly BindableProperty NeedleRightColorProperty = BindableProperty.Create(nameof(NeedleRightColor), typeof(Color), typeof(ClamGaugeView), Color.FromArgb("#EE3C3C"), validateValue: static (bindable, value) => ValidateNotNull(bindable, value, nameof(NeedleRightColor)), propertyChanged: OnRenderInputChanged);
    public static readonly BindableProperty PivotRadiusProperty = BindableProperty.Create(nameof(PivotRadius), typeof(double), typeof(ClamGaugeView), 8d, validateValue: static (bindable, value) => ValidateNonNegative(bindable, value, nameof(PivotRadius)), propertyChanged: OnRenderInputChanged);
    public static readonly BindableProperty PivotColorProperty = BindableProperty.Create(nameof(PivotColor), typeof(Color), typeof(ClamGaugeView), Color.FromArgb("#CC2828"), validateValue: static (bindable, value) => ValidateNotNull(bindable, value, nameof(PivotColor)), propertyChanged: OnRenderInputChanged);
    public static readonly BindableProperty AnimationDurationProperty = BindableProperty.Create(nameof(AnimationDuration), typeof(int), typeof(ClamGaugeView), 300, validateValue: static (bindable, value) => ValidateDuration(bindable, value, nameof(AnimationDuration)));
    public static readonly BindableProperty AnimationEasingProperty = BindableProperty.Create(nameof(AnimationEasing), typeof(Easing), typeof(ClamGaugeView), Easing.CubicOut, validateValue: static (bindable, _) => ValidateThread(bindable));

    private const string NeedleAnimationName = "ClamGaugeViewNeedle";

    private bool displayValueInitialized;

    public double NeedleEndExtent
    {
        get => (double)GetValue(NeedleEndExtentProperty);
        set => SetValue(NeedleEndExtentProperty, value);
    }

    public double NeedleStartWidth
    {
        get => (double)GetValue(NeedleStartWidthProperty);
        set => SetValue(NeedleStartWidthProperty, value);
    }

    public double NeedleEndWidth
    {
        get => (double)GetValue(NeedleEndWidthProperty);
        set => SetValue(NeedleEndWidthProperty, value);
    }

    public Color NeedleLeftColor
    {
        get => (Color)GetValue(NeedleLeftColorProperty);
        set => SetValue(NeedleLeftColorProperty, value);
    }

    public Color NeedleRightColor
    {
        get => (Color)GetValue(NeedleRightColorProperty);
        set => SetValue(NeedleRightColorProperty, value);
    }

    public double PivotRadius
    {
        get => (double)GetValue(PivotRadiusProperty);
        set => SetValue(PivotRadiusProperty, value);
    }

    public Color PivotColor
    {
        get => (Color)GetValue(PivotColorProperty);
        set => SetValue(PivotColorProperty, value);
    }

    public int AnimationDuration
    {
        get => (int)GetValue(AnimationDurationProperty);
        set => SetValue(AnimationDurationProperty, value);
    }

    public Easing AnimationEasing
    {
        get => (Easing)GetValue(AnimationEasingProperty);
        set => SetValue(AnimationEasingProperty, value);
    }

    internal double DisplayValue { get; private set; }

    private static bool ValidateValue(BindableObject bindable, object? value)
    {
        _ = ValidateThread(bindable);
        if ((value is 0d) && !ReferenceEquals(value, ValueProperty.DefaultValue))
        {
            ((ClamGaugeView)bindable).displayValueInitialized = true;
        }

        return true;
    }

    private static void OnValueChanged(BindableObject bindable, object oldValue, object newValue) =>
        ((ClamGaugeView)bindable).MoveNeedle((double)newValue);

    static partial void ApplyReduceMotion(ref bool enabled);

    private static bool IsMotionEnabled()
    {
        var enabled = true;
        ApplyReduceMotion(ref enabled);
        return enabled;
    }

    private void MoveNeedle(double value)
    {
        if (disposed || !displayValueInitialized || (AnimationDuration <= 0) || (Handler is null) || !Double.IsFinite(DisplayValue) || !Double.IsFinite(value) || !IsMotionEnabled())
        {
            displayValueInitialized = true;
            this.AbortAnimation(NeedleAnimationName);
            DisplayValue = value;
            InvalidateSurface();
            return;
        }

        this.Animate(NeedleAnimationName, OnNeedleFrame, DisplayValue, value, length: (uint)AnimationDuration, easing: AnimationEasing, finished: OnNeedleFinished);
    }

    private void OnNeedleFrame(double value)
    {
        DisplayValue = value;
        InvalidateSurface();
    }

    private void OnNeedleFinished(double value, bool canceled) => OnNeedleFrame(Value);

    private void CompleteNeedleAnimation()
    {
        this.AbortAnimation(NeedleAnimationName);
        DisplayValue = Value;
    }
}
