"""Generates Assets/vfd.ico (multi-resolution) without external assets."""
from pathlib import Path
from PIL import Image, ImageDraw, ImageFont, ImageFilter

ROOT = Path(__file__).resolve().parent.parent
ASSETS = ROOT / "Assets"
FONT = ASSETS / "Fonts" / "DotGothic16-Regular.ttf"
BG = (7, 26, 46, 255)
CYAN = (125, 255, 226, 255)
RED = (255, 82, 96, 255)
CYAN_DIM = (28, 84, 92, 255)


def lerp(a, b, t):
    return tuple(round(a[i] + (b[i] - a[i]) * t) for i in range(4))


def render(size: int) -> Image.Image:
    scale = 4
    n = size * scale
    im = Image.new("RGBA", (n, n), (0, 0, 0, 0))
    d = ImageDraw.Draw(im)
    radius = int(n * 0.21)
    # Body
    d.rounded_rectangle((1, 1, n - 2, n - 2), radius=radius, fill=BG)
    # Top sheen
    sheen = Image.new("RGBA", (n, n), (0, 0, 0, 0))
    sd = ImageDraw.Draw(sheen)
    sd.ellipse((-n * 0.35, -n * 0.9, n * 1.35, n * 0.55), fill=(40, 104, 135, 115))
    mask = Image.new("L", (n, n), 0)
    ImageDraw.Draw(mask).rounded_rectangle((1, 1, n - 2, n - 2), radius=radius, fill=255)
    im.paste(sheen, (0, 0), Image.composite(sheen.getchannel("A"), Image.new("L", (n, n), 0), mask))
    d = ImageDraw.Draw(im)

    border = max(2, round(n * 0.055))
    d.rounded_rectangle((border // 2 + 1, border // 2 + 1, n - border // 2 - 2, n - border // 2 - 2),
                        radius=radius - border // 2, outline=CYAN, width=border)

    if size <= 24:
        # Compact tray variant: 5 vertical bars (first three lit, one dim, one red).
        left, right = n * 0.25, n * 0.75
        bar_gap = (right - left) / 5
        base_y = n * 0.77
        heights = [0.34, 0.46, 0.56, 0.27, 0.36]
        colors = [CYAN, CYAN, CYAN, CYAN_DIM, RED]
        for i, (h, col) in enumerate(zip(heights, colors)):
            x0 = left + i * bar_gap + bar_gap * 0.14
            x1 = left + (i + 1) * bar_gap - bar_gap * 0.14
            d.rounded_rectangle((x0, base_y - n * h, x1, base_y), radius=n * 0.035, fill=col)
    else:
        # Large variant: VFD wordmark above a 6-cell bar.
        try:
            font = ImageFont.truetype(str(FONT), round(n * 0.32))
        except OSError:
            font = ImageFont.load_default()
        d.text((n * 0.5, n * 0.38), "VFD", font=font, fill=CYAN, anchor="mm")
        left, right = n * 0.21, n * 0.79
        gap = n * 0.028
        cells = 6
        cw = (right - left - gap * (cells - 1)) / cells
        y0, y1 = n * 0.62, n * 0.79
        for i in range(cells):
            x0 = left + i * (cw + gap)
            col = RED if i == 5 else (CYAN if i < 4 else CYAN_DIM)
            d.rounded_rectangle((x0, y0, x0 + cw, y1), radius=n * 0.025, fill=col)

    # Soft glow (mostly helps large sizes).
    glow = im.filter(ImageFilter.GaussianBlur(radius=n * 0.035))
    out = Image.alpha_composite(Image.new("RGBA", (n, n), (0, 0, 0, 0)), glow)
    out = Image.alpha_composite(out, im)
    return out.resize((size, size), Image.Resampling.LANCZOS)


def main():
    ASSETS.mkdir(parents=True, exist_ok=True)
    sizes = [16, 20, 24, 32, 40, 48, 64, 128, 256]
    frames = [render(s) for s in sizes]
    frames[-1].save(ASSETS / "vfd.ico", format="ICO", sizes=[(s, s) for s in sizes], append_images=frames[:-1])
    frames[-1].save(ASSETS / "vfd-preview.png")
    print("wrote", ASSETS / "vfd.ico")


if __name__ == "__main__":
    main()
