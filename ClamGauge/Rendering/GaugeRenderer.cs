namespace ClamGauge.Rendering;

using System.Globalization;

using ClamGauge.Layout;

using SkiaExtension;

using SkiaSharp;
using SkiaSharp.Views.Maui;

internal sealed class GaugeRenderer : IDisposable
{
    private const float BackgroundOverlap = 1.5f;

    private readonly FontResolver fonts;
    private readonly SKPaint paint = new() { IsAntialias = true };
    private readonly SKColor[] gradientColors = new SKColor[2];
    private readonly GaugeShaderSlot backgroundShader = new();
    private readonly GaugeShaderSlot bezelOuterShader = new();
    private readonly GaugeShaderSlot bezelInnerShader = new();
    private readonly GaugeShaderSlot arcShader = new();
    private readonly List<GaugeShaderSlot> rangeShaders = [];
    private readonly GaugeShaderSlot pivotShader = new();
    private readonly Dictionary<double, string> formattedLabels = [];
    private (GaugeTextFormat? Format, CultureInfo? Culture, double MinValue, double MaxValue, double Interval) formattedLabelsKey;
    private (double Value, GaugeTextFormat? Format, CultureInfo? Culture) formattedValueKey;
    private string formattedValue = String.Empty;
    private (GaugeTextFormat? Format, CultureInfo? Culture) zeroTextKey;
    private string negativeZeroText = String.Empty;
    private string zeroText = String.Empty;
    private (float EndRadius, float StartHalfWidth, float EndHalfWidth) needleKey;
    private SKPath? leftNeedle;
    private SKPath? rightNeedle;

    public int Measurements => fonts.Measurements;

    public GaugeRenderer(string fontFamily)
    {
        fonts = new FontResolver(fontFamily);
    }

    public void Dispose()
    {
        fonts.Dispose();
        paint.Dispose();
        backgroundShader.Dispose();
        bezelOuterShader.Dispose();
        bezelInnerShader.Dispose();
        arcShader.Dispose();
        pivotShader.Dispose();
        foreach (var slot in rangeShaders)
        {
            slot.Dispose();
        }

        rangeShaders.Clear();
        leftNeedle?.Dispose();
        rightNeedle?.Dispose();
    }

    public string FormatLabel(GaugeRenderState state, double value)
    {
        ArgumentNullException.ThrowIfNull(state);
        if (state.LabelFormatter is { } formatter)
        {
            return formatter(value);
        }

        if (state.LabelConverter is { } converter)
        {
            var label = converter.Convert(value, typeof(string), null, CultureInfo.CurrentCulture);
            return (label == Binding.DoNothing) || (label == BindableProperty.UnsetValue) ? String.Empty : Convert.ToString(label, CultureInfo.CurrentCulture) ?? String.Empty;
        }

        return FormatNumber(state.LabelFormat, value);
    }

    public string FormatValue(GaugeRenderState state)
    {
        ArgumentNullException.ThrowIfNull(state);
        return FormatNumber(state.ValueFormat, state.DisplayValue);
    }

    public static SKColor GetPivotHighlight(SKColor color) =>
        new((byte)Math.Min(color.Red + 80, 255), (byte)Math.Min(color.Green + 50, 255), (byte)Math.Min(color.Blue + 40, 255), color.Alpha);

    public static (SKColor Start, SKColor End) GetRangeColors(GaugeSegment range, GaugeScale scale)
    {
        var start = range.StartColor.ToSKColor();
        if (range.EndColor is not { } rangeEnd)
        {
            return (start, start);
        }

        var end = rangeEnd.ToSKColor();
        return (start.Lerp(end, GetRangeFraction(range, Math.Max(range.StartValue, scale.MinValue), 0)), start.Lerp(end, GetRangeFraction(range, Math.Min(range.EndValue, scale.MaxValue), 1)));
    }

    public void Render(SKCanvas canvas, float width, float height, GaugeRenderState state)
    {
        ArgumentNullException.ThrowIfNull(canvas);
        ArgumentNullException.ThrowIfNull(state);
        canvas.Clear();
        if ((width <= 0) || (height <= 0) || (state.MaxValue <= state.MinValue))
        {
            return;
        }

        var geometry = new GaugeGeometry(width, height, state.BezelOuterThickness, state.BezelInnerThickness, state.ArcInnerExtent, state.ArcOuterExtent);
        if (geometry.Radius <= 0)
        {
            return;
        }

        var scale = new GaugeScale(state.MinValue, state.MaxValue, state.StartAngle, state.SweepAngle);
        DrawBackground(canvas, geometry, state);
        DrawBezel(canvas, geometry, state);
        if (geometry.ArcThickness > 0)
        {
            DrawArcTrack(canvas, geometry, state);
            if (state.Ranges.Count == 0)
            {
                DrawArcFill(canvas, geometry, state);
            }
            else
            {
                DrawRanges(canvas, geometry, scale, state);
            }
        }

        DrawTicks(canvas, geometry, scale, state.MinorTickInterval, state.MinorTickInnerExtent, state.MinorTickOuterExtent, state.MinorTickThickness, state.MinorTickColor);
        DrawTicks(canvas, geometry, scale, state.MajorTickInterval, state.MajorTickInnerExtent, state.MajorTickOuterExtent, state.MajorTickThickness, state.MajorTickColor);
        DrawLabels(canvas, geometry, scale, state);
        DrawCenterValue(canvas, geometry, state);
        DrawNeedle(canvas, geometry, scale, state);
        DrawPivot(canvas, geometry, state);
    }

    private SKPaint Fill(SKColor color)
    {
        paint.Style = SKPaintStyle.Fill;
        paint.Shader = null;
        paint.Color = color;
        return paint;
    }

    private SKPaint FillShader(SKShader shader)
    {
        paint.Style = SKPaintStyle.Fill;
        paint.Color = SKColors.Black;
        paint.Shader = shader;
        return paint;
    }

    private SKPaint Stroke(float width, SKColor color)
    {
        paint.Style = SKPaintStyle.Stroke;
        paint.StrokeWidth = width;
        paint.Shader = null;
        paint.Color = color;
        return paint;
    }

    private SKPaint StrokeShader(float width, SKShader shader)
    {
        paint.Style = SKPaintStyle.Stroke;
        paint.StrokeWidth = width;
        paint.Color = SKColors.Black;
        paint.Shader = shader;
        return paint;
    }

    private SKColor[] GetColors(SKColor startColor, SKColor endColor)
    {
        gradientColors[0] = startColor;
        gradientColors[1] = endColor;
        return gradientColors;
    }

    private SKShader GetLinearShader(GaugeShaderSlot slot, float cx, float cy, float radius, SKColor startColor, SKColor endColor)
    {
        var key = new GaugeShaderKey(cx, cy, radius, 0, startColor, endColor);
        return slot.Find(key) ?? slot.Store(key, SKShader.CreateLinearGradient(new SKPoint(cx - radius, cy - radius), new SKPoint(cx + radius, cy + radius), GetColors(startColor, endColor), null, SKShaderTileMode.Clamp));
    }

    private SKShader GetArcShader(GaugeShaderSlot slot, GaugeGeometry geometry, float startAngle, float sweepAngle, SKColor startColor, SKColor endColor)
    {
        var key = new GaugeShaderKey(geometry.CenterX, geometry.CenterY, startAngle, sweepAngle, startColor, endColor);
        return slot.Find(key) ?? slot.Store(key, AngleHelper.CreateArcGradient(new SKPoint(geometry.CenterX, geometry.CenterY), AngleHelper.ToSkiaAngle(startAngle), sweepAngle, GetColors(startColor, endColor)));
    }

    //--------------------------------------------------------------------------------
    // Face
    //--------------------------------------------------------------------------------

    private void DrawBackground(SKCanvas canvas, GaugeGeometry geometry, GaugeRenderState state)
    {
        var gradient = state.GaugeBackgroundEndColor.Alpha > 0f;
        if (!gradient && (state.GaugeBackgroundStartColor.Alpha <= 0f))
        {
            return;
        }

        var radius = MathF.Min(geometry.Radius + BackgroundOverlap, geometry.OuterRadius);
        var cx = geometry.CenterX;
        var cy = geometry.CenterY;
        var fill = gradient
            ? FillShader(GetLinearShader(backgroundShader, cx, cy, radius, state.GaugeBackgroundStartColor.ToSKColor(), state.GaugeBackgroundEndColor.ToSKColor()))
            : Fill(state.GaugeBackgroundStartColor.ToSKColor());
        canvas.DrawCircle(cx, cy, radius, fill);
    }

    private void DrawBezel(SKCanvas canvas, GaugeGeometry geometry, GaugeRenderState state)
    {
        var cx = geometry.CenterX;
        var cy = geometry.CenterY;
        var outer = geometry.OuterRadius;
        if (state.BezelOuterThickness > 0)
        {
            var radius = outer - (state.BezelOuterThickness / 2f);
            DrawRing(canvas, bezelOuterShader, cx, cy, radius, state.BezelOuterThickness, outer, state.BezelOuterStartColor, state.BezelOuterEndColor);
        }

        if (state.BezelInnerThickness > 0)
        {
            var radius = outer - state.BezelOuterThickness - (state.BezelInnerThickness / 2f);
            DrawRing(canvas, bezelInnerShader, cx, cy, radius, state.BezelInnerThickness, radius, state.BezelInnerStartColor, state.BezelInnerEndColor);
        }
    }

    private void DrawRing(SKCanvas canvas, GaugeShaderSlot slot, float cx, float cy, float radius, float thickness, float gradientRadius, Color startColor, Color endColor) =>
        canvas.DrawCircle(cx, cy, radius, StrokeShader(thickness, GetLinearShader(slot, cx, cy, gradientRadius, startColor.ToSKColor(), endColor.ToSKColor())));

    //--------------------------------------------------------------------------------
    // Arc
    //--------------------------------------------------------------------------------

    private void DrawArcTrack(SKCanvas canvas, GaugeGeometry geometry, GaugeRenderState state)
    {
        if (state.ArcTrackColor.Alpha <= 0f)
        {
            return;
        }

        DrawArc(canvas, geometry, state.StartAngle, state.SweepAngle, Stroke(geometry.ArcThickness, state.ArcTrackColor.ToSKColor()));
    }

    private void DrawArcFill(SKCanvas canvas, GaugeGeometry geometry, GaugeRenderState state)
    {
        if (state.SweepAngle <= 0)
        {
            return;
        }

        DrawGradientArc(canvas, geometry, arcShader, state.StartAngle, state.SweepAngle, state.ArcStartColor.ToSKColor(), state.ArcEndColor.ToSKColor());
    }

    private void DrawRanges(SKCanvas canvas, GaugeGeometry geometry, GaugeScale scale, GaugeRenderState state)
    {
        var ranges = state.Ranges;
        // ReSharper disable once ForCanBeConvertedToForeach
        for (var i = 0; i < ranges.Count; i++)
        {
            var range = ranges[i].Segment;
            if (scale.TryGetArc(range.StartValue, range.EndValue, out var startAngle, out var sweepAngle))
            {
                var (startColor, endColor) = GetRangeColors(range, scale);
                DrawGradientArc(canvas, geometry, GetRangeShader(i), startAngle, sweepAngle, startColor, endColor);
            }
        }

        for (var i = rangeShaders.Count - 1; i >= ranges.Count; i--)
        {
            rangeShaders[i].Dispose();
            rangeShaders.RemoveAt(i);
        }
    }

    private GaugeShaderSlot GetRangeShader(int index)
    {
        while (rangeShaders.Count <= index)
        {
            rangeShaders.Add(new GaugeShaderSlot());
        }

        return rangeShaders[index];
    }

    private static float GetRangeFraction(GaugeSegment range, double value, float fallback)
    {
        var fraction = ((value / 2) - (range.StartValue / 2)) / ((range.EndValue / 2) - (range.StartValue / 2));
        return Double.IsFinite(fraction) ? (float)fraction : fallback;
    }

    private void DrawGradientArc(SKCanvas canvas, GaugeGeometry geometry, GaugeShaderSlot slot, float startAngle, float sweepAngle, SKColor startColor, SKColor endColor) =>
        DrawArc(canvas, geometry, startAngle, sweepAngle, StrokeShader(geometry.ArcThickness, GetArcShader(slot, geometry, startAngle, sweepAngle, startColor, endColor)));

    private static void DrawArc(SKCanvas canvas, GaugeGeometry geometry, float startAngle, float sweepAngle, SKPaint arcPaint) =>
        canvas.DrawArc(new SKPoint(geometry.CenterX, geometry.CenterY), geometry.ArcRadius, AngleHelper.ToSkiaAngle(startAngle), sweepAngle, false, arcPaint);

    //--------------------------------------------------------------------------------
    // Scale
    //--------------------------------------------------------------------------------

    private void DrawTicks(SKCanvas canvas, GaugeGeometry geometry, GaugeScale scale, double interval, float innerExtent, float outerExtent, float thickness, Color color)
    {
        if ((interval <= 0) || (thickness <= 0))
        {
            return;
        }

        var tickPaint = Stroke(thickness, color.ToSKColor());
        var marks = scale.GetMarks(interval);
        for (var i = 0; i < marks.Count; i++)
        {
            var angle = scale.ToAngle(marks.GetValue(i));
            canvas.DrawLine(geometry.GetPoint(angle, innerExtent), geometry.GetPoint(angle, outerExtent), tickPaint);
        }
    }

    private void DrawLabels(SKCanvas canvas, GaugeGeometry geometry, GaugeScale scale, GaugeRenderState state)
    {
        if (state.LabelInterval <= 0)
        {
            return;
        }

        var labelPaint = Fill(state.LabelColor.ToSKColor());
        var metrics = fonts.GetMetrics(state.LabelFontSize, false);
        var marks = scale.GetMarks(state.LabelInterval);
        for (var i = 0; i < marks.Count; i++)
        {
            var value = marks.GetValue(i);
            var label = GetFormattedLabel(state, value);
            if (String.IsNullOrEmpty(label))
            {
                continue;
            }

            var point = geometry.GetPoint(scale.ToAngle(value), state.LabelExtent);
            canvas.DrawText(fonts.CreateText(label, state.LabelFontSize, false), point.X, metrics.GetCenterBaseline(point.Y), SKTextAlign.Center, labelPaint);
        }
    }

    private string GetFormattedLabel(GaugeRenderState state, double value)
    {
        if ((state.LabelFormatter is not null) || (state.LabelConverter is not null))
        {
            return FormatLabel(state, value);
        }

        var key = (state.LabelFormat, CultureInfo.CurrentCulture, state.MinValue, state.MaxValue, state.LabelInterval);
        if (formattedLabelsKey != key)
        {
            formattedLabels.Clear();
            formattedLabelsKey = key;
        }

        if (!formattedLabels.TryGetValue(value, out var label))
        {
            label = FormatLabel(state, value);
            formattedLabels[value] = label;
        }

        return label;
    }

    //--------------------------------------------------------------------------------
    // Center value
    //--------------------------------------------------------------------------------

    private void DrawCenterValue(SKCanvas canvas, GaugeGeometry geometry, GaugeRenderState state)
    {
        if (!state.ValueVisible || !Double.IsFinite(state.DisplayValue))
        {
            return;
        }

        var x = geometry.CenterX;
        var y = geometry.CenterY + (geometry.Radius * state.ValueOffsetY);
        var valueText = fonts.CreateText(GetFormattedValue(state), state.ValueFontSize, false);
        var valueMetrics = fonts.GetMetrics(state.ValueFontSize, false);
        var valueColor = state.ValueColor.ToSKColor();
        var unit = state.Unit;
        if (String.IsNullOrEmpty(unit))
        {
            canvas.DrawText(valueText, x, valueMetrics.GetCenterBaseline(y), SKTextAlign.Center, Fill(valueColor));
            return;
        }

        var unitText = fonts.CreateText(unit, state.UnitFontSize, false);
        var unitMetrics = fonts.GetMetrics(state.UnitFontSize, false);
        var unitColor = state.UnitColor.ToSKColor();
        if (state.UnitPosition == GaugeUnitPosition.Bottom)
        {
            var (valueBaseline, unitBaseline) = GaugeTextLayout.StackBaselines(y, valueMetrics.Ascent, valueMetrics.Descent, unitMetrics.Ascent, unitMetrics.Descent);
            canvas.DrawText(valueText, x, valueBaseline, SKTextAlign.Center, Fill(valueColor));
            canvas.DrawText(unitText, x, unitBaseline, SKTextAlign.Center, Fill(unitColor));
        }
        else
        {
            var (valueStart, unitStart) = GaugeTextLayout.RowStarts(x, valueText.Width, unitText.Width);
            canvas.DrawText(valueText, valueStart, valueMetrics.GetCenterBaseline(y), SKTextAlign.Left, Fill(valueColor));
            canvas.DrawText(unitText, unitStart, unitMetrics.GetCenterBaseline(y), SKTextAlign.Left, Fill(unitColor));
        }
    }

    private string GetFormattedValue(GaugeRenderState state)
    {
        var key = (state.DisplayValue, state.ValueFormat, CultureInfo.CurrentCulture);
        if (formattedValueKey != key)
        {
            formattedValue = FormatValue(state);
            formattedValueKey = key;
        }

        return formattedValue;
    }

    private string FormatNumber(GaugeTextFormat format, double value)
    {
        var culture = CultureInfo.CurrentCulture;
        var text = format.Format(value, culture);
        if (!Double.IsNegative(value))
        {
            return text;
        }

        var key = (format, culture);
        if (zeroTextKey != key)
        {
            zeroTextKey = key;
            negativeZeroText = format.Format(Double.NegativeZero, culture);
            zeroText = format.Format(0d, culture);
        }

        return String.Equals(text, negativeZeroText, StringComparison.Ordinal) ? zeroText : text;
    }

    //--------------------------------------------------------------------------------
    // Needle
    //--------------------------------------------------------------------------------

    private void DrawNeedle(SKCanvas canvas, GaugeGeometry geometry, GaugeScale scale, GaugeRenderState state)
    {
        if (!Double.IsFinite(state.DisplayValue))
        {
            return;
        }

        var angle = scale.ToAngle(Math.Clamp(state.DisplayValue, state.MinValue, state.MaxValue));
        var (left, right) = GetNeedlePaths(geometry.Radius * state.NeedleEndExtent, state.NeedleStartWidth / 2f, state.NeedleEndWidth / 2f);

        canvas.Save();
        canvas.Translate(geometry.CenterX, geometry.CenterY);
        canvas.RotateDegrees(angle);
        canvas.DrawPath(left, Fill(state.NeedleLeftColor.ToSKColor()));
        canvas.DrawPath(right, Fill(state.NeedleRightColor.ToSKColor()));
        canvas.Restore();
    }

    private (SKPath Left, SKPath Right) GetNeedlePaths(float endRadius, float startHalfWidth, float endHalfWidth)
    {
        var key = (endRadius, startHalfWidth, endHalfWidth);
        if ((leftNeedle is null) || (rightNeedle is null) || (needleKey != key))
        {
            leftNeedle?.Dispose();
            rightNeedle?.Dispose();
            leftNeedle = CreateNeedleHalf(-startHalfWidth, -endHalfWidth, endRadius);
            rightNeedle = CreateNeedleHalf(startHalfWidth, endHalfWidth, endRadius);
            needleKey = key;
        }

        return (leftNeedle, rightNeedle);
    }

    private static SKPath CreateNeedleHalf(float startX, float endX, float endRadius)
    {
        using var builder = new SKPathBuilder();
        builder.MoveTo(startX, 0f);
        builder.LineTo(endX, -endRadius);
        builder.LineTo(0f, -endRadius);
        builder.LineTo(0f, 0f);
        builder.Close();
        return builder.Detach();
    }

    private void DrawPivot(SKCanvas canvas, GaugeGeometry geometry, GaugeRenderState state)
    {
        var radius = state.PivotRadius;
        if (radius <= 0)
        {
            return;
        }

        var color = state.PivotColor.ToSKColor();
        var highlight = GetPivotHighlight(color);
        var cx = geometry.CenterX;
        var cy = geometry.CenterY;
        var key = new GaugeShaderKey(cx, cy, radius, 0, highlight, color);
        var shader = pivotShader.Find(key) ?? pivotShader.Store(key, SKShader.CreateRadialGradient(new SKPoint(cx - (radius * 0.25f), cy - (radius * 0.25f)), radius * 1.1f, GetColors(highlight, color), null, SKShaderTileMode.Clamp));
        canvas.DrawCircle(cx, cy, radius, FillShader(shader));
    }
}
