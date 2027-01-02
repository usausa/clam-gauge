namespace ClamGauge;

using UIKit;

public partial class ClamGaugeView
{
    static partial void ApplyReduceMotion(ref bool enabled)
    {
        if (UIAccessibility.IsReduceMotionEnabled)
        {
            enabled = false;
        }
    }
}
