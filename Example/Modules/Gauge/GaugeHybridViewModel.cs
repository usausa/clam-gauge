namespace Example.Modules.Gauge;

public sealed partial class GaugeHybridViewModel : AppViewModelBase
{
    private const double EvLimit = 30;

    [ObservableProperty(NotifyAlso = [nameof(Speed), nameof(EvMode)])]
    public partial double Power { get; set; } = 24;

    public double Speed => Math.Max(0, (Power * 1.2) + 19);

    public bool EvMode => Power < EvLimit;

    public double Battery { get; } = 0.72;

    public double Mileage { get; } = 22.4;

    public double CruisingRange { get; } = 680;

    public Func<double, string> ZoneFormatter { get; } = FormatZone;

    //--------------------------------------------------------------------------------
    // Navigation
    //--------------------------------------------------------------------------------

    protected override Task OnNotifyBackAsync() => Navigator.ForwardAsync(ViewId.GaugeMenu);

    protected override Task OnNotifyFunction1() => OnNotifyBackAsync();

    //--------------------------------------------------------------------------------
    // Format
    //--------------------------------------------------------------------------------

    private static string FormatZone(double value) => value switch
    {
        -30 => "CHARGE",
        30 => "ECO",
        90 => "POWER",
        _ => string.Empty
    };
}
