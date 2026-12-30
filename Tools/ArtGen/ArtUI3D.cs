// Screw Club - the glossy "toy plastic" interface from the Phase 1 reference screens:
// candy buttons with light rims and a darker lip underneath (no dark outlines), dark counter pills,
// cream cards, an orange booster tray, the popup frame with a red ribbon, and 3D-looking icons.
//   ArtGen.exe <artDir> <fontDir> ui3d
// Files start with "ui_" (frames) and "ic_" (icons) so they sit next to the older sprites.

using System;
using System.IO;

namespace ScrewClub.ArtGen
{
    public static class ArtUI3D
    {
        static readonly C3 White = new C3(1, 1, 1);
        static readonly C3 Black = new C3(0, 0, 0);
        static readonly C3 Glyph = C3.Rgb(255, 255, 255);
        static readonly C3 GlyphShade = C3.Rgb(120, 62, 22);

        public static void Generate(string dir)
        {
            // buttons (9-slice): face colours top/bottom, lip, rim
            PlasticButton(dir, "ui_btn_orange", 176, 184, 50, C3.Rgb(255, 178, 74), C3.Rgb(246, 128, 32), C3.Rgb(196, 84, 18), C3.Rgb(255, 214, 150));
            PlasticButton(dir, "ui_btn_green", 256, 184, 58, C3.Rgb(150, 230, 84), C3.Rgb(70, 178, 44), C3.Rgb(42, 128, 30), C3.Rgb(200, 248, 150));
            PlasticButton(dir, "ui_btn_blue", 256, 184, 58, C3.Rgb(110, 200, 255), C3.Rgb(44, 140, 230), C3.Rgb(28, 92, 170), C3.Rgb(180, 228, 255));
            PlasticButton(dir, "ui_btn_red", 256, 184, 58, C3.Rgb(255, 120, 110), C3.Rgb(226, 56, 60), C3.Rgb(160, 30, 40), C3.Rgb(255, 190, 180));
            PlasticButton(dir, "ui_btn_cream", 256, 184, 58, C3.Rgb(255, 250, 238), C3.Rgb(250, 228, 190), C3.Rgb(214, 168, 106), C3.Rgb(255, 255, 255));
            RoundClose(dir);
            NavTile(dir);
            PlusButton(Path.Combine(dir, "ui_plus.png"));
            Badge(Path.Combine(dir, "ui_badge.png"));
            DarkPill(Path.Combine(dir, "ui_pill_dark.png"));
            DarkPanel(Path.Combine(dir, "ui_panel_dark.png"));
            Tray(Path.Combine(dir, "ui_tray.png"));
            Card(dir, "ui_card", C3.Rgb(255, 252, 244), C3.Rgb(252, 232, 196), C3.Rgb(226, 178, 112));
            Card(dir, "ui_card_green", C3.Rgb(214, 244, 178), C3.Rgb(156, 214, 112), C3.Rgb(102, 170, 70));
            Card(dir, "ui_card_gold", C3.Rgb(255, 236, 120), C3.Rgb(255, 178, 40), C3.Rgb(236, 110, 20));
            GreenPill(Path.Combine(dir, "ui_pill_green.png"));
            UpgradeCard(Path.Combine(dir, "ui_card_upgrade.png"));
            Bar(Path.Combine(dir, "ui_bar_track.png"), C3.Rgb(228, 206, 168), C3.Rgb(206, 180, 140), true);
            Bar(Path.Combine(dir, "ui_bar_fill.png"), C3.Rgb(255, 210, 64), C3.Rgb(246, 150, 28), false);
            Popup(Path.Combine(dir, "ui_popup.png"));
            RibbonBanner(Path.Combine(dir, "ui_ribbon.png"));
            Toast(Path.Combine(dir, "ui_toast.png"));
            SoftCircle(Path.Combine(dir, "ui_glow.png"));

            // icons
            Coin(Path.Combine(dir, "ic_coin.png"), 192);
            Logs(Path.Combine(dir, "ic_logs.png"), 192);
            Star(Path.Combine(dir, "ic_star.png"), 192, true);
            Star(Path.Combine(dir, "ic_star_empty.png"), 192, false);
            GlyphIcon(Path.Combine(dir, "ic_gear.png"), 160, GearShape);
            GlyphIcon(Path.Combine(dir, "ic_pause.png"), 160, PauseShape);
            GlyphIcon(Path.Combine(dir, "ic_play.png"), 160, PlayShape);
            GlyphIcon(Path.Combine(dir, "ic_close.png"), 160, CloseShape);
            GlyphIcon(Path.Combine(dir, "ic_plus.png"), 160, PlusShape);
            GlyphIcon(Path.Combine(dir, "ic_home.png"), 160, HomeShape);
            GlyphIcon(Path.Combine(dir, "ic_restart.png"), 160, RestartShape);
            GlyphIcon(Path.Combine(dir, "ic_next.png"), 160, NextShape);
            GlyphIcon(Path.Combine(dir, "ic_sound.png"), 160, SoundShape);
            GlyphIcon(Path.Combine(dir, "ic_music.png"), 160, MusicShape);
            GlyphIcon(Path.Combine(dir, "ic_vibrate.png"), 160, VibrateShape);
            GlyphIcon(Path.Combine(dir, "ic_quality.png"), 160, QualityShape);
            GlyphIcon(Path.Combine(dir, "fx_z.png"), 96, ZShape);
            Check(Path.Combine(dir, "ic_check.png"), 128);
            Lock(Path.Combine(dir, "ic_lock.png"), 160);
            Shop(Path.Combine(dir, "ic_shop.png"), 192);
            ScrewIcon(Path.Combine(dir, "ic_skins.png"), 192, C3.Rgb(206, 212, 224));
            ScrewIcon(Path.Combine(dir, "ic_unscrew.png"), 192, C3.Rgb(206, 212, 224));
            MapIcon(Path.Combine(dir, "ic_map.png"), 192);
            Missions(Path.Combine(dir, "ic_missions.png"), 192);
            Gift(Path.Combine(dir, "ic_daily.png"), 192);
            Undo(Path.Combine(dir, "ic_undo.png"), 192);
            Bulb(Path.Combine(dir, "ic_hint.png"), 192);
            ExtraHole(Path.Combine(dir, "ic_extrahole.png"), 192);
            Hammer(Path.Combine(dir, "ic_hammer.png"), 192);
        }

        // ================================================================== helpers

        static Shading Toy(float bevel, float spec)
        {
            return new Shading { Bevel = bevel, Depth = 1.5f, Ambient = 0.74f, Diffuse = 0.34f, Specular = spec, Shininess = 22 };
        }

        static ColorAt Flat(C3 c) { return delegate (float x, float y) { return c; }; }

        static ColorAt VGrad(C3 top, C3 bottom, float y0, float y1)
        {
            return delegate (float x, float y) { return C3.Lerp(top, bottom, Canvas.Clamp01((y - y0) / Math.Max(1, y1 - y0))); };
        }

        static Sdf Offset(Sdf s, float d) { return delegate (float x, float y) { return s(x, y) - d; }; }
        static Sdf Move(Sdf s, float dx, float dy) { return delegate (float x, float y) { return s(x - dx, y - dy); }; }
        static Sdf U(Sdf a, Sdf b) { return delegate (float x, float y) { return Math.Min(a(x, y), b(x, y)); }; }
        static Sdf Sub(Sdf a, Sdf b) { return delegate (float x, float y) { return Math.Max(a(x, y), -b(x, y)); }; }

        static Sdf Rot(Sdf s, float cx, float cy, float deg)
        {
            float a = (float)(-deg * Math.PI / 180), ca = (float)Math.Cos(a), sa = (float)Math.Sin(a);
            return delegate (float x, float y)
            {
                float dx = x - cx, dy = y - cy;
                return s(cx + dx * ca - dy * sa, cy + dx * sa + dy * ca);
            };
        }

        static Sdf Poly(float[] px, float[] py, float round)
        {
            return delegate (float x, float y) { return Shapes.Polygon(x, y, px, py) - round; };
        }

        /// <summary>Light band across the upper part of a shape (glossy plastic).</summary>
        static void Shine(Canvas c, Sdf shape, float cx, float cy, float hw, float hh, float strength)
        {
            c.Gloss(shape, delegate (float x, float y) { return Shapes.RoundRect(x, y, cx, cy, hw, hh, hh); }, strength);
        }

        /// <summary>A glossy raised object: soft shadow, shaded body, highlight band.</summary>
        static void Blob(Canvas c, Sdf s, ColorAt col, float bevel, float shadow)
        {
            if (shadow > 0) c.Shadow(s, 0, shadow * 0.6f, shadow, 0.3f, Black);
            c.Shaded(s, col, Toy(bevel, 0.4f));
        }

        // ================================================================== frames

        /// <summary>Candy button: lip below, light rim, gradient face with a shine. Plus a pressed version.</summary>
        static void PlasticButton(string dir, string name, int w, int h, float radius, C3 top, C3 bottom, C3 lip, C3 rim)
        {
            for (int pressed = 0; pressed < 2; pressed++)
            {
                var c = new Canvas(w, h);
                float lipH = 14, cx = w / 2f, hw = w / 2f - 8, hh = (h - 16 - lipH) / 2f;
                float faceY = 8 + hh + (pressed == 1 ? lipH * 0.65f : 0);
                Sdf face = delegate (float x, float y) { return Shapes.RoundRect(x, y, cx, faceY, hw, hh, radius); };
                Sdf baseS = delegate (float x, float y) { return Shapes.RoundRect(x, y, cx, 8 + hh + lipH, hw, hh, radius); };
                c.Shadow(U(face, baseS), 0, 4, 6, pressed == 1 ? 0.2f : 0.28f, Black);
                c.Shaded(baseS, Flat(lip), Toy(8, 0.08f));
                c.Shaded(face, Flat(rim), Toy(6, 0.2f));
                Sdf inner = Offset(face, -6);
                c.Shaded(inner, VGrad(top, bottom, faceY - hh, faceY + hh), Toy(10, 0.25f));
                Shine(c, inner, cx, faceY - hh * 0.48f, hw - radius * 0.55f, hh * 0.3f, 0.32f);
                c.Save(Path.Combine(dir, name + (pressed == 1 ? "_pressed" : "") + ".png"));
            }
        }

        static void RoundClose(string dir)
        {
            for (int pressed = 0; pressed < 2; pressed++)
            {
                int s = 144; var c = new Canvas(s, s + 8);
                float cy = pressed == 1 ? 72 : 66;
                Sdf face = delegate (float x, float y) { return Shapes.Circle(x, y, 72, cy, 60); };
                Sdf baseS = delegate (float x, float y) { return Shapes.Circle(x, y, 72, 76, 60); };
                c.Shadow(U(face, baseS), 0, 4, 6, 0.3f, Black);
                c.Shaded(baseS, Flat(C3.Rgb(160, 26, 34)), Toy(8, 0.1f));
                c.Shaded(face, Flat(White), Toy(6, 0.2f));
                Sdf inner = Offset(face, -8);
                c.Shaded(inner, VGrad(C3.Rgb(255, 106, 96), C3.Rgb(218, 40, 46), cy - 52, cy + 52), Toy(12, 0.3f));
                Shine(c, inner, 72, cy - 26, 26, 10, 0.3f);
                Sdf x1 = delegate (float x, float y) { return Shapes.Capsule(x, y, 52, cy - 20, 92, cy + 20, 9); };
                Sdf x2 = delegate (float x, float y) { return Shapes.Capsule(x, y, 92, cy - 20, 52, cy + 20, 9); };
                Sdf cross = U(x1, x2);
                c.Shadow(cross, 0, 3, 3, 0.35f, C3.Rgb(110, 10, 20));
                c.Shaded(cross, Flat(White), Toy(4, 0.2f));
                c.Save(Path.Combine(dir, "ui_close" + (pressed == 1 ? "_pressed" : "") + ".png"));
            }
        }

        /// <summary>Orange tile for the bottom menu (Shop, Skins, Map, Missions, Daily).</summary>
        static void NavTile(string dir)
        {
            for (int pressed = 0; pressed < 2; pressed++)
            {
                int w = 200, h = 212; var c = new Canvas(w, h);
                float lipH = 14, hh = (h - 16 - lipH) / 2f, faceY = 8 + hh + (pressed == 1 ? 9 : 0);
                Sdf face = delegate (float x, float y) { return Shapes.RoundRect(x, y, 100, faceY, 92, hh, 40); };
                Sdf baseS = delegate (float x, float y) { return Shapes.RoundRect(x, y, 100, 8 + hh + lipH, 92, hh, 40); };
                c.Shadow(U(face, baseS), 0, 4, 6, 0.28f, Black);
                c.Shaded(baseS, Flat(C3.Rgb(186, 82, 22)), Toy(8, 0.08f));
                c.Shaded(face, Flat(C3.Rgb(255, 232, 186)), Toy(6, 0.2f));
                Sdf inner = Offset(face, -9);
                c.Shaded(inner, VGrad(C3.Rgb(255, 196, 98), C3.Rgb(244, 140, 46), faceY - hh, faceY + hh), Toy(12, 0.22f));
                Shine(c, inner, 100, faceY - hh * 0.55f, 58, 14, 0.25f);
                c.Save(Path.Combine(dir, "ui_nav" + (pressed == 1 ? "_pressed" : "") + ".png"));
            }
        }

        static void PlusButton(string file)
        {
            int s = 104; var c = new Canvas(s, s);
            Sdf face = delegate (float x, float y) { return Shapes.RoundRect(x, y, 52, 48, 42, 40, 18); };
            Sdf baseS = delegate (float x, float y) { return Shapes.RoundRect(x, y, 52, 56, 42, 40, 18); };
            c.Shadow(U(face, baseS), 0, 3, 4, 0.3f, Black);
            c.Shaded(baseS, Flat(C3.Rgb(40, 126, 30)), Toy(6, 0.1f));
            c.Shaded(face, Flat(White), Toy(4, 0.2f));
            Sdf inner = Offset(face, -6);
            c.Shaded(inner, VGrad(C3.Rgb(140, 226, 80), C3.Rgb(64, 172, 42), 10, 88), Toy(8, 0.3f));
            Sdf plus = U(delegate (float x, float y) { return Shapes.Capsule(x, y, 32, 48, 72, 48, 8); }, delegate (float x, float y) { return Shapes.Capsule(x, y, 52, 28, 52, 68, 8); });
            c.Shadow(plus, 0, 2, 2, 0.3f, C3.Rgb(20, 80, 10));
            c.Shaded(plus, Flat(White), Toy(3, 0.2f));
            c.Save(file);
        }

        static void Badge(string file)
        {
            int s = 88; var c = new Canvas(s, s);
            Sdf o = delegate (float x, float y) { return Shapes.Circle(x, y, 44, 42, 38); };
            c.Shadow(o, 0, 3, 4, 0.35f, Black);
            c.Shaded(o, Flat(White), Toy(4, 0.2f));
            Sdf i = Offset(o, -6);
            c.Shaded(i, VGrad(C3.Rgb(255, 88, 80), C3.Rgb(214, 28, 40), 10, 76), Toy(8, 0.35f));
            Shine(c, i, 44, 24, 16, 6, 0.3f);
            c.Save(file);
        }

        /// <summary>Dark brown counter pill with a tan rim (coins, logs, stars). 9-slice.</summary>
        static void DarkPill(string file)
        {
            int w = 192, h = 104; var c = new Canvas(w, h);
            Sdf pill = delegate (float x, float y) { return Shapes.RoundRect(x, y, 96, 50, 88, 40, 40); };
            c.Shadow(pill, 0, 4, 6, 0.3f, Black);
            c.Shaded(pill, VGrad(C3.Rgb(250, 214, 150), C3.Rgb(214, 150, 80), 10, 90), Toy(5, 0.25f));
            Sdf inner = Offset(pill, -6);
            c.Shaded(inner, VGrad(C3.Rgb(74, 38, 20), C3.Rgb(100, 54, 28), 16, 84), new Shading { Bevel = 10, Depth = -1.2f, Ambient = 0.9f, Diffuse = 0.15f, Specular = 0.05f });
            c.Save(file);
        }

        /// <summary>Dark panel with a cream rim (the Moves box). 9-slice.</summary>
        static void DarkPanel(string file)
        {
            int s = 176; var c = new Canvas(s, s);
            Sdf box = delegate (float x, float y) { return Shapes.RoundRect(x, y, 88, 86, 80, 78, 40); };
            c.Shadow(box, 0, 5, 7, 0.3f, Black);
            c.Shaded(box, VGrad(C3.Rgb(255, 232, 180), C3.Rgb(234, 184, 110), 8, 164), Toy(6, 0.25f));
            Sdf inner = Offset(box, -8);
            c.Shaded(inner, VGrad(C3.Rgb(96, 50, 24), C3.Rgb(80, 40, 18), 16, 160), new Shading { Bevel = 10, Depth = -1.2f, Ambient = 0.95f, Diffuse = 0.1f, Specular = 0.05f });
            c.Save(file);
        }

        /// <summary>Orange booster tray along the bottom of the gameplay screen. 9-slice.</summary>
        static void Tray(string file)
        {
            int s = 256; var c = new Canvas(s, s);
            float lip = 16;
            Sdf face = delegate (float x, float y) { return Shapes.RoundRect(x, y, 128, 120, 120, 112, 56); };
            Sdf baseS = delegate (float x, float y) { return Shapes.RoundRect(x, y, 128, 120 + lip, 120, 112, 56); };
            c.Shadow(U(face, baseS), 0, 6, 10, 0.3f, Black);
            c.Shaded(baseS, Flat(C3.Rgb(200, 112, 40)), Toy(8, 0.08f));
            c.Shaded(face, VGrad(C3.Rgb(255, 216, 150), C3.Rgb(250, 182, 96), 8, 232), Toy(10, 0.25f));
            Sdf inner = Offset(face, -12);
            c.Shaded(inner, VGrad(C3.Rgb(255, 230, 186), C3.Rgb(250, 206, 140), 20, 220), new Shading { Bevel = 10, Depth = -1f, Ambient = 0.95f, Diffuse = 0.12f, Specular = 0.05f });
            c.Save(file);
        }

        /// <summary>Card (booster slots, reward days). 9-slice, plus pressed.</summary>
        static void Card(string dir, string name, C3 top, C3 bottom, C3 lip)
        {
            for (int pressed = 0; pressed < 2; pressed++)
            {
                int w = 176, h = 200; var c = new Canvas(w, h);
                float lipH = 10, hh = (h - 12 - lipH) / 2f, faceY = 6 + hh + (pressed == 1 ? 7 : 0);
                Sdf face = delegate (float x, float y) { return Shapes.RoundRect(x, y, 88, faceY, 82, hh, 36); };
                Sdf baseS = delegate (float x, float y) { return Shapes.RoundRect(x, y, 88, 6 + hh + lipH, 82, hh, 36); };
                c.Shadow(U(face, baseS), 0, 3, 5, 0.22f, Black);
                c.Shaded(baseS, Flat(lip), Toy(6, 0.08f));
                c.Shaded(face, Flat(White), Toy(5, 0.2f));
                c.Shaded(Offset(face, -5), VGrad(top, bottom, faceY - hh, faceY + hh), Toy(10, 0.18f));
                c.Save(Path.Combine(dir, name + (pressed == 1 ? "_pressed" : "") + ".png"));
            }
        }

        static void GreenPill(string file)
        {
            int w = 136, h = 76; var c = new Canvas(w, h);
            Sdf pill = delegate (float x, float y) { return Shapes.RoundRect(x, y, 68, 36, 62, 30, 30); };
            c.Shadow(pill, 0, 3, 4, 0.25f, Black);
            c.Shaded(pill, Flat(C3.Rgb(214, 250, 176)), Toy(4, 0.2f));
            Sdf inner = Offset(pill, -5);
            c.Shaded(inner, VGrad(C3.Rgb(110, 210, 70), C3.Rgb(52, 160, 40), 8, 66), Toy(8, 0.3f));
            Shine(c, inner, 68, 22, 40, 6, 0.25f);
            c.Save(file);
        }

        /// <summary>Wide cream card for "Next upgrade" on the home screen. 9-slice.</summary>
        static void UpgradeCard(string file)
        {
            int w = 256, h = 140; var c = new Canvas(w, h);
            Sdf face = delegate (float x, float y) { return Shapes.RoundRect(x, y, 128, 62, 120, 54, 54); };
            Sdf baseS = delegate (float x, float y) { return Shapes.RoundRect(x, y, 128, 72, 120, 54, 54); };
            c.Shadow(U(face, baseS), 0, 4, 8, 0.25f, Black);
            c.Shaded(baseS, Flat(C3.Rgb(226, 170, 98)), Toy(6, 0.08f));
            c.Shaded(face, Flat(C3.Rgb(255, 236, 196)), Toy(5, 0.2f));
            c.Shaded(Offset(face, -6), VGrad(C3.Rgb(255, 251, 240), C3.Rgb(255, 240, 210), 12, 112), Toy(10, 0.15f));
            c.Save(file);
        }

        static void Bar(string file, C3 top, C3 bottom, bool inset)
        {
            int w = 128, h = 52; var c = new Canvas(w, h);
            Sdf bar = delegate (float x, float y) { return Shapes.RoundRect(x, y, 64, 26, 60, 22, 22); };
            if (inset)
                c.Shaded(bar, VGrad(bottom, top, 4, 48), new Shading { Bevel = 8, Depth = -1.4f, Ambient = 0.95f, Diffuse = 0.15f, Specular = 0.03f });
            else
            {
                c.Shaded(bar, VGrad(top, bottom, 4, 48), Toy(8, 0.3f));
                Shine(c, bar, 64, 15, 46, 5, 0.35f);
            }
            c.Save(file);
        }

        /// <summary>Popup window: orange wooden frame with a cream inside. 9-slice.</summary>
        static void Popup(string file)
        {
            int s = 352; var c = new Canvas(s, s);
            float lip = 18;
            Sdf face = delegate (float x, float y) { return Shapes.RoundRect(x, y, 176, 166, 166, 156, 72); };
            Sdf baseS = delegate (float x, float y) { return Shapes.RoundRect(x, y, 176, 166 + lip, 166, 156, 72); };
            c.Shadow(U(face, baseS), 0, 10, 16, 0.4f, Black);
            c.Shaded(baseS, Flat(C3.Rgb(170, 86, 30)), Toy(10, 0.08f));
            ColorAt frame = delegate (float x, float y)
            {
                C3 g = VGrad(C3.Rgb(252, 184, 96), C3.Rgb(232, 132, 54), 10, 330)(x, y);
                return C3.Lerp(g, Wood.Grain(y, x, C3.Rgb(250, 180, 96), C3.Rgb(222, 128, 56), 61, 0.35f), 0.35f);
            };
            c.Shaded(face, frame, Toy(14, 0.3f));
            Sdf inner = Offset(face, -36);
            c.Shaded(Offset(inner, 4), Flat(C3.Rgb(255, 232, 190)), Toy(4, 0.1f));
            c.Shaded(inner, VGrad(C3.Rgb(255, 250, 236), C3.Rgb(255, 242, 220), 40, 300), new Shading { Bevel = 12, Depth = -1f, Ambient = 0.97f, Diffuse = 0.08f, Specular = 0.02f });
            c.Save(file);
        }

        /// <summary>Red ribbon banner with folded tails, for popup titles. 9-slice (left/right 190).</summary>
        static void RibbonBanner(string file)
        {
            int w = 640, h = 216; var c = new Canvas(w, h);
            C3 dark = C3.Rgb(176, 28, 44), darker = C3.Rgb(124, 18, 32);
            Sdf tailL = Poly(new float[] { 8, 120, 120, 8, 52 }, new float[] { 74, 74, 176, 176, 125 }, 2);
            Sdf tailR = Poly(new float[] { w - 8, w - 120, w - 120, w - 8, w - 52 }, new float[] { 74, 74, 176, 176, 125 }, 2);
            Sdf foldL = Poly(new float[] { 100, 160, 160 }, new float[] { 150, 150, 186 }, 0);
            Sdf foldR = Poly(new float[] { w - 100, w - 160, w - 160 }, new float[] { 150, 150, 186 }, 0);
            Sdf body = delegate (float x, float y) { return Shapes.RoundRect(x, y, w / 2f, 92, w / 2f - 84, 66, 30); };
            c.Shadow(U(U(tailL, tailR), body), 0, 8, 12, 0.35f, Black);
            c.Shaded(U(tailL, tailR), Flat(dark), Toy(6, 0.1f));
            c.FillShape(U(foldL, foldR), Flat(darker), 1);
            c.Shaded(Move(body, 0, 10), Flat(C3.Rgb(170, 26, 42)), Toy(8, 0.05f));
            c.Shaded(body, VGrad(C3.Rgb(255, 108, 108), C3.Rgb(226, 52, 66), 26, 158), Toy(14, 0.25f));
            Shine(c, body, w / 2f, 48, w / 2f - 120, 12, 0.35f);
            c.Save(file);
        }

        static void Toast(string file)
        {
            int w = 160, h = 112; var c = new Canvas(w, h);
            Sdf box = delegate (float x, float y) { return Shapes.RoundRect(x, y, 80, 54, 72, 46, 40); };
            c.Shadow(box, 0, 4, 8, 0.35f, Black);
            c.FillShape(box, VGrad(C3.Rgb(96, 52, 26), C3.Rgb(72, 38, 18), 8, 100), 0.94f);
            c.Save(file);
        }

        static void SoftCircle(string file)
        {
            int s = 128; var c = new Canvas(s, s);
            for (int y = 0; y < s; y++)
                for (int x = 0; x < s; x++)
                {
                    float dx = (x + 0.5f - 64) / 64f, dy = (y + 0.5f - 64) / 64f;
                    float r = (float)Math.Sqrt(dx * dx + dy * dy);
                    float a = Canvas.Clamp01(1 - r);
                    c.Blend(x, y, White, a * a);
                }
            c.Save(file);
        }

        // ================================================================== icons

        static void Coin(string file, int s)
        {
            var c = new Canvas(s, s);
            float cx = s / 2f, cy = s / 2f - 4, R = s * 0.42f;
            Sdf edge = delegate (float x, float y) { return Shapes.Ellipse(x, y, cx, cy + 8, R, R * 0.98f); };
            Sdf face = delegate (float x, float y) { return Shapes.Circle(x, y, cx, cy, R); };
            c.Shadow(U(edge, face), 0, 4, 6, 0.3f, Black);
            c.Shaded(edge, Flat(C3.Rgb(196, 120, 20)), Toy(8, 0.2f));
            c.Shaded(face, VGrad(C3.Rgb(255, 222, 92), C3.Rgb(246, 170, 30), cy - R, cy + R), Toy(10, 0.5f));
            Sdf rim = Offset(face, -R * 0.17f);
            c.Shaded(rim, VGrad(C3.Rgb(238, 160, 28), C3.Rgb(255, 204, 70), cy - R, cy + R), new Shading { Bevel = 8, Depth = -1.4f, Ambient = 0.9f, Diffuse = 0.3f, Specular = 0.2f });
            float[] xs, ys;
            Shapes.Star(cx, cy + 2, R * 0.5f, R * 0.24f, 5, 0, out xs, out ys);
            Sdf star = Poly(xs, ys, 3);
            c.Shaded(star, Flat(C3.Rgb(255, 214, 72)), Toy(8, 0.6f));
            Shine(c, face, cx - R * 0.15f, cy - R * 0.55f, R * 0.45f, R * 0.12f, 0.35f);
            c.Save(file);
        }

        static void LogShape(Canvas c, float ex, float ey, float r, float len, float angDeg)
        {
            float a = (float)(angDeg * Math.PI / 180);
            float bx = ex + (float)Math.Cos(a) * len, by = ey + (float)Math.Sin(a) * len;
            Sdf body = delegate (float x, float y) { return Shapes.Capsule(x, y, ex, ey, bx, by, r); };
            c.Shadow(body, 0, 4, 5, 0.25f, Black);
            c.Shaded(body, delegate (float x, float y) { return Wood.Grain(x * 0.7f + y * 0.7f, y - x, C3.Rgb(214, 150, 86), C3.Rgb(160, 96, 48), 31, 0.6f); }, Toy(r * 0.7f, 0.25f));
            Sdf end = delegate (float x, float y) { return Shapes.Circle(x, y, ex, ey, r * 0.98f); };
            c.Shaded(end, Flat(C3.Rgb(176, 110, 56)), Toy(4, 0.1f));
            Sdf endIn = delegate (float x, float y) { return Shapes.Circle(x, y, ex, ey, r * 0.8f); };
            c.Shaded(endIn, delegate (float x, float y)
            {
                float d = (float)Math.Sqrt((x - ex) * (x - ex) + (y - ey) * (y - ey)) / (r * 0.8f);
                float ring = 0.5f + 0.5f * (float)Math.Cos(d * 18);
                return C3.Lerp(C3.Rgb(252, 230, 182), C3.Rgb(226, 178, 118), (float)Math.Pow(ring, 3));
            }, Toy(4, 0.15f));
        }

        static void Logs(string file, int s)
        {
            var c = new Canvas(s, s);
            float r = s * 0.15f;
            LogShape(c, s * 0.62f, s * 0.42f, r, s * 0.3f, 205);
            LogShape(c, s * 0.46f, s * 0.68f, r, s * 0.3f, 205);
            LogShape(c, s * 0.78f, s * 0.68f, r, s * 0.3f, 205);
            c.Save(file);
        }

        static void Star(string file, int s, bool full)
        {
            var c = new Canvas(s, s);
            float cx = s / 2f, cy = s / 2f + 4;
            float[] xs, ys;
            Shapes.Star(cx, cy, s * 0.42f, s * 0.2f, 5, 0, out xs, out ys);
            Sdf star = Poly(xs, ys, s * 0.04f);
            c.Shadow(star, 0, 4, 6, 0.3f, Black);
            if (full)
            {
                c.Shaded(Move(star, 0, 6), Flat(C3.Rgb(222, 130, 14)), Toy(8, 0.1f));
                c.Shaded(star, VGrad(C3.Rgb(255, 236, 90), C3.Rgb(255, 180, 24), cy - s * 0.42f, cy + s * 0.3f), Toy(s * 0.12f, 0.55f));
                Shine(c, star, cx - s * 0.06f, cy - s * 0.18f, s * 0.12f, s * 0.05f, 0.4f);
            }
            else
            {
                c.Shaded(star, VGrad(C3.Rgb(130, 84, 52), C3.Rgb(100, 62, 38), cy - s * 0.42f, cy + s * 0.3f), new Shading { Bevel = s * 0.1f, Depth = -1.2f, Ambient = 0.95f, Diffuse = 0.2f, Specular = 0.05f });
            }
            c.Save(file);
        }

        /// <summary>White symbol with a soft darker shadow under it (for coloured buttons).</summary>
        static void GlyphIcon(string file, int s, Func<float, Sdf> shape)
        {
            var c = new Canvas(s, s);
            Sdf g = shape(s);
            c.Shadow(g, 0, s * 0.035f, s * 0.03f, 0.45f, GlyphShade);
            c.Shaded(g, Flat(Glyph), new Shading { Bevel = s * 0.04f, Depth = 1.2f, Ambient = 0.88f, Diffuse = 0.16f, Specular = 0.15f });
            c.Save(file);
        }

        static Sdf GearShape(float s)
        {
            float cx = s / 2, cy = s / 2, R = s * 0.3f;
            return delegate (float x, float y)
            {
                float d = Shapes.Circle(x, y, cx, cy, R);
                for (int i = 0; i < 8; i++)
                {
                    double a = i * Math.PI / 4;
                    float ca = (float)Math.Cos(a), sa = (float)Math.Sin(a);
                    float lx = (x - cx) * ca + (y - cy) * sa, ly = -(x - cx) * sa + (y - cy) * ca;
                    d = Math.Min(d, Shapes.RoundRect(lx, ly, R * 1.12f, 0, R * 0.3f, R * 0.26f, R * 0.1f));
                }
                return Math.Max(d, -Shapes.Circle(x, y, cx, cy, R * 0.42f));
            };
        }

        static Sdf PauseShape(float s)
        {
            return delegate (float x, float y) { return Math.Min(Shapes.RoundRect(x, y, s * 0.36f, s * 0.5f, s * 0.1f, s * 0.3f, s * 0.07f), Shapes.RoundRect(x, y, s * 0.64f, s * 0.5f, s * 0.1f, s * 0.3f, s * 0.07f)); };
        }

        static Sdf PlayShape(float s)
        {
            return Poly(new float[] { s * 0.36f, s * 0.36f, s * 0.72f }, new float[] { s * 0.26f, s * 0.74f, s * 0.5f }, s * 0.06f);
        }

        static Sdf CloseShape(float s)
        {
            return delegate (float x, float y) { return Math.Min(Shapes.Capsule(x, y, s * 0.3f, s * 0.3f, s * 0.7f, s * 0.7f, s * 0.08f), Shapes.Capsule(x, y, s * 0.7f, s * 0.3f, s * 0.3f, s * 0.7f, s * 0.08f)); };
        }

        static Sdf PlusShape(float s)
        {
            return delegate (float x, float y) { return Math.Min(Shapes.Capsule(x, y, s * 0.26f, s * 0.5f, s * 0.74f, s * 0.5f, s * 0.09f), Shapes.Capsule(x, y, s * 0.5f, s * 0.26f, s * 0.5f, s * 0.74f, s * 0.09f)); };
        }

        static Sdf HomeShape(float s)
        {
            Sdf roof = Poly(new float[] { s * 0.5f, s * 0.84f, s * 0.16f }, new float[] { s * 0.18f, s * 0.48f, s * 0.48f }, s * 0.04f);
            Sdf body = delegate (float x, float y) { return Shapes.RoundRect(x, y, s * 0.5f, s * 0.62f, s * 0.24f, s * 0.18f, s * 0.04f); };
            Sdf door = delegate (float x, float y) { return Shapes.RoundRect(x, y, s * 0.5f, s * 0.72f, s * 0.07f, s * 0.11f, s * 0.03f); };
            return Sub(U(roof, body), door);
        }

        static Sdf RestartShape(float s)
        {
            float cx = s * 0.5f, cy = s * 0.53f, R = s * 0.24f;
            Sdf ring = delegate (float x, float y)
            {
                float d = Math.Abs(Shapes.Circle(x, y, cx, cy, R)) - s * 0.075f;
                // gap at the top right for the arrow head
                float a = (float)Math.Atan2(y - cy, x - cx);
                if (a > -1.75f && a < -0.55f) d = Math.Max(d, s * 0.03f);
                return d;
            };
            Sdf head = Poly(new float[] { s * 0.56f, s * 0.82f, s * 0.6f }, new float[] { s * 0.14f, s * 0.3f, s * 0.42f }, s * 0.02f);
            return U(ring, head);
        }

        static Sdf NextShape(float s)
        {
            Sdf shaft = delegate (float x, float y) { return Shapes.Capsule(x, y, s * 0.24f, s * 0.5f, s * 0.58f, s * 0.5f, s * 0.085f); };
            Sdf head = Poly(new float[] { s * 0.52f, s * 0.8f, s * 0.52f }, new float[] { s * 0.26f, s * 0.5f, s * 0.74f }, s * 0.04f);
            return U(shaft, head);
        }

        static Sdf SoundShape(float s)
        {
            Sdf box = delegate (float x, float y) { return Shapes.RoundRect(x, y, s * 0.27f, s * 0.5f, s * 0.08f, s * 0.11f, s * 0.03f); };
            Sdf cone = Poly(new float[] { s * 0.3f, s * 0.52f, s * 0.52f, s * 0.3f }, new float[] { s * 0.4f, s * 0.22f, s * 0.78f, s * 0.6f }, s * 0.03f);
            Sdf w1 = Arc(s * 0.55f, s * 0.5f, s * 0.13f, s * 0.04f);
            Sdf w2 = Arc(s * 0.55f, s * 0.5f, s * 0.25f, s * 0.04f);
            return U(U(box, cone), U(w1, w2));
        }

        static Sdf Arc(float cx, float cy, float r, float t)
        {
            return delegate (float x, float y)
            {
                float d = Math.Abs(Shapes.Circle(x, y, cx, cy, r)) - t;
                if (x < cx + r * 0.25f) d = Math.Max(d, cx + r * 0.25f - x);
                return d;
            };
        }

        static Sdf MusicShape(float s)
        {
            Sdf n1 = delegate (float x, float y) { return Shapes.Ellipse(x, y, s * 0.33f, s * 0.7f, s * 0.11f, s * 0.085f); };
            Sdf n2 = delegate (float x, float y) { return Shapes.Ellipse(x, y, s * 0.67f, s * 0.62f, s * 0.11f, s * 0.085f); };
            Sdf st1 = delegate (float x, float y) { return Shapes.RoundRect(x, y, s * 0.42f, s * 0.46f, s * 0.03f, s * 0.24f, s * 0.02f); };
            Sdf st2 = delegate (float x, float y) { return Shapes.RoundRect(x, y, s * 0.76f, s * 0.38f, s * 0.03f, s * 0.24f, s * 0.02f); };
            Sdf beam = Poly(new float[] { s * 0.39f, s * 0.79f, s * 0.79f, s * 0.39f }, new float[] { s * 0.2f, s * 0.12f, s * 0.24f, s * 0.32f }, s * 0.01f);
            return U(U(U(n1, n2), U(st1, st2)), beam);
        }

        static Sdf VibrateShape(float s)
        {
            Sdf phone = delegate (float x, float y) { return Shapes.RoundRect(x, y, s * 0.5f, s * 0.5f, s * 0.15f, s * 0.27f, s * 0.05f); };
            Sdf screen = delegate (float x, float y) { return Shapes.RoundRect(x, y, s * 0.5f, s * 0.48f, s * 0.1f, s * 0.19f, s * 0.02f); };
            Sdf l1 = delegate (float x, float y) { return Shapes.Capsule(x, y, s * 0.22f, s * 0.36f, s * 0.22f, s * 0.64f, s * 0.035f); };
            Sdf r1 = delegate (float x, float y) { return Shapes.Capsule(x, y, s * 0.78f, s * 0.36f, s * 0.78f, s * 0.64f, s * 0.035f); };
            Sdf l2 = delegate (float x, float y) { return Shapes.Capsule(x, y, s * 0.11f, s * 0.42f, s * 0.11f, s * 0.58f, s * 0.035f); };
            Sdf r2 = delegate (float x, float y) { return Shapes.Capsule(x, y, s * 0.89f, s * 0.42f, s * 0.89f, s * 0.58f, s * 0.035f); };
            return U(Sub(phone, screen), U(U(l1, r1), U(l2, r2)));
        }

        static Sdf QualityShape(float s)
        {
            // a sparkle: graphics quality
            float[] xs, ys;
            Shapes.Star(s * 0.46f, s * 0.54f, s * 0.34f, s * 0.11f, 4, 0, out xs, out ys);
            Sdf big = Poly(xs, ys, s * 0.02f);
            Shapes.Star(s * 0.76f, s * 0.26f, s * 0.14f, s * 0.05f, 4, 0, out xs, out ys);
            Sdf small = Poly(xs, ys, s * 0.01f);
            return U(big, small);
        }

        static Sdf ZShape(float s)
        {
            return Poly(new float[] { s * 0.22f, s * 0.78f, s * 0.78f, s * 0.44f, s * 0.78f, s * 0.78f, s * 0.22f, s * 0.22f, s * 0.56f, s * 0.22f },
                        new float[] { s * 0.2f, s * 0.2f, s * 0.34f, s * 0.66f, s * 0.66f, s * 0.8f, s * 0.8f, s * 0.66f, s * 0.34f, s * 0.34f }, s * 0.03f);
        }

        static void Check(string file, int s)
        {
            var c = new Canvas(s, s);
            Sdf o = delegate (float x, float y) { return Shapes.Circle(x, y, s / 2f, s / 2f - 2, s * 0.42f); };
            c.Shadow(o, 0, 3, 4, 0.3f, Black);
            c.Shaded(o, Flat(White), Toy(4, 0.2f));
            Sdf i = Offset(o, -s * 0.06f);
            c.Shaded(i, VGrad(C3.Rgb(110, 214, 70), C3.Rgb(40, 160, 44), 10, s - 10), Toy(8, 0.35f));
            Sdf tick = delegate (float x, float y) { return Math.Min(Shapes.Capsule(x, y, s * 0.3f, s * 0.5f, s * 0.44f, s * 0.64f, s * 0.07f), Shapes.Capsule(x, y, s * 0.44f, s * 0.64f, s * 0.72f, s * 0.34f, s * 0.07f)); };
            c.Shaded(tick, Flat(White), Toy(3, 0.2f));
            c.Save(file);
        }

        static void Lock(string file, int s)
        {
            var c = new Canvas(s, s);
            Sdf shackle = delegate (float x, float y)
            {
                float d = Math.Abs(Shapes.Circle(x, y, s * 0.5f, s * 0.42f, s * 0.17f)) - s * 0.05f;
                if (y > s * 0.42f) d = Math.Max(d, Math.Abs(x - s * 0.5f) - s * 0.22f);
                return d;
            };
            Sdf body = delegate (float x, float y) { return Shapes.RoundRect(x, y, s * 0.5f, s * 0.62f, s * 0.27f, s * 0.2f, s * 0.07f); };
            c.Shadow(U(shackle, body), 0, 4, 5, 0.3f, Black);
            c.Shaded(shackle, Flat(C3.Rgb(190, 196, 210)), new Shading { Bevel = s * 0.04f, Depth = 2, Ambient = 0.7f, Diffuse = 0.4f, Specular = 0.7f, Shininess = 30 });
            c.Shaded(body, VGrad(C3.Rgb(255, 214, 80), C3.Rgb(232, 150, 30), s * 0.42f, s * 0.82f), Toy(s * 0.06f, 0.5f));
            Sdf hole = delegate (float x, float y) { return Math.Min(Shapes.Circle(x, y, s * 0.5f, s * 0.58f, s * 0.05f), Shapes.RoundRect(x, y, s * 0.5f, s * 0.67f, s * 0.022f, s * 0.06f, s * 0.01f)); };
            c.FillShape(hole, Flat(C3.Rgb(120, 70, 20)), 1);
            c.Save(file);
        }

        static void Shop(string file, int s)
        {
            var c = new Canvas(s, s);
            Sdf body = delegate (float x, float y) { return Shapes.RoundRect(x, y, s * 0.5f, s * 0.62f, s * 0.34f, s * 0.24f, s * 0.05f); };
            Blob(c, body, VGrad(C3.Rgb(255, 238, 200), C3.Rgb(240, 206, 150), s * 0.4f, s * 0.86f), s * 0.04f, 6);
            Sdf door = delegate (float x, float y) { return Shapes.RoundRect(x, y, s * 0.36f, s * 0.7f, s * 0.08f, s * 0.15f, s * 0.03f); };
            c.Shaded(door, Flat(C3.Rgb(120, 66, 34)), Toy(4, 0.2f));
            Sdf win = delegate (float x, float y) { return Shapes.RoundRect(x, y, s * 0.64f, s * 0.62f, s * 0.11f, s * 0.08f, s * 0.03f); };
            c.Shaded(win, VGrad(C3.Rgb(150, 220, 255), C3.Rgb(70, 160, 230), s * 0.54f, s * 0.7f), Toy(4, 0.5f));
            // awning with red and white stripes and a scalloped edge
            Sdf awn = delegate (float x, float y)
            {
                float d = Shapes.RoundRect(x, y, s * 0.5f, s * 0.3f, s * 0.42f, s * 0.11f, s * 0.04f);
                float sc = float.MaxValue;
                for (int i = 0; i < 5; i++) sc = Math.Min(sc, Shapes.Circle(x, y, s * (0.164f + i * 0.168f), s * 0.41f, s * 0.084f));
                return Math.Min(d, Math.Max(sc, y - s * 0.52f));
            };
            c.Shadow(awn, 0, 4, 5, 0.3f, Black);
            c.Shaded(awn, delegate (float x, float y) { int band = (int)Math.Floor((x - s * 0.08f) / (s * 0.168f)); return band % 2 == 0 ? C3.Rgb(236, 64, 64) : C3.Rgb(255, 248, 240); }, Toy(s * 0.04f, 0.35f));
            c.Save(file);
        }

        static void ScrewIcon(string file, int s, C3 metal)
        {
            var c = new Canvas(s, s);
            float hx = s * 0.36f, hy = s * 0.34f, R = s * 0.2f;
            Sdf shaft = delegate (float x, float y) { return Shapes.Capsule(x, y, hx, hy, s * 0.76f, s * 0.76f, s * 0.085f); };
            c.Shadow(shaft, 0, 4, 5, 0.3f, Black);
            c.Shaded(shaft, delegate (float x, float y)
            {
                float along = ((x - hx) + (y - hy)) * 0.7071f;
                float ridge = 0.5f + 0.5f * (float)Math.Sin(along * 0.55f);
                return C3.Lerp(C3.Rgb(140, 148, 164), metal, ridge);
            }, new Shading { Bevel = s * 0.06f, Depth = 2, Ambient = 0.7f, Diffuse = 0.4f, Specular = 0.7f, Shininess = 30 });
            Sdf head = delegate (float x, float y) { return Shapes.Circle(x, y, hx, hy, R); };
            c.Shadow(head, 0, 4, 5, 0.3f, Black);
            c.Shaded(head, VGrad(C3.Rgb(240, 244, 250), C3.Rgb(160, 168, 184), hy - R, hy + R), new Shading { Dome = true, DomeRadius = R, Depth = 2.4f, Ambient = 0.72f, Diffuse = 0.36f, Specular = 0.8f, Shininess = 36 });
            Sdf slot = delegate (float x, float y) { return Math.Min(Shapes.RoundRect(x, y, hx, hy, R * 0.6f, R * 0.15f, 2), Shapes.RoundRect(x, y, hx, hy, R * 0.15f, R * 0.6f, 2)); };
            c.FillShape(Rot(slot, hx, hy, 20), Flat(C3.Rgb(52, 56, 66)), 1);
            c.Save(file);
        }

        static void MapIcon(string file, int s)
        {
            var c = new Canvas(s, s);
            C3[] cols = { C3.Rgb(120, 206, 96), C3.Rgb(90, 176, 76), C3.Rgb(120, 206, 96) };
            for (int i = 0; i < 3; i++)
            {
                float x0 = s * (0.14f + i * 0.24f), x1 = x0 + s * 0.24f;
                float yt = i % 2 == 0 ? s * 0.28f : s * 0.22f, yb = i % 2 == 0 ? s * 0.84f : s * 0.78f;
                float yt2 = i % 2 == 0 ? s * 0.22f : s * 0.28f, yb2 = i % 2 == 0 ? s * 0.78f : s * 0.84f;
                Sdf panel = Poly(new float[] { x0, x1, x1, x0 }, new float[] { yt, yt2, yb2, yb }, 1);
                c.Shadow(panel, 0, 4, 4, 0.2f, Black);
                c.Shaded(panel, Flat(cols[i]), Toy(4, 0.25f));
            }
            for (int i = 0; i < 4; i++)
            {
                float px = s * (0.26f + i * 0.12f), py = s * (0.66f - i * 0.05f - (i % 2) * 0.03f);
                c.FillShape(delegate (float x, float y) { return Shapes.Circle(x, y, px, py, s * 0.022f); }, Flat(White), 0.95f);
            }
            float pinX = s * 0.68f, pinY = s * 0.3f;
            Sdf pin = U(delegate (float x, float y) { return Shapes.Circle(x, y, pinX, pinY, s * 0.1f); },
                        Poly(new float[] { pinX - s * 0.085f, pinX + s * 0.085f, pinX }, new float[] { pinY + s * 0.05f, pinY + s * 0.05f, pinY + s * 0.24f }, 1));
            c.Shadow(pin, 0, 4, 4, 0.3f, Black);
            c.Shaded(pin, VGrad(C3.Rgb(255, 96, 90), C3.Rgb(210, 30, 40), pinY - s * 0.1f, pinY + s * 0.2f), Toy(s * 0.05f, 0.5f));
            c.FillShape(delegate (float x, float y) { return Shapes.Circle(x, y, pinX, pinY, s * 0.035f); }, Flat(White), 1);
            c.Save(file);
        }

        static void Missions(string file, int s)
        {
            var c = new Canvas(s, s);
            Sdf board = delegate (float x, float y) { return Shapes.RoundRect(x, y, s * 0.5f, s * 0.56f, s * 0.3f, s * 0.36f, s * 0.06f); };
            Blob(c, board, VGrad(C3.Rgb(236, 168, 88), C3.Rgb(196, 120, 56), s * 0.2f, s * 0.92f), s * 0.04f, 6);
            Sdf paper = delegate (float x, float y) { return Shapes.RoundRect(x, y, s * 0.5f, s * 0.6f, s * 0.23f, s * 0.28f, s * 0.03f); };
            c.Shaded(paper, Flat(C3.Rgb(255, 252, 244)), Toy(3, 0.1f));
            Sdf clip = delegate (float x, float y) { return Shapes.RoundRect(x, y, s * 0.5f, s * 0.22f, s * 0.12f, s * 0.06f, s * 0.03f); };
            c.Shaded(clip, Flat(C3.Rgb(176, 182, 196)), new Shading { Bevel = 4, Depth = 2, Ambient = 0.7f, Diffuse = 0.4f, Specular = 0.6f, Shininess = 30 });
            for (int i = 0; i < 3; i++)
            {
                float yy = s * (0.44f + i * 0.13f);
                Sdf tick = delegate (float x, float y) { return Math.Min(Shapes.Capsule(x, y, s * 0.32f, yy, s * 0.36f, yy + s * 0.04f, s * 0.022f), Shapes.Capsule(x, y, s * 0.36f, yy + s * 0.04f, s * 0.43f, yy - s * 0.04f, s * 0.022f)); };
                c.FillShape(tick, Flat(C3.Rgb(70, 180, 60)), 1);
                Sdf line = delegate (float x, float y) { return Shapes.Capsule(x, y, s * 0.5f, yy, s * 0.66f, yy, s * 0.02f); };
                c.FillShape(line, Flat(C3.Rgb(200, 186, 160)), 1);
            }
            c.Save(file);
        }

        static void Gift(string file, int s)
        {
            var c = new Canvas(s, s);
            Sdf box = delegate (float x, float y) { return Shapes.RoundRect(x, y, s * 0.5f, s * 0.64f, s * 0.3f, s * 0.22f, s * 0.04f); };
            Sdf lid = delegate (float x, float y) { return Shapes.RoundRect(x, y, s * 0.5f, s * 0.4f, s * 0.35f, s * 0.08f, s * 0.04f); };
            Blob(c, box, VGrad(C3.Rgb(255, 120, 160), C3.Rgb(220, 60, 110), s * 0.42f, s * 0.86f), s * 0.05f, 6);
            Blob(c, lid, VGrad(C3.Rgb(255, 140, 176), C3.Rgb(236, 80, 128), s * 0.32f, s * 0.48f), s * 0.04f, 4);
            Sdf ribbonV = delegate (float x, float y) { return Shapes.RoundRect(x, y, s * 0.5f, s * 0.6f, s * 0.06f, s * 0.28f, s * 0.01f); };
            c.Shaded(ribbonV, VGrad(C3.Rgb(255, 236, 110), C3.Rgb(250, 190, 40), s * 0.3f, s * 0.86f), Toy(4, 0.45f));
            Sdf bowL = delegate (float x, float y) { return Shapes.Ellipse(x, y, s * 0.38f, s * 0.26f, s * 0.12f, s * 0.07f); };
            Sdf bowR = delegate (float x, float y) { return Shapes.Ellipse(x, y, s * 0.62f, s * 0.26f, s * 0.12f, s * 0.07f); };
            Sdf knot = delegate (float x, float y) { return Shapes.Circle(x, y, s * 0.5f, s * 0.29f, s * 0.05f); };
            c.Shaded(Rot(bowL, s * 0.38f, s * 0.26f, -20), Flat(C3.Rgb(255, 214, 60)), Toy(5, 0.45f));
            c.Shaded(Rot(bowR, s * 0.62f, s * 0.26f, 20), Flat(C3.Rgb(255, 214, 60)), Toy(5, 0.45f));
            c.Shaded(knot, Flat(C3.Rgb(250, 190, 40)), Toy(4, 0.45f));
            c.Save(file);
        }

        static void Undo(string file, int s)
        {
            var c = new Canvas(s, s);
            float cx = s * 0.54f, cy = s * 0.56f, R = s * 0.24f;
            Sdf ring = delegate (float x, float y)
            {
                float d = Math.Abs(Shapes.Circle(x, y, cx, cy, R)) - s * 0.075f;
                float a = (float)Math.Atan2(y - cy, x - cx);
                if (a < -1.9f || a > 2.6f) d = Math.Max(d, s * 0.03f);
                return d;
            };
            Sdf head = Poly(new float[] { s * 0.12f, s * 0.42f, s * 0.34f }, new float[] { s * 0.32f, s * 0.2f, s * 0.5f }, s * 0.03f);
            Sdf all = U(ring, head);
            c.Shadow(all, 0, 4, 5, 0.3f, Black);
            c.Shaded(all, VGrad(C3.Rgb(110, 190, 255), C3.Rgb(40, 120, 230), s * 0.2f, s * 0.86f), Toy(s * 0.05f, 0.5f));
            c.Save(file);
        }

        static void Bulb(string file, int s)
        {
            var c = new Canvas(s, s);
            Sdf glass = delegate (float x, float y) { return Shapes.Circle(x, y, s * 0.5f, s * 0.38f, s * 0.24f); };
            Sdf neck = Poly(new float[] { s * 0.38f, s * 0.62f, s * 0.58f, s * 0.42f }, new float[] { s * 0.52f, s * 0.52f, s * 0.66f, s * 0.66f }, s * 0.02f);
            Sdf bulb = U(glass, neck);
            c.Shadow(bulb, 0, 4, 6, 0.25f, Black);
            c.Shaded(bulb, VGrad(C3.Rgb(255, 246, 150), C3.Rgb(255, 204, 40), s * 0.14f, s * 0.66f), new Shading { Dome = true, DomeRadius = s * 0.22f, Depth = 1.6f, Ambient = 0.8f, Diffuse = 0.3f, Specular = 0.7f, Shininess = 30 });
            for (int i = 0; i < 3; i++)
            {
                float yy = s * (0.69f + i * 0.055f);
                Sdf band = delegate (float x, float y) { return Shapes.RoundRect(x, y, s * 0.5f, yy, s * (0.1f - i * 0.012f), s * 0.024f, s * 0.02f); };
                c.Shaded(band, Flat(C3.Rgb(170, 176, 190)), new Shading { Bevel = 3, Depth = 2, Ambient = 0.7f, Diffuse = 0.4f, Specular = 0.6f, Shininess = 30 });
            }
            c.Gloss(glass, delegate (float x, float y) { return Shapes.Ellipse(x, y, s * 0.42f, s * 0.28f, s * 0.05f, s * 0.08f); }, 0.7f);
            c.Save(file);
        }

        static void ExtraHole(string file, int s)
        {
            var c = new Canvas(s, s);
            Sdf block = delegate (float x, float y) { return Shapes.RoundRect(x, y, s * 0.46f, s * 0.56f, s * 0.3f, s * 0.28f, s * 0.07f); };
            c.Shadow(block, 0, 5, 6, 0.3f, Black);
            c.Shaded(Move(block, 0, s * 0.05f), Flat(C3.Rgb(176, 110, 52)), Toy(6, 0.1f));
            c.Shaded(block, delegate (float x, float y) { return Wood.Grain(x, y, C3.Rgb(244, 186, 112), C3.Rgb(206, 140, 72), 71, 0.5f); }, Toy(s * 0.05f, 0.3f));
            Sdf hole = delegate (float x, float y) { return Shapes.Circle(x, y, s * 0.46f, s * 0.56f, s * 0.12f); };
            c.Shaded(hole, Flat(C3.Rgb(40, 24, 14)), new Shading { Bevel = s * 0.05f, Depth = -2, Ambient = 0.8f, Diffuse = 0.3f, Specular = 0.05f });
            Sdf plus = U(delegate (float x, float y) { return Shapes.Capsule(x, y, s * 0.64f, s * 0.24f, s * 0.86f, s * 0.24f, s * 0.055f); },
                         delegate (float x, float y) { return Shapes.Capsule(x, y, s * 0.75f, s * 0.13f, s * 0.75f, s * 0.35f, s * 0.055f); });
            c.Shadow(plus, 0, 3, 4, 0.3f, Black);
            c.Shaded(plus, VGrad(C3.Rgb(130, 230, 80), C3.Rgb(50, 170, 40), s * 0.1f, s * 0.38f), Toy(s * 0.03f, 0.5f));
            c.Save(file);
        }

        static void Hammer(string file, int s)
        {
            var c = new Canvas(s, s);
            Sdf handle = delegate (float x, float y) { return Shapes.Capsule(x, y, s * 0.26f, s * 0.82f, s * 0.6f, s * 0.36f, s * 0.05f); };
            c.Shadow(handle, 0, 4, 5, 0.3f, Black);
            c.Shaded(handle, delegate (float x, float y) { return Wood.Grain(x + y, x - y, C3.Rgb(236, 166, 96), C3.Rgb(190, 120, 60), 81, 0.6f); }, Toy(s * 0.04f, 0.3f));
            Sdf head = Rot(delegate (float x, float y) { return Shapes.RoundRect(x, y, s * 0.62f, s * 0.32f, s * 0.2f, s * 0.1f, s * 0.04f); }, s * 0.62f, s * 0.32f, 38);
            c.Shadow(head, 0, 4, 5, 0.3f, Black);
            c.Shaded(head, VGrad(C3.Rgb(255, 100, 90), C3.Rgb(204, 36, 40), s * 0.18f, s * 0.46f), Toy(s * 0.05f, 0.5f));
            Sdf cap1 = Rot(delegate (float x, float y) { return Shapes.RoundRect(x, y, s * 0.44f, s * 0.32f, s * 0.03f, s * 0.11f, s * 0.02f); }, s * 0.62f, s * 0.32f, 38);
            Sdf cap2 = Rot(delegate (float x, float y) { return Shapes.RoundRect(x, y, s * 0.8f, s * 0.32f, s * 0.03f, s * 0.11f, s * 0.02f); }, s * 0.62f, s * 0.32f, 38);
            c.Shaded(U(cap1, cap2), Flat(C3.Rgb(190, 196, 210)), new Shading { Bevel = 4, Depth = 2, Ambient = 0.7f, Diffuse = 0.4f, Specular = 0.7f, Shininess = 30 });
            c.Save(file);
        }
    }
}
