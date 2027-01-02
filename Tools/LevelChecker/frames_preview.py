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
        label = "Start" if m is None else ("Move %d: loosen %d" % (k, m[0]) if m[0] == m[1] else "Move %d: %d > %d" % (k, m[0], m[1]))
        d.text((ox + 4, oy + 4), label, fill="white", font=fl)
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
        # Phase 4: chains (grey dotted line between the planks' closest points) and keys (gold K on their plank)
        byIndex = {p["i"]: p for p in fr["planks"]}
        for a_i, b_i in fr.get("chains", []):
            if a_i in byIndex and b_i in byIndex:
                best = None
                for sa in byIndex[a_i]["segs"]:
                    for sb_ in byIndex[b_i]["segs"]:
                        for u in range(9):
                            pa = (sa[0] + (sa[2] - sa[0]) * u / 8, sa[1] + (sa[3] - sa[1]) * u / 8)
                            for v in range(9):
                                pb = (sb_[0] + (sb_[2] - sb_[0]) * v / 8, sb_[1] + (sb_[3] - sb_[1]) * v / 8)
                                dd = (pa[0] - pb[0]) ** 2 + (pa[1] - pb[1]) ** 2
                                if best is None or dd < best[0]:
                                    best = (dd, pa, pb)
                _, pa, pb = best
                n = max(2, int(((best[0]) ** 0.5) / 0.12))
                for t in range(n + 1):
                    qx = pa[0] + (pb[0] - pa[0]) * t / n; qy = pa[1] + (pb[1] - pa[1]) * t / n
                    d.ellipse([X(qx) - 3, Y(qy) - 3, X(qx) + 3, Y(qy) + 3], outline=(50, 52, 60, 255), width=2)
        for ki in fr.get("keys", []):
            if ki in byIndex:
                s0 = max(byIndex[ki]["segs"], key=lambda s: (s[2] - s[0]) ** 2 + (s[3] - s[1]) ** 2)
                cx, cy = X((s0[0] + s0[2]) / 2), Y((s0[1] + s0[3]) / 2) + 9
                d.rounded_rectangle([cx - 8, cy - 7, cx + 8, cy + 7], 3, fill=(255, 206, 70, 255), outline=(120, 80, 10, 255))
                d.text((cx - 4, cy - 6), "K", fill=(90, 50, 0, 255), font=fp)
        kinds = fr.get("kinds", "")
        r = 0.26 * SCALE
        for si, hole in enumerate(fr["screws"]):
            if hole < 0:
                continue
            hx, hy = fr["holes"][hole]
            moved = m is not None and hole == m[1]
            d.ellipse([X(hx) - r, Y(hy) - r, X(hx) + r, Y(hy) + r], fill=(120, 220, 255, 255) if moved else (215, 220, 228, 255), outline=(60, 60, 70, 255), width=2)
            d.line([X(hx) - r * 0.6, Y(hy), X(hx) + r * 0.6, Y(hy)], fill=(60, 60, 70, 255), width=2)
            d.line([X(hx), Y(hy) - r * 0.6, X(hx), Y(hy) + r * 0.6], fill=(60, 60, 70, 255), width=2)
            kind = kinds[si] if si < len(kinds) else "n"
            if kind == "R":  # rusty: orange-brown ring
                d.ellipse([X(hx) - r, Y(hy) - r, X(hx) + r, Y(hy) + r], outline=(176, 92, 44, 255), width=4)
            if kind == "L":  # locked: small padlock below the head
                lx, ly = X(hx) + 2, Y(hy) + 4
                d.arc([lx - 5, ly - 11, lx + 5, ly - 1], 180, 360, fill=(190, 196, 206, 255), width=2)
                d.rounded_rectangle([lx - 7, ly - 5, lx + 7, ly + 6], 2, fill=(222, 166, 60, 255), outline=(110, 70, 10, 255))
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
