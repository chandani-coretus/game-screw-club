// Screw Club - final logo (concept B, chosen 2026-12-30), its animated-splash parts and the app icon.
//   LogoGen.exe <docsDir> <fontDir> final <artDir>
// Writes into <artDir> (Resources/Art):
//   logo.png               the full logo (1024 x 640)
//   logo_noscrews.png      the same without the two screws (the splash screws them in)
//   logo_screw.png         one chrome screw head, for the splash animation
//   app_icon.png           1024 x 1024 app icon, no text: red plank with a big chrome screw
// and into <docsDir>: app_icon_foreground.png / app_icon_background.png (Android adaptive icon layers).

using System;
using System.Collections.Generic;
using System.IO;
using ScrewClub.ArtGen;

namespace ScrewClub.LogoGen
{
    public static partial class Program
    {
        // where the two screws sit in logo.png (pixels, 1024 x 640), used by the splash animation
        public const float ScrewLX = 234.4f, ScrewLY = 454.5f, ScrewRX = 789.6f, ScrewRY = 425.5f, ScrewR = 36f;

        static int Final(string docsDir, string artDir)
        {
            Directory.CreateDirectory(artDir);
            Save(ConceptB(true), Path.Combine(artDir, "logo.png"));
            Save(ConceptB(false), Path.Combine(artDir, "logo_noscrews.png"));
            Save(ScrewHead(), Path.Combine(artDir, "logo_screw.png"));
            Canvas icon = AppIcon(true, true);
            Save(icon, Path.Combine(artDir, "app_icon.png"));
            Directory.CreateDirectory(docsDir);
            Save(AppIcon(false, true), Path.Combine(docsDir, "app_icon_foreground.png"));
            Save(AppIcon(true, false), Path.Combine(docsDir, "app_icon_background.png"));
            Save(icon, Path.Combine(docsDir, "app_icon.png"));
            return 0;
        }

        /// <summary>One screw head like the logo's, on a small transparent canvas (128 x 128).</summary>
        static Canvas ScrewHead()
        {
            int n = 128 * Logo.SS;
            var c = new Canvas(n, n);
            float cx = n / 2f, cy = n / 2f - S(6), R = S(ScrewR);
            var hd = new Layer();
            hd.Face = Field.FromFunc(n, n, delegate (float x, float y) { return Shapes.Circle(x, y, cx, cy, R); });
            hd.Depth = (int)S(8); hd.Bevel = S(7); hd.HardEdgeLine = false;
            hd.SideTop = C3.Rgb(110, 114, 126); hd.SideBottom = C3.Rgb(70, 72, 84);
            hd.Shade = Logo.ScrewHeadShade(cx, cy, R, 18, 0);
            Logo.Compose(c, new List<Layer> { hd }, S(11), S(14), S(16), 0.35f);
            return c;
        }

        /// <summary>App icon: sky background, chunky red plank across, giant chrome screw in the middle. No text.</summary>
        public static Canvas AppIcon(bool background, bool foreground)
        {
            int n = 1024 * Logo.SS;
            var c = new Canvas(n, n);
            if (background)
            {
                for (int y = 0; y < n; y++)
                    for (int x = 0; x < n; x++)
                    {
                        float t = y / (float)n;
                        float dx = x - n * 0.5f, dy = y - n * 0.42f;
                        float glow = Math.Max(0, 1 - (float)Math.Sqrt(dx * dx + dy * dy) / (n * 0.6f));
                        C3 col = C3.Lerp(C3.Rgb(64, 168, 240), C3.Rgb(26, 110, 210), t) + new C3(0.25f, 0.22f, 0.12f) * (glow * glow);
                        c.Blend(x, y, col, 1);
                    }
            }
            if (!foreground) return c;
            var layers = new List<Layer>();
            float pcx = n / 2f, pcy = n * 0.52f, phw = n * 0.43f, phh = n * 0.15f, ang = -18f;
            float ca = (float)Math.Cos(ang * Math.PI / 180), sa = (float)Math.Sin(ang * Math.PI / 180);
            Func<float, float, float> plankSdf = delegate (float x, float y)
            {
                float dx = x - pcx, dy = y - pcy;
                float rx = dx * ca + dy * sa, ry = -dx * sa + dy * ca;
                return Shapes.RoundRect(rx, ry, 0, 0, phw, phh, n * 0.07f);
            };
            var plank = new Layer();
            plank.Face = Field.FromFunc(n, n, plankSdf);
            plank.Depth = (int)(n * 0.03f); plank.Bevel = n * 0.018f;
            plank.SideTop = C3.Rgb(150, 36, 30); plank.SideBottom = C3.Rgb(100, 22, 20);
            plank.Shade = Logo.Varnished(C3.Rgb(240, 90, 70), C3.Rgb(190, 50, 42), 11, pcy - phh * 1.6f, pcy + phh * 1.6f, plank.Bevel);
            layers.Add(plank);
            float R = n * 0.2f;
            var hd = new Layer();
            hd.Face = Field.FromFunc(n, n, delegate (float x, float y) { return Shapes.Circle(x, y, pcx, pcy, R); });
            hd.Depth = (int)(n * 0.022f); hd.Bevel = n * 0.02f; hd.HardEdgeLine = false;
            hd.SideTop = C3.Rgb(110, 114, 126); hd.SideBottom = C3.Rgb(70, 72, 84);
            hd.Shade = Logo.ScrewHeadShade(pcx, pcy, R, 22, 0);
            layers.Add(hd);
            Logo.Compose(c, layers, n * 0.012f, n * 0.02f, n * 0.022f, 0.35f);
            return c;
        }
    }
}
