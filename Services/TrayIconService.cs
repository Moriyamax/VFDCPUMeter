using System;
using System.Drawing;
using System.IO;
using System.Windows;
using System.Windows.Resources;
using Forms = System.Windows.Forms;

namespace VfdCpuMeter.Services;

/// <summary>Owns the notification-area icon. Left click toggles the fixed/unlocked state; right click opens settings.</summary>
public sealed class TrayIconService : IDisposable
{
    private readonly Forms.NotifyIcon _notifyIcon;
    private readonly Icon _icon;
    private bool _disposed;

    public TrayIconService()
    {
        var resourceUri = new Uri("pack://application:,,,/Assets/vfd.ico", UriKind.Absolute);
        StreamResourceInfo? resource = System.Windows.Application.GetResourceStream(resourceUri);
        if (resource is null)
        {
            throw new InvalidOperationException("Tray icon resource was not found.");
        }

        using var stream = resource.Stream;
        using var copy = new MemoryStream();
        stream.CopyTo(copy);
        copy.Position = 0;
        _icon = new Icon(copy);

        _notifyIcon = new Forms.NotifyIcon
        {
            Icon = _icon,
            Text = "VFD CPU Meter｜左クリック: 固定/解除　右クリック: 設定",
            Visible = true,
        };
        _notifyIcon.MouseUp += OnMouseUp;
    }

    public event Action? LeftClicked;

    public event Action? RightClicked;

    private void OnMouseUp(object? sender, Forms.MouseEventArgs e)
    {
        if (e.Button == Forms.MouseButtons.Left)
        {
            LeftClicked?.Invoke();
        }
        else if (e.Button == Forms.MouseButtons.Right)
        {
            RightClicked?.Invoke();
        }
    }

    public void ShowBalloon(string title, string text, Forms.ToolTipIcon icon = Forms.ToolTipIcon.Info)
    {
        if (_disposed)
        {
            return;
        }

        try
        {
            _notifyIcon.ShowBalloonTip(3500, title, text, icon);
        }
        catch (Exception)
        {
            // Balloons are optional and can be disabled by the shell.
        }
    }

    public void Dispose()
    {
        if (_disposed)
        {
            return;
        }

        _disposed = true;
        _notifyIcon.MouseUp -= OnMouseUp;
        _notifyIcon.Visible = false;
        _notifyIcon.Dispose();
        _icon.Dispose();
    }
}
