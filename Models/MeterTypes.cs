using System;
using System.Windows.Media;

namespace VfdCpuMeter.Models;

/// <summary>Values painted by the meter face.</summary>
public readonly record struct MeterSnapshot(
    double CpuPercent,
    double RamPercent,
    double RamUsedGb,
    double RamTotalGb)
{
    public static MeterSnapshot Placeholder => new(0.0, 0.0, 0.0, 0.0);

    /// <summary>Used by the settings preview so the red danger zone is demonstrated.</summary>
    public static MeterSnapshot Preview => new(84.6, 46.4, 21.6, 45.9);
}

/// <summary>Resolved appearance used by the renderer.</summary>
public sealed record MeterAppearance(Color Background, Color Accent, string FontFamily, bool Bold = false)
{
    public static MeterAppearance Default { get; } = new(
        Color.FromRgb(0x07, 0x1A, 0x2E),
        Color.FromRgb(0x7D, 0xFF, 0xE2),
        AppSettings.DefaultFontFamily);
}

/// <summary>Entry shown in the font picker.</summary>
public sealed class FontChoice
{
    public FontChoice(string name, string display)
    {
        Name = name;
        Display = display;
    }

    public string Name { get; }

    public string Display { get; }

    public override string ToString() => Display;
}
