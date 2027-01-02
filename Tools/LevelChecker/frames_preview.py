#!/usr/bin/env python3
"""Screw Club - draws level solution pictures (start + every move) from "LevelChecker frames" JSON, in the layout of
Preview.cs but with the game's real plank colours. Needs Python 3 with Pillow and the DejaVu fonts; works on Linux,
where Preview.cs (System.Drawing) cannot run.

    LevelChecker frames ScrewClub/Assets/ScrewClub/Resources/Levels /tmp/frames
    python3 Tools/LevelChecker/frames_preview.py /tmp/frames Docs/LevelPreviews
"""
import json, os, sys
from PIL import Image, ImageDraw, ImageFont

TONES = [(214, 170, 112), (214, 74, 60), (66, 124, 214), (92, 176, 84), (150, 88, 196), (240, 196, 60)]
TONE_NAMES = ["natural", "red", "blue", "green", "purple", "yellow"]
SCALE = 46
FB = "/usr/share/fonts/truetype/dejavu/DejaVuSans-Bold.ttf"
FR = "/usr/share/fonts/truetype/dejavu/DejaVuSans.ttf"


def render(data, out):
    frames = data["frames"][:16]
    xs, ys = [], []
    for fr in frames:
        for h in fr["holes"]:
            xs.append(h[0]); ys.append(h[1])
        for p in fr["planks"]:
            for s in p["segs"]:
                xs += [s[0], s[2]]; ys += [s[1], s[3]]
    pad = 0.9
    x0, y0, x1, y1 = min(xs) - pad, min(ys) - pad, max(xs) + pad, max(ys) + pad
    pw, ph = int((x1 - x0) * SCALE), int((y1 - y0) * SCALE) + 22
    cols = min(4, len(frames)); rows = (len(frames) + cols - 1) // cols
    W, H = cols * pw + (cols + 1) * 8, rows * ph + (rows + 1) * 8 + 26
    im = Image.new("RGBA", (W, H), (40, 34, 30, 255))
    d = ImageDraw.Draw(im, "RGBA")
    ft = ImageFont.truetype(FB, 15); fl = ImageFont.truetype(FR, 11); fn = ImageFont.truetype(FR, 9); fp = ImageFont.truetype(FB, 10)
    moves = len(data["frames"]) - 1
    title = "Level %d%s - %s - %d moves - difficulty %.1f" % (data["id"], " (Hard)" if data["hard"] else "", data["name"], moves, data["difficulty"])
    d.text((8, 5), title, fill="white", font=ft)
    for k, fr in enumerate(frames):
        ox = 8 + (k % cols) * (pw + 8); oy = 30 + (k // cols) * (ph + 8)
        X = lambda v: ox + (v - x0) * SCALE
        Y = lambda v: oy + 22 + (y1 - v) * SCALE
        d.rectangle([ox, oy, ox + pw, oy + ph], fill=(92, 62, 42, 255))
        m = fr["move"]
        d.text((ox + 4, oy + 4), "Start" if m is None else "Move %d: %d > %d" % (k, m[0], m[1]), fill="white", font=fl)
        for h, (hx, hy) in enumerate(fr["holes"]):
            d.ellipse([X(hx) - 6, Y(hy) - 6, X(hx) + 6, Y(hy) + 6], fill=(30, 20, 14, 255))
            d.text((X(hx) + 6, Y(hy) + 2), str(h), fill=(240, 220, 140, 255), font=fn)
        w = int(0.8 * SCALE)
        for p in sorted(fr["planks"], key=lambda p: p["layer"]):  # layer 0 lies on the tray, higher layers on top
            c = TONES[p["tone"] % 6]
            segs = p["segs"]
            for s in segs:
                a, b = (X(s[0]) + 3, Y(s[1]) + 3), (X(s[2]) + 3, Y(s[3]) + 3)
                d.line([a, b], fill=(0, 0, 0, 80), width=w)
            for s in segs:
                a, b = (X(s[0]), Y(s[1])), (X(s[2]), Y(s[3]))
                d.line([a, b], fill=(70, 40, 20, 255), width=w + 2)
                for q in (a, b):
                    d.ellipse([q[0] - w / 2 - 1, q[1] - w / 2 - 1, q[0] + w / 2 + 1, q[1] + w / 2 + 1], fill=(70, 40, 20, 255))
            if p["kind"] == "triangle":  # filled, as in the game
                d.polygon([(X(s[0]), Y(s[1])) for s in segs], fill=c + (255,))
            for s in segs:
                a, b = (X(s[0]), Y(s[1])), (X(s[2]), Y(s[3]))
                d.line([a, b], fill=c + (235,), width=w)
                for q in (a, b):
                    d.ellipse([q[0] - w / 2, q[1] - w / 2, q[0] + w / 2, q[1] + w / 2], fill=c + (235,))
            for (hx, hy) in p["holes"]:
                d.ellipse([X(hx) - 4, Y(hy) - 4, X(hx) + 4, Y(hy) + 4], fill=(60, 35, 20, 255))
            s0 = segs[0]
            d.text(((X(s0[0]) + X(s0[2])) / 2 - 14, (Y(s0[1]) + Y(s0[3])) / 2 - 6), "P%d/L%d" % (p["i"], p["layer"]), fill=(0, 0, 0, 255), font=fp)
        r = 0.26 * SCALE
        for hole in fr["screws"]:
            hx, hy = fr["holes"][hole]
            moved = m is not None and hole == m[1]
            d.ellipse([X(hx) - r, Y(hy) - r, X(hx) + r, Y(hy) + r], fill=(120, 220, 255, 255) if moved else (215, 220, 228, 255), outline=(60, 60, 70, 255), width=2)
            d.line([X(hx) - r * 0.6, Y(hy), X(hx) + r * 0.6, Y(hy)], fill=(60, 60, 70, 255), width=2)
            d.line([X(hx), Y(hy) - r * 0.6, X(hx), Y(hy) + r * 0.6], fill=(60, 60, 70, 255), width=2)
        if m is not None:
            ax, ay = fr["holes"][m[0]]
            d.ellipse([X(ax) - 9, Y(ay) - 9, X(ax) + 9, Y(ay) + 9], outline=(120, 220, 255, 220), width=2)
    im.convert("RGB").save(out, optimize=True)


def main():
    src, out = sys.argv[1], sys.argv[2]
    os.makedirs(out, exist_ok=True)
    for f in sorted(os.listdir(src)):
        if f.endswith(".json"):
            render(json.load(open(os.path.join(src, f))), os.path.join(out, f[:-5] + ".png"))


if __name__ == "__main__":
    main()
