using System;
using System.ComponentModel;
using System.Windows;
using System.Windows.Input;
using System.Windows.Interop;
using System.Windows.Media;
using System.Windows.Media.Animation;
using System.Windows.Threading;
using VfdCpuMeter.Models;
using VfdCpuMeter.Services;

namespace VfdCpuMeter;

public partial class MainWindow : Window
{
    private const double EdgeBand = 9.0;

    private readonly AppSettings _settings;
    private readonly DispatcherTimer _hoverTimer;
    private IntPtr _hwnd;
    private bool _unlocked;
    private bool _ghost;
    private bool _allowClose;
    private bool _resizing;
    private ResizeEdge _resizeEdge;
    private Rect _resizeStartBounds;
    private Point _resizeStartCursor;

    public MainWindow(AppSettings settings)
    {
        InitializeComponent();
        _settings = settings;

        Opacity = settings.BackgroundOpacity;
        Meter.Appearance = CreateAppearance();
        Meter.Snapshot = MeterSnapshot.Placeholder;

        _hoverTimer = new DispatcherTimer(DispatcherPriority.Input)
        {
            Interval = TimeSpan.FromMilliseconds(16),
        };
        _hoverTimer.Tick += (_, _) => UpdateGhostState(force: false);

        SourceInitialized += (_, _) => _hwnd = new WindowInteropHelper(this).Handle;
        Loaded += (_, _) =>
        {
            _hwnd = new WindowInteropHelper(this).Handle;
            _hoverTimer.Start();
            UpdateGhostState(force: true);
        };
        Closed += (_, _) => _hoverTimer.Stop();
    }

    public event Action? SettingsRequested;

    public event Action<Rect>? GeometryCommitted;

    public bool IsUnlocked => _unlocked;

    public bool IsGhost => _ghost;

    public static Rect GetDefaultBounds()
    {
        var workArea = SystemParameters.WorkArea;
        var width = Math.Min(AppSettings.DefaultWidth, Math.Max(AppSettings.MinWidth, workArea.Width - 16.0));
        var height = Math.Min(AppSettings.DefaultHeight, Math.Max(AppSettings.MinHeight, workArea.Height - 16.0));
        var left = workArea.Right - width - 16.0;
        var top = workArea.Top + 16.0;
        return new Rect(left, top, width, height);
    }

    public Rect GetBounds() => new(Left, Top, Width, Height);

    public void SetBounds(Rect bounds)
    {
        var width = Math.Clamp(bounds.Width, AppSettings.MinWidth, AppSettings.MaxWidth);
        var height = Math.Clamp(bounds.Height, AppSettings.MinHeight, AppSettings.MaxHeight);
        Width = width;
        Height = height;
        Left = bounds.Left;
        Top = bounds.Top;
    }

    public Rect ClampToVirtualScreen(Rect bounds)
    {
        var width = Math.Clamp(bounds.Width, AppSettings.MinWidth, AppSettings.MaxWidth);
        var height = Math.Clamp(bounds.Height, AppSettings.MinHeight, AppSettings.MaxHeight);

        var left = SystemParameters.VirtualScreenLeft;
        var top = SystemParameters.VirtualScreenTop;
        var right = left + SystemParameters.VirtualScreenWidth;
        var bottom = top + SystemParameters.VirtualScreenHeight;

        var maxLeft = Math.Max(left, right - width);
        var maxTop = Math.Max(top, bottom - height);
        var clampedLeft = Math.Clamp(bounds.Left, left, maxLeft);
        var clampedTop = Math.Clamp(bounds.Top, top, maxTop);
        return new Rect(clampedLeft, clampedTop, width, height);
    }

    public void ResetToDefaultBounds()
    {
        // Returning to defaults also returns the meter to its semi-transparent idle state.
        SetUnlocked(false);
        SetBounds(ClampToVirtualScreen(GetDefaultBounds()));
    }

    public void SetSample(MeterSnapshot snapshot)
    {
        Meter.Snapshot = snapshot;
    }

    public void RefreshAppearance()
    {
        Meter.Appearance = CreateAppearance();

        if (!_unlocked)
        {
            UpdateGhostState(force: true);
        }
    }

    public void ToggleUnlocked() => SetUnlocked(!_unlocked);

    public void SetUnlocked(bool unlocked)
    {
        if (_unlocked == unlocked)
        {
            return;
        }

        _unlocked = unlocked;
        EndResize(commit: false);

        if (_unlocked)
        {
            _ghost = false;
            NativeMethods.SetClickThrough(_hwnd, false);
            Cursor = Cursors.Arrow;
            Meter.IsUnlocked = true;
            AnimateOpacity(1.0, 150);
        }
        else
        {
            Cursor = Cursors.Arrow;
            Meter.IsUnlocked = false;
            _ghost = false;
            UpdateGhostState(force: true);
        }
    }

    public void CloseForExit()
    {
        _allowClose = true;
        Close();
    }

    private MeterAppearance CreateAppearance()
    {
        var background = ColorUtil.Parse(_settings.BackgroundColor, Color.FromRgb(0x07, 0x1A, 0x2E));
        var accent = ColorUtil.Parse(_settings.FontColor, Color.FromRgb(0x7D, 0xFF, 0xE2));
        return new MeterAppearance(background, accent, _settings.FontFamily, _settings.FontBold);
    }

    private void UpdateGhostState(bool force)
    {
        if (_unlocked || _hwnd == IntPtr.Zero)
        {
            return;
        }

        if (!_settings.HoverPassThrough)
        {
            if (_ghost)
            {
                ExitGhost();
            }
            else if (force)
            {
                NativeMethods.SetClickThrough(_hwnd, false);
                SetStaticOpacity(_settings.BackgroundOpacity);
            }

            return;
        }

        var over = NativeMethods.IsCursorOverWindow(_hwnd);
        if (over)
        {
            if (!_ghost)
            {
                EnterGhost();
            }
        }
        else if (_ghost)
        {
            ExitGhost();
        }
        else if (force)
        {
            NativeMethods.SetClickThrough(_hwnd, false);
            SetStaticOpacity(_settings.BackgroundOpacity);
        }
    }

    private void EnterGhost()
    {
        _ghost = true;
        EndResize(commit: false);
        Cursor = Cursors.Arrow;
        // Switch to click-through immediately so the controls underneath can be clicked while fading out.
        NativeMethods.SetClickThrough(_hwnd, true);
        AnimateOpacity(0.0, 120);
    }

    private void ExitGhost()
    {
        _ghost = false;
        NativeMethods.SetClickThrough(_hwnd, false);
        AnimateOpacity(_settings.BackgroundOpacity, 170);
    }

    private void SetStaticOpacity(double value)
    {
        BeginAnimation(OpacityProperty, null);
        Opacity = value;
    }

    private void AnimateOpacity(double target, int milliseconds)
    {
        var current = Opacity;
        BeginAnimation(OpacityProperty, null);
        Opacity = current;

        if (milliseconds <= 0 || Math.Abs(current - target) < 0.002)
        {
            Opacity = target;
            return;
        }

        var animation = new DoubleAnimation(current, target, TimeSpan.FromMilliseconds(milliseconds))
        {
            EasingFunction = new QuadraticEase { EasingMode = EasingMode.EaseOut },
            FillBehavior = FillBehavior.HoldEnd,
        };
        BeginAnimation(OpacityProperty, animation);
    }

    // -----------------------------------------------------------------
    // Mouse: drag to move / edge resize (only while unlocked)
    // -----------------------------------------------------------------

    protected override void OnPreviewMouseMove(MouseEventArgs e)
    {
        base.OnPreviewMouseMove(e);
        if (!_unlocked)
        {
            return;
        }

        if (_resizing)
        {
            UpdateResize();
            e.Handled = true;
            return;
        }

        Cursor = CursorForEdge(HitResizeEdge(e.GetPosition(this)));
    }

    protected override void OnPreviewMouseLeftButtonDown(MouseButtonEventArgs e)
    {
        base.OnPreviewMouseLeftButtonDown(e);
        if (!_unlocked)
        {
            return;
        }

        if (e.ClickCount != 1)
        {
            e.Handled = true;
            return;
        }

        var edge = HitResizeEdge(e.GetPosition(this));
        if (edge != ResizeEdge.None)
        {
            BeginResize(edge);
            e.Handled = true;
            return;
        }

        // Drag the entire widget from anywhere on its face.
        try
        {
            DragMove();
        }
        catch (InvalidOperationException)
        {
            // DragMove can fail if the button was already released; nothing to do.
        }

        if (_unlocked)
        {
            RaiseGeometryCommitted();
        }

        e.Handled = true;
    }

    protected override void OnPreviewMouseLeftButtonUp(MouseButtonEventArgs e)
    {
        if (_resizing)
        {
            EndResize(commit: true);
            e.Handled = true;
        }

        base.OnPreviewMouseLeftButtonUp(e);
    }

    protected override void OnPreviewMouseRightButtonUp(MouseButtonEventArgs e)
    {
        base.OnPreviewMouseRightButtonUp(e);
        SettingsRequested?.Invoke();
        e.Handled = true;
    }

    protected override void OnLostMouseCapture(MouseEventArgs e)
    {
        base.OnLostMouseCapture(e);
        if (_resizing)
        {
            _resizing = false;
            _resizeEdge = ResizeEdge.None;
            if (_unlocked)
            {
                RaiseGeometryCommitted();
            }
        }
    }

    private void BeginResize(ResizeEdge edge)
    {
        _resizing = true;
        _resizeEdge = edge;
        _resizeStartBounds = new Rect(Left, Top, Width, Height);
        _resizeStartCursor = GetCursorInDip();
        CaptureMouse();
    }

    private void UpdateResize()
    {
        if (!_resizing)
        {
            return;
        }

        var cursor = GetCursorInDip();
        var dx = cursor.X - _resizeStartCursor.X;
        var dy = cursor.Y - _resizeStartCursor.Y;

        var start = _resizeStartBounds;
        var left = start.Left;
        var top = start.Top;
        var right = start.Right;
        var bottom = start.Bottom;

        if (_resizeEdge is ResizeEdge.Left or ResizeEdge.TopLeft or ResizeEdge.BottomLeft)
        {
            left = Math.Min(start.Left + dx, right - AppSettings.MinWidth);
        }
        else if (_resizeEdge is ResizeEdge.Right or ResizeEdge.TopRight or ResizeEdge.BottomRight)
        {
            right = Math.Max(start.Right + dx, left + AppSettings.MinWidth);
        }

        if (_resizeEdge is ResizeEdge.Top or ResizeEdge.TopLeft or ResizeEdge.TopRight)
        {
            top = Math.Min(start.Top + dy, bottom - AppSettings.MinHeight);
        }
        else if (_resizeEdge is ResizeEdge.Bottom or ResizeEdge.BottomLeft or ResizeEdge.BottomRight)
        {
            bottom = Math.Max(start.Bottom + dy, top + AppSettings.MinHeight);
        }

        // Enforce maximum size while keeping the opposite edge anchored.
        if (right - left > AppSettings.MaxWidth)
        {
            if (_resizeEdge is ResizeEdge.Left or ResizeEdge.TopLeft or ResizeEdge.BottomLeft)
            {
                left = right - AppSettings.MaxWidth;
            }
            else
            {
                right = left + AppSettings.MaxWidth;
            }
        }

        if (bottom - top > AppSettings.MaxHeight)
        {
            if (_resizeEdge is ResizeEdge.Top or ResizeEdge.TopLeft or ResizeEdge.TopRight)
            {
                top = bottom - AppSettings.MaxHeight;
            }
            else
            {
                bottom = top + AppSettings.MaxHeight;
            }
        }

        Left = left;
        Top = top;
        Width = Math.Max(AppSettings.MinWidth, right - left);
        Height = Math.Max(AppSettings.MinHeight, bottom - top);
    }

    private void EndResize(bool commit)
    {
        if (!_resizing)
        {
            return;
        }

        _resizing = false;
        _resizeEdge = ResizeEdge.None;
        if (IsMouseCaptured)
        {
            ReleaseMouseCapture();
        }

        if (commit && _unlocked)
        {
            RaiseGeometryCommitted();
        }
    }

    private void RaiseGeometryCommitted()
    {
        var bounds = new Rect(
            Math.Round(Left),
            Math.Round(Top),
            Math.Round(Width),
            Math.Round(Height));
        GeometryCommitted?.Invoke(bounds);
    }

    private Point GetCursorInDip()
    {
        if (!NativeMethods.GetCursorPos(out var point))
        {
            return new Point(0, 0);
        }

        var dpi = VisualTreeHelper.GetDpi(this);
        return new Point(point.X / dpi.DpiScaleX, point.Y / dpi.DpiScaleY);
    }

    private ResizeEdge HitResizeEdge(Point point)
    {
        if (point.X < 0 || point.Y < 0 || point.X > Width || point.Y > Height)
        {
            return ResizeEdge.None;
        }

        var left = point.X <= EdgeBand;
        var right = point.X >= Width - EdgeBand;
        var top = point.Y <= EdgeBand;
        var bottom = point.Y >= Height - EdgeBand;

        if (left && top)
        {
            return ResizeEdge.TopLeft;
        }

        if (right && top)
        {
            return ResizeEdge.TopRight;
        }

        if (left && bottom)
        {
            return ResizeEdge.BottomLeft;
        }

        if (right && bottom)
        {
            return ResizeEdge.BottomRight;
        }

        if (left)
        {
            return ResizeEdge.Left;
        }

        if (right)
        {
            return ResizeEdge.Right;
        }

        if (top)
        {
            return ResizeEdge.Top;
        }

        if (bottom)
        {
            return ResizeEdge.Bottom;
        }

        return ResizeEdge.None;
    }

    private static Cursor CursorForEdge(ResizeEdge edge) => edge switch
    {
        ResizeEdge.Left or ResizeEdge.Right => Cursors.SizeWE,
        ResizeEdge.Top or ResizeEdge.Bottom => Cursors.SizeNS,
        ResizeEdge.TopLeft or ResizeEdge.BottomRight => Cursors.SizeNWSE,
        ResizeEdge.TopRight or ResizeEdge.BottomLeft => Cursors.SizeNESW,
        _ => Cursors.Arrow,
    };

    protected override void OnClosing(CancelEventArgs e)
    {
        if (!_allowClose)
        {
            e.Cancel = true;
            return;
        }

        _hoverTimer.Stop();
        NativeMethods.SetClickThrough(_hwnd, false);
        base.OnClosing(e);
    }

    private enum ResizeEdge
    {
        None,
        Left,
        Right,
        Top,
        Bottom,
        TopLeft,
        TopRight,
        BottomLeft,
        BottomRight,
    }
}
