"""Draws the Hydra Display Launcher icon: a flat TV with "HDL" on the screen, for dark mode.

Usage:  python tools/make_icon.py [path/to/InterDisplay-ExtraBold.otf]
Writes src/HDL/Resources/icon.ico and docs/icon.png. Needs Pillow.

The lettering uses Inter Display ExtraBold (SIL Open Font License, https://rsms.me/inter/).
Only the rendered pixels end up in the icon; the font itself is not shipped.
Sizes of 24 px and below get a thicker frame and bigger letters so they stay readable.
"""
import glob
import os
import sys

from PIL import Image, ImageDraw, ImageFont

ROOT = os.path.dirname(os.path.dirname(os.path.abspath(__file__)))
S = 2048                                # drawing size; downscaled for every icon size
WHITE = (240, 240, 243, 255)
BG_TOP, BG_BOTTOM = (38, 38, 44), (14, 14, 17)


def find_font():
    if len(sys.argv) > 1:
        return sys.argv[1]
    patterns = [
        "/usr/share/fonts/**/InterDisplay-ExtraBold.otf",
        os.path.expanduser("~/.fonts/**/InterDisplay-ExtraBold.otf"),
        os.path.expandvars(r"%LOCALAPPDATA%\Microsoft\Windows\Fonts\InterDisplay-ExtraBold.otf"),
        r"C:\Windows\Fonts\InterDisplay-ExtraBold.otf",
    ]
    for pattern in patterns:
        found = glob.glob(pattern, recursive=True)
        if found:
            return found[0]
    sys.exit("Inter Display ExtraBold not found: pass the .otf path as the first argument.")


def background():
    img = Image.new("RGBA", (S, S))
    d = ImageDraw.Draw(img)
    for y in range(S):
        t = y / (S - 1)
        d.line([(0, y), (S, y)], fill=tuple(int(BG_TOP[i] * (1 - t) + BG_BOTTOM[i] * t) for i in range(3)) + (255,))
    mask = Image.new("L", (S, S), 0)
    ImageDraw.Draw(mask).rounded_rectangle([0.02 * S, 0.02 * S, 0.98 * S, 0.98 * S], radius=0.225 * S, fill=255)
    return img, mask


def round_line(d, a, b, width):
    """Line with round caps, coordinates as fractions of S."""
    w = width * S
    d.line([(a[0] * S, a[1] * S), (b[0] * S, b[1] * S)], fill=WHITE, width=int(w))
    for x, y in (a, b):
        d.ellipse([x * S - w / 2, y * S - w / 2, x * S + w / 2, y * S + w / 2], fill=WHITE)


def foot(d, x, top, floor, spread_out, spread_in, width):
    """An inverted-V foot: two legs from one point under the TV, both resting flat on the floor."""
    w = width
    for dx in (spread_out, -spread_in):
        tip = x + dx
        d.polygon([((x - w / 2) * S, top * S), ((x + w / 2) * S, top * S),
                   ((tip + w * 0.55) * S, floor * S), ((tip - w * 0.55) * S, floor * S)], fill=WHITE)


def text_centered(d, text, cx, cy, cap_height, font_path, tracking):
    probe = ImageFont.truetype(font_path, 1000)
    _, top, _, bottom = probe.getbbox("H")
    size = int(1000 * cap_height * S / (bottom - top))
    font = ImageFont.truetype(font_path, size)
    advances = [font.getlength(c) for c in text]
    gap = tracking * size
    x = cx * S - (sum(advances) + gap * (len(text) - 1)) / 2
    _, top, _, bottom = font.getbbox("H")
    y = cy * S - (top + bottom) / 2
    for c, advance in zip(text, advances):
        d.text((x, y), c, font=font, fill=WHITE)
        x += advance + gap


def render(font_path, small=False):
    img, mask = background()
    d = ImageDraw.Draw(img)
    frame = 0.07 if small else 0.038
    leg = 0.07 if small else 0.04

    # Stand: a short, wide inverted-V foot under each bottom corner, like a modern flat TV.
    for side in (-1, 1):
        foot(d, 0.5 + side * 0.28, 0.70, 0.79, side * 0.085, side * 0.05, leg)

    # Screen: drawn on its own layer so the inside stays transparent over the gradient,
    # with a thicker bottom bezel.
    x0, y0, x1, y1 = 0.12, 0.15, 0.88, 0.71
    bottom = frame * 2.6
    layer = Image.new("RGBA", (S, S), (0, 0, 0, 0))
    ld = ImageDraw.Draw(layer)
    ld.rounded_rectangle([x0 * S, y0 * S, x1 * S, y1 * S], radius=0.045 * S, fill=WHITE)
    ld.rounded_rectangle([(x0 + frame) * S, (y0 + frame) * S, (x1 - frame) * S, (y1 - bottom) * S],
                         radius=0.012 * S, fill=(0, 0, 0, 0))
    img.alpha_composite(layer)
    text_centered(d, "HDL", 0.5, (y0 + frame + y1 - bottom) / 2, 0.24 if small else 0.19, font_path, tracking=0.08)

    out = Image.new("RGBA", (S, S), (0, 0, 0, 0))
    out.paste(img, (0, 0), mask)
    return out


def main():
    font = find_font()
    big, small = render(font), render(font, small=True)
    sizes = [16, 20, 24, 32, 40, 48, 64, 128, 256]
    frames = [(small if s <= 24 else big).resize((s, s), Image.LANCZOS) for s in sizes]
    ico = os.path.join(ROOT, "src", "HDL", "Resources", "icon.ico")
    frames[-1].save(ico, sizes=[(s, s) for s in sizes], append_images=frames[:-1])
    big.resize((512, 512), Image.LANCZOS).save(os.path.join(ROOT, "docs", "icon.png"))
    print("wrote", ico, "and docs/icon.png")


if __name__ == "__main__":
    main()
