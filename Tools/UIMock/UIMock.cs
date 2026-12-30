// Screw Club - draws a still preview of the Phase 1 Home and Gameplay screens (1080 x 2340) from the real
// sprites, the Lilita One font and a Preview3D render behind them. It copies the layout numbers of
// Screens.cs, so it shows roughly what Unity will show; Unity itself is the final word.
//   UIMock.exe home <bg.png> <artDir> <fontDir> <out.png>
//   UIMock.exe hud  <bg.png> <artDir> <fontDir> <out.png>

using System;
using System.Collections.Generic;
using System.Drawing;
using System.Drawing.Drawing2D;
using System.Drawing.Imaging;
using System.Drawing.Text;
using System.IO;

namespace ScrewClub.UIMock
{
    public static class Program
    {
        const int W = 1080, H = 2340, SafeTop = 90, SafeBottom = 30;
        static Graphics G;
        static string Art;
        static FontFamily Lilita, Fredoka;
        static readonly Dictionary<string, Bitmap> Cache = new Dictionary<string, Bitmap>();
        static readonly Dictionary<string, int[]> Borders = new Dictionary<string, int[]>
        {
            // left, bottom, right, top (as in ScrewClubImport)
            { "ui_btn_orange", new[] { 56, 64, 56, 56 } }, { "ui_nav", new[] { 52, 60, 52, 52 } },
            { "ui_pill_dark", new[] { 52, 0, 52, 0 } }, { "ui_panel_dark", new[] { 56, 56, 56, 56 } },
            { "ui_tray", new[] { 80, 90, 80, 76 } }, { "ui_pill_green", new[] { 38, 0, 38, 0 } },
            { "ui_card_upgrade", new[] { 70, 70, 70, 62 } }, { "ui_bar_track", new[] { 28, 0, 28, 0 } },
            { "ui_bar_fill", new[] { 28, 0, 28, 0 } }, { "ui_popup", new[] { 120, 130, 120, 120 } },
        };

        static int[] BorderOf(string s)
        {
            int[] b;
            if (Borders.TryGetValue(s, out b)) return b;
            if (s.StartsWith("ui_btn_")) return new[] { 64, 72, 64, 60 };
            if (s.StartsWith("ui_card")) return new[] { 48, 58, 48, 48 };
            return null;
        }

        static Bitmap Sprite(string name)
        {
            Bitmap b;
            if (!Cache.TryGetValue(name, out b)) { b = new Bitmap(Path.Combine(Art, name + ".png")); Cache[name] = b; }
            return b;
        }

        // a rectangle in the safe area: anchor (ax, ay) 0..1 with y up, offset (x, y) with y up, centred
        struct R { public float X, Y, W, H; public R(float x, float y, float w, float h) { X = x; Y = y; W = w; H = h; } }

        static R Place(R parent, float ax, float ay, float x, float y, float w, float h)
        {
            float cx = parent.X + parent.W * ax + x;
            float cy = parent.Y + parent.H * (1 - ay) - y;
            return new R(cx - w / 2, cy - h / 2, w, h);
        }

        static void Img(string sprite, R r, bool sliced)
        {
            Bitmap b = Sprite(sprite);
            int[] bd = sliced ? BorderOf(sprite) : null;
            if (bd == null)
            {
                float s = Math.Min(r.W / b.Width, r.H / b.Height);
                float w = b.Width * s, h = b.Height * s;
                G.DrawImage(b, r.X + (r.W - w) / 2, r.Y + (r.H - h) / 2, w, h);
                return;
            }
            float l = bd[0], bo = bd[1], ri = bd[2], t = bd[3];
            float k = Math.Min(1, Math.Min(r.W / Math.Max(1, l + ri), r.H / Math.Max(1, t + bo)));
            float dl = l * k, dr = ri * k, dt = t * k, db = bo * k;
            float[] sx = { 0, l, b.Width - ri, b.Width }, sy = { 0, t, b.Height - bo, b.Height };
            float[] dx = { r.X, r.X + dl, r.X + r.W - dr, r.X + r.W }, dy = { r.Y, r.Y + dt, r.Y + r.H - db, r.Y + r.H };
            var ia = new ImageAttributes();
            ia.SetWrapMode(WrapMode.TileFlipXY);
            for (int i = 0; i < 3; i++)
                for (int j = 0; j < 3; j++)
                {
                    float sw = sx[i + 1] - sx[i], sh = sy[j + 1] - sy[j], dw = dx[i + 1] - dx[i], dh = dy[j + 1] - dy[j];
                    if (sw <= 0 || sh <= 0 || dw <= 0 || dh <= 0) continue;
                    G.DrawImage(b, new[] { new PointF(dx[i], dy[j]), new PointF(dx[i] + dw, dy[j]), new PointF(dx[i], dy[j] + dh) },
                        new RectangleF(sx[i], sy[j], sw, sh), GraphicsUnit.Pixel, ia);
                }
        }

        static void Text(string s, R r, float size, bool title, Color col, StringAlignment align)
        {
            // fit the width like TextMeshPro auto-size
            FontFamily fam = title ? Lilita : Fredoka;
            var fmt = new StringFormat(StringFormatFlags.NoWrap | StringFormatFlags.NoClip) { Trimming = StringTrimming.None, Alignment = align, LineAlignment = StringAlignment.Center };
            for (int guard = 0; guard < 30; guard++)
            {
                using (var p = new GraphicsPath())
                {
                    p.AddString(s, fam, 0, size * 1.0f, new RectangleF(0, 0, 4000, 1000), new StringFormat());
                    RectangleF bb = p.GetBounds();
                    if (bb.Width <= r.W * 0.98f || size < 14) break;
                }
                size *= 0.92f;
            }
            using (var path = new GraphicsPath())
            {
                path.AddString(s, fam, 0, size, new RectangleF(r.X, r.Y, r.W, r.H), fmt);
                if (title)
                {
                    using (var sh = (GraphicsPath)path.Clone())
                    {
                        var m = new Matrix(); m.Translate(0, size * 0.07f); sh.Transform(m);
                        using (var pen = new Pen(Color.FromArgb(150, 40, 18, 6), size * 0.2f) { LineJoin = LineJoin.Round })
                            G.DrawPath(pen, sh);
                    }
                    using (var pen = new Pen(Color.FromArgb(255, 74, 37, 17), size * 0.2f) { LineJoin = LineJoin.Round })
                        G.DrawPath(pen, path);
                }
                using (var br = new SolidBrush(col)) G.FillPath(br, path);
            }
        }

        static void Center(string s, R r, float size, bool title, Color col) { Text(s, r, size, title, col, StringAlignment.Center); }

        // WoodButton.Create: background, content raised 7%, icon / label
        static void Button(R parent, float ax, float ay, float x, float y, string color, string label, string icon, float w, float h, float labelMax)
        {
            R r = Place(parent, ax, ay, x, y, w, h);
            bool round = color == "ui_close";
            Img(color, r, !round);
            R content = new R(r.X, r.Y, r.W, r.H - h * 0.07f);
            float contentH = h * 0.86f;
            if (icon != null)
            {
                float s = label == null ? contentH * 0.62f : contentH * 0.5f;
                float ix = label == null ? 0 : -w * 0.5f + s * 0.5f + w * 0.12f;
                Img(icon, Place(content, 0.5f, 0.5f, ix, 0, s, s), false);
            }
            if (label != null)
            {
                float left = icon != null ? contentH * 0.55f : 0;
                R lr = new R(content.X + left + w * 0.08f, content.Y, content.W - left - w * 0.16f, content.H);
                Center(label, lr, labelMax > 0 ? labelMax : contentH * 0.42f, true, Color.White);
            }
        }

        static void Counter(R safe, string icon, float ax, float x, float y, float w, string value, float rightPad)
        {
            R pill = Place(safe, ax, 1, x, y, w, 92);
            Img("ui_pill_dark", pill, true);
            R tr = new R(pill.X + 64, pill.Y, pill.W - 64 - rightPad, pill.H - 2);
            Center(value, tr, 52, true, Color.White);
            Img(icon, Place(pill, 0, 0.5f, 6, 2, 118, 118), false);
        }

        public static int Main(string[] args)
        {
            if (args.Length < 5) { Console.WriteLine("UIMock home|hud <bg.png> <artDir> <fontDir> <out.png>"); return 2; }
            Art = args[2];
            var fonts = new PrivateFontCollection();
            foreach (string f in Directory.GetFiles(args[3], "*.ttf")) fonts.AddFontFile(f);
            foreach (FontFamily fam in fonts.Families)
            {
                if (fam.Name.StartsWith("Lilita")) Lilita = fam;
                if (fam.Name.StartsWith("Fredoka")) Fredoka = fam;
            }
            if (Fredoka == null) Fredoka = Lilita;
            var bmp = new Bitmap(W, H, PixelFormat.Format32bppArgb);
            G = Graphics.FromImage(bmp);
            G.SmoothingMode = SmoothingMode.AntiAlias;
            G.InterpolationMode = InterpolationMode.HighQualityBicubic;
            G.PixelOffsetMode = PixelOffsetMode.HighQuality;
            G.TextRenderingHint = TextRenderingHint.AntiAliasGridFit;
            using (var bg = new Bitmap(args[1])) G.DrawImage(bg, 0, 0, W, H);
            R safe = new R(0, SafeTop, W, H - SafeTop - SafeBottom);
            if (args[0] == "home") Home(safe); else Hud(safe);
            bmp.Save(args[4], ImageFormat.Png);
            Console.WriteLine("wrote " + args[4]);
            return 0;
        }

        static readonly Color Brown = Color.FromArgb(130, 66, 26);

        static void Home(R safe)
        {
            Counter(safe, "ic_coin", 0, 205, -96, 290, "1,250", 62);
            Img("ui_plus", Place(safe, 0, 1, 205 + 145 - 26, -96, 84, 84), false);
            Counter(safe, "ic_logs", 0, 512, -96, 200, "340", 12);
            Counter(safe, "ic_star", 0, 772, -96, 200, "48", 12);
            Button(safe, 1, 1, -98, -92, "ui_btn_orange", null, "ic_gear", 128, 134, 0);
            Img("logo", Place(safe, 0.5f, 1, 0, -360, 700, 438), false);

            R card = Place(safe, 0.5f, 0, 20, 600, 720, 136);
            Img("ui_card_upgrade", card, true);
            Img("ic_logs", Place(card, 0, 0.5f, 30, 4, 150, 150), false);
            Text("Ready: Window Repair", Place(card, 0.5f, 0.5f, -45, 24, 350, 52), 38, false, Brown, StringAlignment.Near);
            R track = Place(card, 0.5f, 0.5f, -45, -26, 330, 46);
            Img("ui_bar_track", track, true);
            Img("ui_bar_fill", new R(track.X, track.Y, 330, 46), true);
            Center("150 / 150", track, 34, true, Color.White);
            Button(card, 1, 0.5f, -20, 0, "ui_btn_green", "Build", null, 190, 110, 0);

            Button(safe, 0.5f, 0, 0, 405, "ui_btn_green", "LEVEL 9", "ic_play", 640, 200, 96);

            string[] names = { "Shop", "Skins", "Map", "Missions", "Daily" };
            string[] icons = { "ic_shop", "ic_skins", "ic_map", "ic_missions", "ic_daily" };
            string[] badges = { null, "!", null, "3", "1" };
            for (int i = 0; i < 5; i++)
            {
                R tile = Place(safe, 0.5f, 0, (i - 2) * 204, 150, 190, 200);
                Img("ui_nav", tile, true);
                R content = new R(tile.X, tile.Y, tile.W, tile.H - 14);
                Img(icons[i], Place(content, 0.5f, 0.5f, 0, 18, 136, 136), false);
                Center(names[i], Place(content, 0.5f, 0, 0, 34, 186, 56), 40, true, Color.White);
                if (badges[i] != null)
                {
                    R b = Place(tile, 1, 1, -8, -6, 70, 70);
                    Img("ui_badge", b, false);
                    Center(badges[i], new R(b.X, b.Y, b.W, b.H - 4), 40, true, Color.White);
                }
            }
        }

        static void Hud(R safe)
        {
            Button(safe, 0, 1, 98, -92, "ui_btn_orange", null, "ic_pause", 128, 134, 0);
            Center("LEVEL 12", Place(safe, 0.5f, 1, -70, -92, 520, 120), 92, true, Color.White);
            Counter(safe, "ic_coin", 1, -215, -92, 290, "1,250", 62);
            Img("ui_plus", Place(safe, 1, 1, -215 + 145 - 26, -92, 84, 84), false);

            R moves = Place(safe, 1, 1, -200, -262, 360, 172);
            Img("ui_panel_dark", moves, true);
            Text("Moves", Place(moves, 0.5f, 0.5f, -50, 36, 200, 56), 42, false, Color.FromArgb(255, 226, 170), StringAlignment.Near);
            Text("7", Place(moves, 0.5f, 0.5f, 74, 36, 110, 70), 62, true, Color.White, StringAlignment.Far);
            for (int i = 0; i < 3; i++) Img(i < 2 ? "ic_star" : "ic_star_empty", Place(moves, 0.5f, 0.5f, -100 + i * 100, -36, 82, 82), false);

            R tray = Place(safe, 0.5f, 0, 0, 168, 1024, 312);
            Img("ui_tray", tray, true);
            string[] names = { "Undo", "Hint", "Extra Hole", "Hammer", "Unscrew" };
            string[] icons = { "ic_undo", "ic_hint", "ic_extrahole", "ic_hammer", "ic_unscrew" };
            string[] counts = { "x3", "x2", "x1", "80", "60" };
            for (int i = 0; i < 5; i++)
            {
                R card = Place(tray, 0.5f, 0.5f, (i - 2) * 194, 36, 176, 190);
                Img("ui_card", card, true);
                R content = new R(card.X, card.Y, card.W, card.H - 190 * 0.07f);
                Img(icons[i], Place(content, 0.5f, 0.5f, 0, 22, 120, 120), false);
                R pill = Place(content, 0.5f, 0, 0, 6, 130, 64);
                Img("ui_pill_green", pill, true);
                bool price = !counts[i].StartsWith("x");
                if (price) Img("ic_coin", Place(pill, 0, 0.5f, 26, 2, 50, 50), false);
                Center(counts[i], new R(pill.X + (price ? 48 : 8), pill.Y, pill.W - (price ? 56 : 16), pill.H - 4), 40, true, Color.White);
                Center(names[i], Place(tray, 0.5f, 0.5f, (i - 2) * 194, -98, 190, 50), 38, true, Color.White);
            }
        }
    }
}
