"""Builds the app icon files from the master artwork.

Usage:  python tools/make_icon.py
Reads   art/icon.png (1024x1024, transparent corners)
Writes  src/HDL/Resources/icon.ico (16-256 px) and docs/icon.png (512 px, used by the README).
Needs Pillow.
"""
import os

from PIL import Image

ROOT = os.path.dirname(os.path.dirname(os.path.abspath(__file__)))
SIZES = [16, 20, 24, 32, 40, 48, 64, 128, 256]


def main():
    master = Image.open(os.path.join(ROOT, "art", "icon.png")).convert("RGBA")
    frames = [master.resize((s, s), Image.LANCZOS) for s in SIZES]
    ico = os.path.join(ROOT, "src", "HDL", "Resources", "icon.ico")
    frames[-1].save(ico, sizes=[(s, s) for s in SIZES], append_images=frames[:-1])
    master.resize((512, 512), Image.LANCZOS).save(os.path.join(ROOT, "docs", "icon.png"))
    print("wrote", ico, "and docs/icon.png")


if __name__ == "__main__":
    main()
