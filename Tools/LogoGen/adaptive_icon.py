#!/usr/bin/env python3
"""Screw Club - makes the Android adaptive icon layers the game uses (needs Python 3 + Pillow).

Android shows only the middle 72 of the 108 units of an adaptive icon and crops it to the phone's
shape (circle, squircle, rounded square). Only the middle 66 units are always visible. LogoGen's
foreground (Docs/Phase1/AppIcon/app_icon_foreground.png) fills the whole layer, so the plank ends
would be cut off. This script shrinks the plank and screw until every visible pixel sits inside
the 66-unit safe circle, and copies the background as it is.

    python3 Tools/LogoGen/adaptive_icon.py

Writes ScrewClub/Assets/ScrewClub/Icons/app_icon_adaptive_foreground.png and
app_icon_adaptive_background.png (1024 x 1024). Set Up Project puts them into Player Settings.
"""
import math
import os

from PIL import Image

ROOT = os.path.join(os.path.dirname(os.path.abspath(__file__)), "..", "..")
SRC = os.path.join(ROOT, "Docs", "Phase1", "AppIcon")
DST = os.path.join(ROOT, "ScrewClub", "Assets", "ScrewClub", "Icons")
SAFE = 66.0 / 108.0   # always-visible circle, as a share of the layer width
MARGIN = 0.97         # keep the outline a little inside that circle


def main():
    fg = Image.open(os.path.join(SRC, "app_icon_foreground.png")).convert("RGBA")
    bg = Image.open(os.path.join(SRC, "app_icon_background.png")).convert("RGBA")
    size = fg.size[0]
    alpha = fg.getchannel("A")
    box = alpha.point(lambda a: 255 if a > 8 else 0).getbbox()
    cx, cy = (box[0] + box[2]) / 2.0, (box[1] + box[3]) / 2.0

    # farthest visible pixel from the middle of the artwork
    px = alpha.load()
    far = 0.0
    for y in range(box[1], box[3]):
        for x in range(box[0], box[2]):
            if px[x, y] > 8:
                far = max(far, math.hypot(x + 0.5 - cx, y + 0.5 - cy))

    scale = (size * SAFE / 2.0) * MARGIN / far
    art = fg.crop(box)
    w, h = max(1, round(art.width * scale)), max(1, round(art.height * scale))
    art = art.resize((w, h), Image.LANCZOS)
    out = Image.new("RGBA", (size, size), (0, 0, 0, 0))
    out.alpha_composite(art, (round(size / 2.0 - (cx - box[0]) * scale), round(size / 2.0 - (cy - box[1]) * scale)))

    os.makedirs(DST, exist_ok=True)
    out.save(os.path.join(DST, "app_icon_adaptive_foreground.png"), optimize=True)
    bg.save(os.path.join(DST, "app_icon_adaptive_background.png"), optimize=True)
    print("foreground scaled to %.0f%% (%d x %d px), written to %s" % (scale * 100, w, h, DST))


if __name__ == "__main__":
    main()
