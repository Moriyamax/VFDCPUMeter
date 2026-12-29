using System;
using VfdCpuMeter.Services;

namespace VfdCpuMeter.Models;

/// <summary>Persistent user settings. Property names are compatible with the original app's JSON.</summary>
public sealed class AppSettings
{
    public const string DefaultBackgroundColor = "#071A2E";
    public const string DefaultFontColor = "#7DFFE2";
    public const string DefaultFontFamily = "DotGothic16";
    public const double DefaultBackgroundOpacity = 0.78;
    public const double DefaultWidth = 400;
    public const double DefaultHeight = 296;
    public const double MinWidth = 330;
    public const double MinHeight = 220;
    public const double MaxWidth = 1200;
    public const double MaxHeight = 900;
    public const double MinOpacity = 0.40;

    public string BackgroundColor { get; set; } = DefaultBackgroundColor;

    public double BackgroundOpacity { get; set; } = DefaultBackgroundOpacity;

    public string FontFamily { get; set; } = DefaultFontFamily;

    /// <summary>When true the meter text is drawn bold (synthesized for the bundled DotGothic16).</summary>
    public bool FontBold { get; set; }

    /// <summary>Kept for JSON compatibility with the original app; layout scales automatically.</summary>
    public double FontSize { get; set; } = 12;

    public string FontColor { get; set; } = DefaultFontColor;

    public double? WindowLeft { get; set; }

    public double? WindowTop { get; set; }

    public double WindowWidth { get; set; } = DefaultWidth;

    public double WindowHeight { get; set; } = DefaultHeight;

    /// <summary>When true, the meter fades away and becomes click-through while hovered in idle mode.</summary>
    public bool HoverPassThrough { get; set; } = true;

    public static AppSettings CreateDefault() => new();

    public void ResetAll()
    {
        BackgroundColor = DefaultBackgroundColor;
        BackgroundOpacity = DefaultBackgroundOpacity;
        FontFamily = DefaultFontFamily;
        FontBold = false;
        FontSize = 12;
        FontColor = DefaultFontColor;
        WindowLeft = null;
        WindowTop = null;
        WindowWidth = DefaultWidth;
        WindowHeight = DefaultHeight;
        HoverPassThrough = true;
    }

    public void Normalize()
    {
        if (!ColorUtil.TryParse(BackgroundColor, out _))
        {
            BackgroundColor = DefaultBackgroundColor;
        }
        else
        {
            BackgroundColor = ColorUtil.ToHex(ColorUtil.Parse(BackgroundColor, ColorUtil.Parse(DefaultBackgroundColor, System.Windows.Media.Colors.Black)));
        }

        if (!ColorUtil.TryParse(FontColor, out _))
        {
            FontColor = DefaultFontColor;
        }
        else
        {
            FontColor = ColorUtil.ToHex(ColorUtil.Parse(FontColor, ColorUtil.Parse(DefaultFontColor, System.Windows.Media.Colors.White)));
        }

        if (string.IsNullOrWhiteSpace(FontFamily))
        {
            FontFamily = DefaultFontFamily;
        }
        else
        {
            FontFamily = FontFamily.Trim();
        }

        FontSize = 12;
        BackgroundOpacity = double.IsFinite(BackgroundOpacity)
            ? Math.Clamp(BackgroundOpacity, MinOpacity, 1.0)
            : DefaultBackgroundOpacity;

        WindowWidth = double.IsFinite(WindowWidth)
            ? Math.Clamp(WindowWidth, MinWidth, MaxWidth)
            : DefaultWidth;
        WindowHeight = double.IsFinite(WindowHeight)
            ? Math.Clamp(WindowHeight, MinHeight, MaxHeight)
            : DefaultHeight;

        if (WindowLeft is not { } left || WindowTop is not { } top || !double.IsFinite(left) || !double.IsFinite(top))
        {
            WindowLeft = null;
            WindowTop = null;
        }
    }
}
