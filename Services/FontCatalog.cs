using System;
using System.Collections.Generic;
using System.Globalization;
using System.Linq;
using System.Windows.Media;
using VfdCpuMeter.Models;

namespace VfdCpuMeter.Services;

/// <summary>Resolves the bundled DotGothic16 font and enumerates installed fonts for the picker.</summary>
public static class FontCatalog
{
    public const string EmbeddedName = "DotGothic16";
    public const string FallbackFamily = "Yu Gothic UI";

    private static readonly Uri FontResourceUri = new("pack://application:,,,/");
    private static readonly Lazy<FontFamily> EmbeddedFont = new(
        () => new FontFamily(FontResourceUri, "./Assets/Fonts/#DotGothic16"),
        isThreadSafe: true);

    public static FontFamily Resolve(string? name)
    {
        if (string.IsNullOrWhiteSpace(name) || name.Equals(EmbeddedName, StringComparison.OrdinalIgnoreCase))
        {
            return EmbeddedFont.Value;
        }

        try
        {
            return new FontFamily(name);
        }
        catch (Exception)
        {
            return new FontFamily(FallbackFamily);
        }
    }

    public static IReadOnlyList<FontChoice> GetPickerChoices(string? currentName)
    {
        var names = new SortedSet<string>(StringComparer.OrdinalIgnoreCase);
        try
        {
            foreach (var family in Fonts.SystemFontFamilies)
            {
                var source = family.Source;
                if (!string.IsNullOrWhiteSpace(source) &&
                    !source.Equals(EmbeddedName, StringComparison.OrdinalIgnoreCase))
                {
                    names.Add(source);
                }
            }
        }
        catch (Exception)
        {
            // Font enumeration is best-effort; the bundled font is always available.
        }

        var choices = new List<FontChoice>
        {
            new(EmbeddedName, $"{EmbeddedName}（内蔵）"),
        };

        choices.AddRange(names.Select(name => new FontChoice(name, name)));

        if (!string.IsNullOrWhiteSpace(currentName) &&
            !currentName.Equals(EmbeddedName, StringComparison.OrdinalIgnoreCase) &&
            !names.Contains(currentName))
        {
            choices.Add(new FontChoice(currentName, $"{currentName}（このPCには未インストール）"));
        }

        return choices;
    }
}
