using System;
using System.Globalization;
using System.Windows;
using System.Windows.Media;
using VfdCpuMeter.Models;
using VfdCpuMeter.Rendering;
using VfdCpuMeter.Services;

namespace VfdCpuMeter.Controls;

/// <summary>
/// Single-line font sample for the settings screen. Uses the same typeface selection and synthetic-bold
/// stroke as the meter, so what is shown here matches the meter face.
/// </summary>
public sealed class FontPreviewControl : FrameworkElement
{
    private static readonly CultureInfo TextCulture = CultureInfo.GetCultureInfo("ja-JP");

    private string _text = "CPU 18.8%　RAM 46.4%　使用率 0123456789";
    private string _fontFamilyName = AppSettings.DefaultFontFamily;
    private bool _bold;
    private double _fontSize = 15.0;
    private Color _foreground = Color.FromRgb(0xD9, 0xEE, 0xF2);

    public FontPreviewControl()
    {
        ClipToBounds = true;
        UseLayoutRounding = true;
    }

    public string Text
    {
        get => _text;
        set
        {
            var text = value ?? string.Empty;
            if (_text == text)
            {
                return;
            }

            _text = text;
            InvalidateVisual();
        }
    }

    public string FontFamilyName
    {
        get => _fontFamilyName;
        set
        {
            var name = string.IsNullOrWhiteSpace(value) ? AppSettings.DefaultFontFamily : value;
            if (string.Equals(_fontFamilyName, name, StringComparison.Ordinal))
            {
                return;
            }

            _fontFamilyName = name;
            InvalidateVisual();
        }
    }

    public bool Bold
    {
        get => _bold;
        set
        {
            if (_bold == value)
            {
                return;
            }

            _bold = value;
            InvalidateVisual();
        }
    }

    public double FontSize
    {
        get => _fontSize;
        set
        {
            if (Math.Abs(_fontSize - value) < 0.001 || !double.IsFinite(value))
            {
                return;
            }

            _fontSize = value;
            InvalidateVisual();
        }
    }

    public Color Foreground
    {
        get => _foreground;
        set
        {
            if (_foreground == value)
            {
                return;
            }

            _foreground = value;
            InvalidateVisual();
        }
    }

    protected override void OnRender(DrawingContext dc)
    {
        if (ActualWidth < 1.0 || ActualHeight < 1.0)
        {
            return;
        }

        var family = FontCatalog.Resolve(_fontFamilyName);
        var syntheticBold = _bold && !MeterPainter.HasBoldFace(family);
        var weight = _bold && !syntheticBold ? FontWeights.Bold : FontWeights.Normal;
        var typeface = new Typeface(family, FontStyles.Normal, weight, FontStretches.Normal);
        var dpi = VisualTreeHelper.GetDpi(this);
        var brush = ColorUtil.Brush(_foreground);
        var formatted = new FormattedText(
            _text,
            TextCulture,
            FlowDirection.LeftToRight,
            typeface,
            _fontSize,
            brush,
            dpi.PixelsPerDip)
        {
            MaxTextWidth = Math.Max(1.0, ActualWidth - 2.0),
            MaxLineCount = 1,
            Trimming = TextTrimming.CharacterEllipsis,
        };

        var y = Math.Max(0.0, (ActualHeight - formatted.Height) / 2.0);
        MeterPainter.DrawFormattedText(dc, formatted, brush, new Point(0, y), syntheticBold, _fontSize);
    }
}
