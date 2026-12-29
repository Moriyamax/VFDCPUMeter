using System;
using System.Collections.Generic;
using System.Linq;
using System.Threading.Tasks;
using System.Windows;
using System.Windows.Controls;
using System.Windows.Input;
using System.Windows.Interop;
using System.Windows.Media;
using VfdCpuMeter.Models;
using VfdCpuMeter.Services;
using Drawing = System.Drawing;
using Forms = System.Windows.Forms;

namespace VfdCpuMeter;

public partial class SettingsWindow : Window
{
    private static readonly string[] BackgroundPresets =
    {
        "#071A2E", // default deep navy
        "#0B5C74", // ocean teal
        "#17603A", // forest green
        "#5B2A86", // purple
        "#8C1D3A", // wine red
        "#8A5522", // amber brown
        "#4F8FB0", // sky blue
        "#EFE3C8", // cream
    };

    private static readonly string[] FontColorPresets =
    {
        "#7DFFE2", "#58F0FF", "#7CFF7A", "#FFD166", "#FF9F43", "#FF6B8B", "#E8F1FF", "#FFFFFF",
    };

    private readonly AppSettings _settings;
    private readonly Action _onChanged;
    private readonly Action _onReset;
    private readonly Action _onExit;
    private readonly List<FontChoice> _fontChoices;
    private readonly List<SwatchEntry> _backgroundSwatches = new();
    private readonly List<SwatchEntry> _fontColorSwatches = new();
    private bool _loading = true;
    private bool _resetting;

    public SettingsWindow(AppSettings settings, Action onChanged, Action onReset, Action onExit)
    {
        _settings = settings;
        _onChanged = onChanged;
        _onReset = onReset;
        _onExit = onExit;

        InitializeComponent();

        _fontChoices = FontCatalog.GetPickerChoices(settings.FontFamily).ToList();
        FontCombo.ItemsSource = _fontChoices;

        BuildSwatches(BgSwatches, _backgroundSwatches, BackgroundPresets, isForeground: false);
        BuildSwatches(FgSwatches, _fontColorSwatches, FontColorPresets, isForeground: true);

        PreviewMeter.Snapshot = MeterSnapshot.Preview;
        PreviewMeter.IsUnlocked = true;

        LoadFromSettings();
        _loading = false;

        var workArea = SystemParameters.WorkArea;
        Height = Math.Min(Height, Math.Max(MinHeight, workArea.Height - 24.0));
        Left = workArea.Left + (workArea.Width - Width) / 2.0;
        Top = workArea.Top + Math.Max(0.0, (workArea.Height - Height) / 2.0);
    }

    private void BuildSwatches(Panel host, List<SwatchEntry> target, string[] presets, bool isForeground)
    {
        var style = (Style)FindResource("SwatchButtonStyle");
        foreach (var hex in presets)
        {
            var color = ColorUtil.Parse(hex, Colors.Gray);
            var button = new Button
            {
                Style = style,
                Background = ColorUtil.Brush(color),
                Foreground = ColorUtil.Brush(ColorUtil.ContrastText(color)),
                ToolTip = hex,
                Tag = hex,
            };
            button.Click += (_, _) =>
            {
                if (_loading)
                {
                    return;
                }

                if (isForeground)
                {
                    _settings.FontColor = hex;
                }
                else
                {
                    _settings.BackgroundColor = hex;
                }

                ApplyChange();
            };

            target.Add(new SwatchEntry(button, hex));
            host.Children.Add(button);
        }
    }

    private void LoadFromSettings()
    {
        _loading = true;
        try
        {
            var choice = _fontChoices.FirstOrDefault(c => c.Name.Equals(_settings.FontFamily, StringComparison.OrdinalIgnoreCase))
                         ?? _fontChoices[0];
            FontCombo.SelectedItem = choice;
            BoldCheck.IsChecked = _settings.FontBold;
            OpacitySlider.Value = Math.Round(Math.Clamp(_settings.BackgroundOpacity, AppSettings.MinOpacity, 1.0) * 100.0);
            HoverCheck.IsChecked = _settings.HoverPassThrough;
            UpdateAllVisuals();
        }
        finally
        {
            _loading = false;
        }
    }

    private void ApplyChange()
    {
        _onChanged();
        UpdateAllVisuals();
    }

    private void UpdateAllVisuals()
    {
        var background = ColorUtil.Parse(_settings.BackgroundColor, Colors.Black);
        var accent = ColorUtil.Parse(_settings.FontColor, Colors.White);

        BgHexText.Text = _settings.BackgroundColor;
        FgHexText.Text = _settings.FontColor;
        UpdateSwatchSelection(_backgroundSwatches, _settings.BackgroundColor);
        UpdateSwatchSelection(_fontColorSwatches, _settings.FontColor);

        FontPreview.FontFamilyName = _settings.FontFamily;
        FontPreview.Bold = _settings.FontBold;

        var opacityPercent = (int)Math.Round(Math.Clamp(_settings.BackgroundOpacity, AppSettings.MinOpacity, 1.0) * 100.0);
        OpacityValueText.Text = $"{opacityPercent}%";

        PreviewMeter.Appearance = new MeterAppearance(background, accent, _settings.FontFamily, _settings.FontBold);
    }

    private static void UpdateSwatchSelection(List<SwatchEntry> swatches, string selectedHex)
    {
        foreach (var entry in swatches)
        {
            var selected = string.Equals(entry.Hex, selectedHex, StringComparison.OrdinalIgnoreCase);
            entry.Button.Content = selected ? "✓" : null;
            entry.Button.BorderBrush = ColorUtil.Brush(selected ? Colors.White : Color.FromArgb(48, 255, 255, 255));
            entry.Button.BorderThickness = new Thickness(selected ? 2.0 : 1.0);
        }
    }

    private void OnFontSelectionChanged(object sender, SelectionChangedEventArgs e)
    {
        if (_loading || FontCombo.SelectedItem is not FontChoice choice)
        {
            return;
        }

        if (string.Equals(_settings.FontFamily, choice.Name, StringComparison.Ordinal))
        {
            return;
        }

        _settings.FontFamily = choice.Name;
        ApplyChange();
    }

    private void OnOpacityChanged(object sender, RoutedPropertyChangedEventArgs<double> e)
    {
        if (_loading)
        {
            return;
        }

        var value = Math.Clamp(OpacitySlider.Value / 100.0, AppSettings.MinOpacity, 1.0);
        _settings.BackgroundOpacity = value;
        ApplyChange();
    }

    private void OnOptionChanged(object sender, RoutedEventArgs e)
    {
        if (_loading)
        {
            return;
        }

        _settings.HoverPassThrough = HoverCheck.IsChecked == true;
        ApplyChange();
    }

    private void OnBoldChanged(object sender, RoutedEventArgs e)
    {
        if (_loading)
        {
            return;
        }

        _settings.FontBold = BoldCheck.IsChecked == true;
        ApplyChange();
    }

    private void OnPickBackgroundColor(object sender, RoutedEventArgs e)
    {
        var picked = PickColor(_settings.BackgroundColor);
        if (picked is null)
        {
            return;
        }

        _settings.BackgroundColor = picked;
        ApplyChange();
    }

    private void OnPickFontColor(object sender, RoutedEventArgs e)
    {
        var picked = PickColor(_settings.FontColor);
        if (picked is null)
        {
            return;
        }

        _settings.FontColor = picked;
        ApplyChange();
    }

    private string? PickColor(string currentHex)
    {
        using var dialog = new Forms.ColorDialog
        {
            FullOpen = true,
            AnyColor = true,
            Color = Drawing.ColorTranslator.FromHtml(currentHex),
        };

        var owner = new Win32Owner(new WindowInteropHelper(this).Handle);
        if (dialog.ShowDialog(owner) != Forms.DialogResult.OK)
        {
            return null;
        }

        var color = dialog.Color;
        return ColorUtil.ToHex(Color.FromRgb(color.R, color.G, color.B));
    }

    private async void OnResetClick(object sender, RoutedEventArgs e)
    {
        if (_resetting)
        {
            return;
        }

        _resetting = true;
        _settings.ResetAll();
        _onReset();
        LoadFromSettings();

        ResetButton.Content = "既定値に戻しました";
        ResetButton.IsEnabled = false;

        await Task.Delay(1400);

        if (!IsLoaded)
        {
            return;
        }

        ResetButton.Content = "既定値に戻す";
        ResetButton.IsEnabled = true;
        _resetting = false;
    }

    private void OnCloseClick(object sender, RoutedEventArgs e) => Close();

    private void OnExitClick(object sender, RoutedEventArgs e) => _onExit();

    private void OnHeaderMouseDown(object sender, MouseButtonEventArgs e)
    {
        if (e.ChangedButton != MouseButton.Left)
        {
            return;
        }

        try
        {
            DragMove();
        }
        catch (InvalidOperationException)
        {
            // The button may already have been released.
        }
    }

    private void OnWindowKeyDown(object sender, KeyEventArgs e)
    {
        if (e.Key == Key.Escape)
        {
            Close();
            e.Handled = true;
        }
    }

    private sealed record SwatchEntry(Button Button, string Hex);

    private sealed class Win32Owner : Forms.IWin32Window
    {
        public Win32Owner(IntPtr handle) => Handle = handle;

        public IntPtr Handle { get; }
    }
}
