// Screw Club - art generator entry point.
//   ArtGen.exe <outDir> <fontDir> [world|ui|scenes|all] [--sheet <file>]
// Writes the PNG sprites used by the game into <outDir> (ScrewClub/Assets/ScrewClub/Resources/Art).

using System;
using System.Drawing;
using System.Drawing.Drawing2D;
using System.Drawing.Imaging;
using System.IO;

namespace ScrewClub.ArtGen
{
    public static class Program
    {
        public static string FontDir;

        public static int Main(string[] args)
        {
            if (args.Length < 2) { Console.WriteLine("ArtGen <outDir> <fontDir> [world|ui|scenes|all] [--sheet file]"); return 2; }
            string dir = args[0];
            FontDir = args[1];
            string group = args.Length > 2 && !args[2].StartsWith("--") ? args[2] : "all";
            Directory.CreateDirectory(dir);
            var started = DateTime.Now;
            if (group == "world" || group == "all") ArtWorld.Generate(dir);
            if (group == "ui" || group == "all") ArtUI.Generate(dir);
            if (group == "scenes" || group == "all") ArtScenes.Generate(dir);
            if (group == "tex") ArtTex.Generate(dir);
            if (group == "ui3d" || group == "all") ArtUI3D.Generate(dir);
            for (int i = 0; i < args.Length - 1; i++) if (args[i] == "--sheet") ContactSheet(dir, args[i + 1]);
            Console.WriteLine("Art written to " + dir + " in " + (DateTime.Now - started).TotalSeconds.ToString("0.0") + " s");
            return 0;
        }

        /// <summary>All sprites on one checkerboard image, for reviewing.</summary>
        public static void ContactSheet(string dir, string outFile)
        {
            string[] files = Directory.GetFiles(dir, "*.png");
            Array.Sort(files);
            int cell = 200, cols = 6;
            int rows = (files.Length + cols - 1) / cols;
            using (var sheet = new Bitmap(cols * cell, rows * (cell + 16)))
            using (Graphics g = Graphics.FromImage(sheet))
            using (var f = new Font("Segoe UI", 8))
            {
                g.InterpolationMode = InterpolationMode.HighQualityBicubic;
                for (int y = 0; y < sheet.Height; y += 16)
                    for (int x = 0; x < sheet.Width; x += 16)
                        using (var b = new SolidBrush(((x + y) / 16) % 2 == 0 ? Color.FromArgb(150, 150, 150) : Color.FromArgb(120, 120, 120)))
                            g.FillRectangle(b, x, y, 16, 16);
                for (int i = 0; i < files.Length; i++)
                {
                    using (var img = Image.FromFile(files[i]))
                    {
                        float k = Math.Min((cell - 8f) / img.Width, (cell - 8f) / img.Height);
                        int w = (int)(img.Width * k), h = (int)(img.Height * k);
                        int cx = (i % cols) * cell, cy = (i / cols) * (cell + 16);
                        g.DrawImage(img, cx + (cell - w) / 2, cy + (cell - h) / 2, w, h);
                        g.DrawString(Path.GetFileName(files[i]) + " " + img.Width + "x" + img.Height, f, Brushes.Black, cx + 2, cy + cell);
                    }
                }
                sheet.Save(outFile, ImageFormat.Png);
            }
        }
    }
}
