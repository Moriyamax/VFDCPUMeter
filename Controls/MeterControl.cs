using System.Windows;
using System.Windows.Controls;
using System.Windows.Media;
using System.Windows.Media.Effects;
using VfdCpuMeter.Models;
using VfdCpuMeter.Rendering;

namespace VfdCpuMeter.Controls;

/// <summary>
/// Self-contained VFD CPU meter face. Background, blurred neon glow and crisp foreground are separate layers so
/// the glow can be produced with a real Gaussian blur without blurring the glyphs themselves.
/// </summary>
public sealed class MeterControl : Grid
{
    private readonly MeterLayer _back;
    private readonly MeterLayer _glow;
    private readonly MeterLayer _front;
    private readonly BlurEffect _glowEffect = new()
    {
        RenderingBias = RenderingBias.Performance,
        Radius = 5.0,
    };

    private MeterAppearance _appearance = MeterAppearance.Default;
    private MeterSnapshot _snapshot = MeterSnapshot.Placeholder;
    private bool _isUnlocked;
    private double _pixelsPerDip = 1.0;

    public MeterControl()
    {
        Background = Brushes.Transparent;
        ClipToBounds = true;
        UseLayoutRounding = true;
        SnapsToDevicePixels = true;

        _back = new MeterLayer(MeterLayerKind.Back) { IsHitTestVisible = false };
        _glow = new MeterLayer(MeterLayerKind.Glow) { IsHitTestVisible = false, Effect = _glowEffect };
        _front = new MeterLayer(MeterLayerKind.Front) { IsHitTestVisible = false };

        TextOptions.SetTextRenderingMode(_back, TextRenderingMode.Grayscale);
        TextOptions.SetTextRenderingMode(_glow, TextRenderingMode.Grayscale);
        TextOptions.SetTextRenderingMode(_front, TextRenderingMode.Grayscale);

        Children.Add(_back);
        Children.Add(_glow);
        Children.Add(_front);

        SizeChanged += (_, _) => Rebuild();
        Loaded += (_, _) => Rebuild();
    }

    public MeterAppearance Appearance
    {
        get => _appearance;
        set
        {
            if (Equals(_appearance, value))
            {
                return;
            }

            _appearance = value;
            Rebuild();
        }
    }

    public MeterSnapshot Snapshot
    {
        get => _snapshot;
        set
        {
            if (_snapshot.Equals(value))
            {
                return;
            }

            _snapshot = value;
            Rebuild();
        }
    }

    public bool IsUnlocked
    {
        get => _isUnlocked;
        set
        {
            if (_isUnlocked == value)
            {
                return;
            }

            _isUnlocked = value;
            Rebuild();
        }
    }

    protected override void OnDpiChanged(DpiScale oldDpi, DpiScale newDpi)
    {
        base.OnDpiChanged(oldDpi, newDpi);
        _pixelsPerDip = newDpi.PixelsPerDip;
        Rebuild();
    }

    private void Rebuild()
    {
        var width = ActualWidth;
        var height = ActualHeight;
        if (width < 1.0 || height < 1.0)
        {
            return;
        }

        _pixelsPerDip = VisualTreeHelper.GetDpi(this).PixelsPerDip;
        var plan = MeterPainter.BuildPlan(width, height, _appearance, _snapshot, _isUnlocked, _pixelsPerDip);
        _glowEffect.Radius = System.Math.Max(3.2, 4.6 * plan.Scale);

        _back.Plan = plan;
        _glow.Plan = plan;
        _front.Plan = plan;
    }
}

internal enum MeterLayerKind
{
    Back,
    Glow,
    Front,
}

internal sealed class MeterLayer : FrameworkElement
{
    private readonly MeterLayerKind _kind;
    private MeterPlan? _plan;

    public MeterLayer(MeterLayerKind kind)
    {
        _kind = kind;
    }

    public MeterPlan? Plan
    {
        get => _plan;
        set
        {
            _plan = value;
            InvalidateVisual();
        }
    }

    protected override void OnRender(DrawingContext drawingContext)
    {
        if (_plan is null)
        {
            return;
        }

        switch (_kind)
        {
            case MeterLayerKind.Back:
                MeterPainter.DrawBack(drawingContext, _plan);
                break;
            case MeterLayerKind.Glow:
                MeterPainter.DrawGlow(drawingContext, _plan);
                break;
            case MeterLayerKind.Front:
                MeterPainter.DrawFront(drawingContext, _plan);
                break;
        }
    }
}
