using System;
using System.Collections.Generic;
using System.Globalization;
using System.Windows;
using System.Windows.Media;
using VfdCpuMeter.Models;
using VfdCpuMeter.Services;

namespace VfdCpuMeter.Rendering;

internal enum TextAlign
{
    Left,
    Center,
    Right,
}

internal sealed class TextSpec
{
    public string Text { get; init; } = string.Empty;

    public double X { get; init; }

    public double Y { get; init; }

    public double Size { get; init; }

    public TextAlign Align { get; init; }

    public Color Color { get; init; }

    public Color? GlowColor { get; init; }
}

internal sealed class LineSpec
{
    public Point From { get; init; }

    public Point To { get; init; }

    public Color Color { get; init; }

    public Color? GlowColor { get; init; }

    public double Thickness { get; init; } = 1.0;

    public bool RoundCaps { get; init; }
}

internal sealed class SegmentSpec
{
    public Rect Rect { get; init; }

    public double Radius { get; init; }

    public Color UnlitColor { get; init; }

    public Color LitColor { get; init; }

    public double Fill { get; init; }

    public bool InRedZone { get; init; }

    public Color DisplayColor => ColorUtil.Blend(UnlitColor, LitColor, Fill);
}

internal sealed class BarSpec
{
    public Rect Outer { get; init; }

    public double Radius { get; init; }

    public Color TrackFill { get; init; }

    public Color TrackBorder { get; init; }

    public double TrackBorderThickness { get; init; }

    public List<SegmentSpec> Segments { get; init; } = new();
}

internal sealed class MeterPlan
{
    public double Width { get; init; }

    public double Height { get; init; }

    public double Scale { get; init; }

    public double PixelsPerDip { get; init; }

    public Typeface Typeface { get; init; } = default!;

    public bool IsDark { get; init; }

    public bool IsUnlocked { get; init; }

    public bool SyntheticBold { get; init; }

    public Rect PanelRect { get; init; }

    public double CornerRadius { get; init; }

    public Color PanelTop { get; init; }

    public Color PanelBottom { get; init; }

    public Color ScanlineColor { get; init; }

    public double ScanlineStep { get; init; }

    public Color BorderColor { get; init; }

    public double BorderThickness { get; init; }

    public Color InnerBorderColor { get; init; }

    public double InnerBorderInset { get; init; }

    public double InnerBorderThickness { get; init; }

    public List<TextSpec> Texts { get; } = new();

    public List<BarSpec> Bars { get; } = new();

    public List<LineSpec> Lines { get; } = new();
}

/// <summary>Builds the layout plan and paints its three layers (background, blurred glow, crisp foreground).</summary>
internal static class MeterPainter
{
    private const int SegmentCount = 50;
    private const int RedStartSegment = 40; // 80 %
    private const double RedThresholdPercent = 80.0;

    private static readonly CultureInfo TextCulture = CultureInfo.GetCultureInfo("ja-JP");

    public static MeterPlan BuildPlan(
        double width,
        double height,
        MeterAppearance appearance,
        MeterSnapshot snapshot,
        bool unlocked,
        double pixelsPerDip)
    {
        width = Math.Max(1.0, width);
        height = Math.Max(1.0, height);

        var scale = Math.Clamp(Math.Min(width / 400.0, height / 296.0), 0.68, 4.0);
        var bg = appearance.Background;
        var accent = appearance.Accent;
        var dark = ColorUtil.IsDark(bg);
        var danger = dark
            ? Color.FromRgb(0xFF, 0x52, 0x5E)
            : Color.FromRgb(0xCF, 0x1E, 0x38);

        var family = FontCatalog.Resolve(appearance.FontFamily);
        var bold = appearance.Bold;
        var hasBoldFace = bold && HasBoldFace(family);
        var typeface = new Typeface(
            family,
            FontStyles.Normal,
            hasBoldFace ? FontWeights.Bold : FontWeights.Normal,
            FontStretches.Normal);

        var plan = new MeterPlan
        {
            Width = width,
            Height = height,
            Scale = scale,
            PixelsPerDip = pixelsPerDip,
            Typeface = typeface,
            IsDark = dark,
            IsUnlocked = unlocked,
            SyntheticBold = bold && !hasBoldFace,
            PanelRect = new Rect(0.75, 0.75, Math.Max(0.0, width - 1.5), Math.Max(0.0, height - 1.5)),
            CornerRadius = 15.0 * scale,
            PanelTop = dark ? ColorUtil.Lighten(bg, 0.055) : ColorUtil.Lighten(bg, 0.025),
            PanelBottom = dark ? ColorUtil.Darken(bg, 0.11) : ColorUtil.Darken(bg, 0.065),
            ScanlineColor = Color.FromArgb(26, 0, 0, 0),
            ScanlineStep = Math.Max(3.0, 3.0 * scale),
            BorderColor = ColorUtil.WithAlpha(accent, unlocked ? 0.92 : 0.56),
            BorderThickness = Math.Max(1.2, 1.3 * scale),
            InnerBorderColor = ColorUtil.WithAlpha(accent, unlocked ? 0.20 : 0.11),
            InnerBorderInset = 3.6 * scale,
            InnerBorderThickness = Math.Max(1.0, 0.9 * scale),
        };

        var padX = Math.Max(12.0, width * 0.042);
        var contentTop = height * 0.060;
        var footerY = height * 0.895;
        var contentBottom = footerY - height * 0.016;
        var sectionHeight = Math.Max(20.0, (contentBottom - contentTop) / 2.0);

        var titleSize = 27.0 * scale;
        var valueSize = 40.0 * scale;
        var subSize = Math.Clamp(12.5 * scale, 9.6, 38.0);
        var scaleSize = Math.Clamp(8.8 * scale, 7.8, 16.0);
        var footerSize = Math.Clamp(9.3 * scale, 8.0, 17.0);

        // Corner brackets (bright when unlocked)
        AddCornerBrackets(plan, width, height, scale, accent, unlocked);

        // Sections
        AddSection(plan, 0, "CPU", FormatPercent(snapshot.CpuPercent), "使用率", snapshot.CpuPercent,
            padX, width, contentTop, sectionHeight, scale, titleSize, valueSize, subSize, scaleSize,
            accent, danger, dark);
        AddSection(plan, 1, "RAM", FormatPercent(snapshot.RamPercent),
            string.Format(CultureInfo.InvariantCulture, "使用量 {0:0.0} / {1:0.0} GB", snapshot.RamUsedGb, snapshot.RamTotalGb),
            snapshot.RamPercent, padX, width, contentTop + sectionHeight, sectionHeight, scale, titleSize, valueSize, subSize,
            scaleSize, accent, danger, dark);

        // Footer: mode indicator only (LIVE = idle, ADJUST = unlocked / movable)
        AddText(plan, "CPU / MEMORY MONITOR", padX + 3.0 * scale, footerY, footerSize, accent, TextAlign.Left,
            unlocked ? 0.55 : 0.32, unlocked ? 0.95 : 0.82);
        AddText(plan, unlocked ? "ADJUST" : "LIVE", width - padX - 3.0 * scale, footerY, footerSize, accent,
            TextAlign.Right, 0.68, 0.96);

        return plan;
    }

    private static void AddSection(
        MeterPlan plan,
        int index,
        string title,
        string valueText,
        string subtitle,
        double percent,
        double padX,
        double width,
        double top,
        double sectionHeight,
        double scale,
        double titleSize,
        double valueSize,
        double subSize,
        double scaleSize,
        Color accent,
        Color danger,
        bool dark)
    {
        var valueX = width - padX - 2.0 * scale;
        var leftX = padX + 2.0 * scale;

        AddText(plan, title, leftX, top + 2.0 * scale, titleSize, accent, TextAlign.Left, 0.78, 0.98);
        AddText(plan, valueText, valueX, top, valueSize, accent, TextAlign.Right, 0.85, 1.0);
        AddText(plan, subtitle, leftX, top + sectionHeight * 0.34, subSize, accent, TextAlign.Left, 0.46, 0.92);

        var barX = padX;
        var barW = width - padX * 2.0;
        var barH = Math.Clamp(sectionHeight * 0.205, 11.0, sectionHeight * 0.26);
        var barY = top + sectionHeight * 0.52;

        var outer = new Rect(barX, barY, barW, barH);
        var trackFill = dark
            ? ColorUtil.Blend(ColorUtil.Darken(plan.PanelBottom, 0.30), Colors.Black, 0.20)
            : ColorUtil.Darken(plan.PanelBottom, 0.14);

        var inset = Math.Max(2.0, barH * 0.14);
        var innerX = barX + inset;
        var innerY = barY + inset;
        var innerW = Math.Max(1.0, barW - inset * 2.0);
        var innerH = Math.Max(1.0, barH - inset * 2.0);
        var gap = Math.Max(1.25 * scale, innerW * 0.0045);
        var segW = Math.Max(1.0, (innerW - gap * (SegmentCount - 1)) / SegmentCount);
        var segRadius = Math.Min(innerH * 0.28, 2.2 * scale);

        var bar = new BarSpec
        {
            Outer = outer,
            Radius = barH * 0.30,
            TrackFill = trackFill,
            TrackBorder = ColorUtil.WithAlpha(accent, 0.42),
            TrackBorderThickness = Math.Max(1.0, 1.0 * scale),
        };

        var clamped = Math.Clamp(percent, 0.0, 100.0);
        var litSegments = clamped / 100.0 * SegmentCount;

        for (var i = 0; i < SegmentCount; i++)
        {
            var inRed = i >= RedStartSegment;
            var litColor = inRed ? danger : accent;
            var unlitColor = ColorUtil.Blend(trackFill, litColor, inRed ? 0.34 : 0.20);
            var fill = Math.Clamp(litSegments - i, 0.0, 1.0);

            bar.Segments.Add(new SegmentSpec
            {
                Rect = new Rect(innerX + i * (segW + gap), innerY, segW, innerH),
                Radius = segRadius,
                UnlitColor = unlitColor,
                LitColor = litColor,
                Fill = fill,
                InRedZone = inRed,
            });
        }

        plan.Bars.Add(bar);

        // Scale labels 0..100 with the 80 mark in red.
        var labelY = barY + barH + 4.4 * scale;
        for (var step = 0; step <= 5; step++)
        {
            var fraction = step / 5.0;
            var isThreshold = step == 4;
            var label = ((int)Math.Round(fraction * 100.0)).ToString(CultureInfo.InvariantCulture);
            var x = innerX + fraction * innerW;
            var align = step == 0 ? TextAlign.Left : step == 5 ? TextAlign.Right : TextAlign.Center;
            var color = isThreshold ? danger : accent;
            AddText(plan, label, x, labelY, scaleSize, color, align, isThreshold ? 0.82 : 0.28, isThreshold ? 1.0 : 0.80);
        }

        // Red threshold tick above the "80" label.
        var tickX = innerX + (RedThresholdPercent / 100.0) * innerW;
        plan.Lines.Add(new LineSpec
        {
            From = new Point(tickX, barY + barH + 1.2 * scale),
            To = new Point(tickX, barY + barH + 3.6 * scale),
            Color = danger,
            GlowColor = ColorUtil.WithAlpha(danger, 0.85),
            Thickness = Math.Max(1.2, 1.4 * scale),
            RoundCaps = true,
        });
    }

    private static void AddCornerBrackets(MeterPlan plan, double width, double height, double scale, Color accent, bool unlocked)
    {
        var inset = 5.5 * scale;
        var len = Math.Min(20.0 * scale, Math.Min(width, height) * 0.085);
        var thickness = Math.Max(1.5, 1.9 * scale);
        var color = ColorUtil.WithAlpha(accent, unlocked ? 0.95 : 0.42);
        Color? glow = unlocked ? ColorUtil.WithAlpha(accent, 0.78) : null;

        void Add(Point a, Point b) => plan.Lines.Add(new LineSpec
        {
            From = a,
            To = b,
            Color = color,
            GlowColor = glow,
            Thickness = thickness,
            RoundCaps = true,
        });

        // Top-left
        Add(new Point(inset, inset + len), new Point(inset, inset));
        Add(new Point(inset, inset), new Point(inset + len, inset));
        // Top-right
        Add(new Point(width - inset - len, inset), new Point(width - inset, inset));
        Add(new Point(width - inset, inset), new Point(width - inset, inset + len));
        // Bottom-left
        Add(new Point(inset, height - inset - len), new Point(inset, height - inset));
        Add(new Point(inset, height - inset), new Point(inset + len, height - inset));
        // Bottom-right
        Add(new Point(width - inset - len, height - inset), new Point(width - inset, height - inset));
        Add(new Point(width - inset, height - inset), new Point(width - inset, height - inset - len));
    }

    private static void AddText(
        MeterPlan plan,
        string text,
        double x,
        double y,
        double size,
        Color color,
        TextAlign align,
        double glowAlpha,
        double textAlpha)
    {
        plan.Texts.Add(new TextSpec
        {
            Text = text,
            X = x,
            Y = y,
            Size = size,
            Align = align,
            Color = ColorUtil.WithAlpha(color, textAlpha),
            GlowColor = glowAlpha > 0.0 ? ColorUtil.WithAlpha(color, glowAlpha) : null,
        });
    }

    private static string FormatPercent(double value) =>
        string.Format(CultureInfo.InvariantCulture, "{0:0.0}%", Math.Clamp(value, 0.0, 100.0));

    // ---------------------------------------------------------------------
    // Layer painting
    // ---------------------------------------------------------------------

    public static void DrawBack(DrawingContext dc, MeterPlan plan)
    {
        var gradient = new LinearGradientBrush(plan.PanelTop, plan.PanelBottom, 90.0);
        gradient.Freeze();
        dc.DrawRoundedRectangle(gradient, null, plan.PanelRect, plan.CornerRadius, plan.CornerRadius);

        dc.PushClip(new RectangleGeometry(plan.PanelRect, plan.CornerRadius, plan.CornerRadius));
        var pen = ColorUtil.Pen(plan.ScanlineColor, 1.0);
        for (var y = plan.ScanlineStep; y < plan.Height; y += plan.ScanlineStep)
        {
            dc.DrawLine(pen, new Point(0, y), new Point(plan.Width, y));
        }

        dc.Pop();
    }

    public static void DrawGlow(DrawingContext dc, MeterPlan plan)
    {
        foreach (var bar in plan.Bars)
        {
            foreach (var segment in bar.Segments)
            {
                if (segment.Fill <= 0.035)
                {
                    continue;
                }

                var alpha = Math.Min(0.92, 0.34 + 0.56 * segment.Fill);
                var brush = ColorUtil.Brush(ColorUtil.WithAlpha(segment.LitColor, alpha));
                dc.DrawRoundedRectangle(brush, null, segment.Rect, segment.Radius, segment.Radius);
            }
        }

        foreach (var line in plan.Lines)
        {
            if (line.GlowColor is not { } glowColor)
            {
                continue;
            }

            var pen = new Pen(ColorUtil.Brush(glowColor), line.Thickness)
            {
                StartLineCap = line.RoundCaps ? PenLineCap.Round : PenLineCap.Flat,
                EndLineCap = line.RoundCaps ? PenLineCap.Round : PenLineCap.Flat,
            };
            pen.Freeze();
            dc.DrawLine(pen, line.From, line.To);
        }

        foreach (var text in plan.Texts)
        {
            if (text.GlowColor is not { } glowColor)
            {
                continue;
            }

            DrawText(dc, plan, text, glowColor);
        }
    }

    public static void DrawFront(DrawingContext dc, MeterPlan plan)
    {
        // Bars
        foreach (var bar in plan.Bars)
        {
            dc.DrawRoundedRectangle(ColorUtil.Brush(bar.TrackFill), null, bar.Outer, bar.Radius, bar.Radius);

            foreach (var segment in bar.Segments)
            {
                var brush = ColorUtil.Brush(segment.DisplayColor);
                dc.DrawRoundedRectangle(brush, null, segment.Rect, segment.Radius, segment.Radius);
            }

            var trackPen = ColorUtil.Pen(bar.TrackBorder, bar.TrackBorderThickness);
            dc.DrawRoundedRectangle(null, trackPen, bar.Outer, bar.Radius, bar.Radius);
        }

        // Lines (divider, corner brackets, threshold ticks)
        foreach (var line in plan.Lines)
        {
            var pen = new Pen(ColorUtil.Brush(line.Color), line.Thickness)
            {
                StartLineCap = line.RoundCaps ? PenLineCap.Round : PenLineCap.Flat,
                EndLineCap = line.RoundCaps ? PenLineCap.Round : PenLineCap.Flat,
            };
            pen.Freeze();
            dc.DrawLine(pen, line.From, line.To);
        }

        // Crisp text
        foreach (var text in plan.Texts)
        {
            DrawText(dc, plan, text, text.Color);
        }

        // Panel frame
        var borderPen = ColorUtil.Pen(plan.BorderColor, plan.BorderThickness);
        dc.DrawRoundedRectangle(null, borderPen, plan.PanelRect, plan.CornerRadius, plan.CornerRadius);

        var inset = plan.InnerBorderInset;
        var innerRect = new Rect(inset, inset, Math.Max(0.0, plan.Width - inset * 2.0), Math.Max(0.0, plan.Height - inset * 2.0));
        var innerRadius = Math.Max(2.0, plan.CornerRadius - inset);
        dc.DrawRoundedRectangle(null, ColorUtil.Pen(plan.InnerBorderColor, plan.InnerBorderThickness), innerRect, innerRadius, innerRadius);
    }

    /// <summary>True when the family ships a real bold face; otherwise bold is synthesized with an outline stroke.</summary>
    internal static bool HasBoldFace(FontFamily family)
    {
        try
        {
            foreach (var typeface in family.GetTypefaces())
            {
                if (typeface.Style == FontStyles.Normal &&
                    typeface.Stretch == FontStretches.Normal &&
                    typeface.Weight.ToOpenTypeWeight() >= 600)
                {
                    return true;
                }
            }
        }
        catch (Exception)
        {
            // Font information is best-effort; fall back to a synthetic bold.
        }

        return false;
    }

    /// <summary>Draws text, applying a rounded outline stroke when the bold style has to be synthesized.</summary>
    internal static void DrawFormattedText(DrawingContext dc, FormattedText formatted, Brush brush, Point origin, bool syntheticBold, double fontSize)
    {
        if (!syntheticBold)
        {
            dc.DrawText(formatted, origin);
            return;
        }

        var geometry = formatted.BuildGeometry(origin);
        var pen = new Pen(brush, Math.Max(0.55, fontSize * 0.052))
        {
            LineJoin = PenLineJoin.Round,
            StartLineCap = PenLineCap.Round,
            EndLineCap = PenLineCap.Round,
        };
        pen.Freeze();
        dc.DrawGeometry(brush, pen, geometry);
    }

    private static void DrawText(DrawingContext dc, MeterPlan plan, TextSpec spec, Color color)
    {
        var brush = ColorUtil.Brush(color);
        var formatted = new FormattedText(
            spec.Text,
            TextCulture,
            FlowDirection.LeftToRight,
            plan.Typeface,
            spec.Size,
            brush,
            plan.PixelsPerDip);

        var x = spec.Align switch
        {
            TextAlign.Right => spec.X - formatted.Width,
            TextAlign.Center => spec.X - formatted.Width / 2.0,
            _ => spec.X,
        };

        DrawFormattedText(dc, formatted, brush, new Point(x, spec.Y), plan.SyntheticBold, spec.Size);
    }
}
