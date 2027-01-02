// Screw Club - the home screen's 3D clubhouse island, built from rounded shapes in a toy style.
// Floating grass island, log cabin with tiled roof, chimney, door and windows, cone trees, log pile,
// a stump with a giant screw, mushrooms, flowers, a stone path, clouds and Maple the beaver.
// Parts tagged "upgrade:N" appear once clubhouse upgrade N is built, "before:N" disappear then.

using System;

namespace ScrewClub.Geo
{
    public static class ClubUpgrades
    {
        public static readonly string[] Names = { "Garden Fence", "Window Repair", "Lanterns", "Garden Bench", "Mailbox", "Flagpole", "Water Barrel", "Birdhouse" };
        public static readonly int[] Costs = { 100, 150, 200, 250, 300, 350, 450, 600 };
        public static int Count { get { return Names.Length; } }
    }

    public static class HomeScene
    {
        // the cabin's centre on the island
        public static readonly V3 Cabin = new V3(0.3f, 0, 1.1f);
        public static readonly V3 SmokePoint = new V3(1.55f, 4.45f, 0.8f);
        /// <summary>Box around everything the camera must show (island, cabin, trees), for fitting the view.</summary>
        public static readonly V3 BoundsMin = new V3(-5.4f, -4.4f, -4.6f), BoundsMax = new V3(5.4f, 4.6f, 4.4f);

        static SceneDesc S;
        static int Seg, Rings;

        static MatDesc M(string key, int r, int g, int b, float smooth) { return MatDesc.Get(key, Col.Rgb(r, g, b), smooth); }

        static MeshData Ball() { return MeshGen.Ellipsoid(1, 1, 1, Seg, Rings); }
        static string BallKey { get { return "ball_" + Seg; } }

        static Part AddBall(string name, Part parent, MatDesc mat, V3 pos, V3 scale)
        {
            return S.Add(name, parent, BallKey, Ball, mat, pos, V3.Zero, scale);
        }

        public static SceneDesc Build(int detail)
        {
            S = new SceneDesc();
            Seg = detail > 0 ? 14 : 10;
            Rings = detail > 0 ? 10 : 7;
            float cell = detail > 0 ? 0.12f : 0.22f;
            Part root = S.Pivot("Island", null, V3.Zero, V3.Zero);

            Island(root, cell);
            Cabin3D(root, detail);
            Trees(root);
            Props(root);
            Upgrades(root);
            Clouds();
            BeaverModel.Build(S, root, "Beaver", new V3(-1.4f, 0, -0.95f), 14, 0.95f, detail);
            return S;
        }

        // ------------------------------------------------------------------ island

        static void Island(Part root, float cell)
        {
            MatDesc grass = M("grass", 112, 198, 66, 0.22f);
            MatDesc grassDark = M("grass_dark", 92, 176, 54, 0.2f);
            MatDesc dirt = M("dirt", 148, 96, 58, 0.12f);
            MatDesc rock = M("rock", 150, 150, 162, 0.2f);

            Sdf2 shape = delegate (float x, float y)
            {
                float a = (float)Math.Atan2(y, x);
                float wob = 0.12f * (float)Math.Sin(a * 7 + 0.5f) + 0.08f * (float)Math.Sin(a * 13 + 1.7f);
                return Sdf.Ellipse(x, y, 0, 0, 5.1f, 4.3f) - wob;
            };
            S.Add("GrassTop", root, "grass_top", delegate
            {
                return MeshGen.Slab(shape, -5.4f, -4.6f, 5.4f, 4.6f, cell, 0.45f, 0.32f, false, 0.2f, 0, Facing.Up);
            }, grass, new V3(0, -0.45f, 0), V3.Zero, V3.One);

            // bumpy grass rim, like the edge of a cake
            int bumps = 30;
            for (int i = 0; i < bumps; i++)
            {
                float a = i * 2 * (float)Math.PI / bumps + 0.05f;
                float rr = 1 + 0.03f * (float)Math.Sin(i * 2.3f);
                var pos = new V3(5.05f * rr * (float)Math.Cos(a), -0.32f, 4.25f * rr * (float)Math.Sin(a));
                float k = 0.36f + 0.06f * GMath.Hash(i, 3, 7);
                S.Add("GrassBump" + i, root, "bump", delegate { return MeshGen.Ellipsoid(1, 1, 1, 12, 8); }, grassDark, pos, V3.Zero, new V3(k * 1.2f, k * 0.85f, k * 1.2f));
            }

            S.Add("Dirt", root, "dirt", delegate
            {
                MeshData m = MeshGen.Lathe(new float[] { 4.95f, 4.7f, 4.05f, 3.25f, 2.35f, 1.4f, 0.55f, 0 },
                                           new float[] { -0.25f, -0.95f, -1.65f, -2.35f, -3.0f, -3.6f, -4.1f, -4.3f }, 40, false, 1);
                MeshGen.Lumpy(m, 0.22f, 0.9f, 5);
                return m;
            }, dirt, V3.Zero, V3.Zero, new V3(1, 1, 0.86f));

            for (int i = 0; i < 7; i++)
            {
                float a = 3.6f + i * 0.33f;
                float rr = 3.6f - (i % 3) * 0.7f;
                var pos = new V3(rr * (float)Math.Cos(a), -1.0f - (i % 3) * 0.85f, 0.86f * rr * (float)Math.Sin(a) - 0.25f);
                float k = 0.2f + 0.08f * GMath.Hash(i, 1, 9);
                S.Add("Rock" + i, root, "rock", delegate { MeshData m = MeshGen.Ellipsoid(1, 1, 1, 12, 8); MeshGen.Lumpy(m, 0.12f, 2.2f, 3); return m; },
                      rock, pos, new V3(i * 37, i * 53, 0), new V3(k * 1.3f, k, k));
            }
        }

        // ------------------------------------------------------------------ cabin

        static void Cabin3D(Part root, int detail)
        {
            MatDesc log = MatDesc.Get("log", Col.Rgb(176, 108, 60), 0.35f, 0, "wood_grain");
            MatDesc logEnd = MatDesc.Get("log_end", Col.White, 0.3f, 0, "log_end");
            MatDesc plank = MatDesc.Get("gable", Col.Rgb(196, 128, 72), 0.35f, 0, "wood_grain");
            MatDesc roof = M("roof", 220, 72, 54, 0.55f);
            MatDesc roof2 = M("roof2", 204, 60, 46, 0.55f);
            MatDesc cream = M("trim", 240, 214, 166, 0.45f);
            MatDesc door = MatDesc.Get("door", Col.Rgb(124, 68, 36), 0.45f, 0, "wood_grain");
            MatDesc gold = MatDesc.Get("gold", Col.Rgb(255, 196, 60), 0.85f, 0.8f, null);
            MatDesc stone = M("stone", 150, 150, 158, 0.25f);
            MatDesc stone2 = M("stone2", 128, 128, 138, 0.25f);
            MatDesc glass = MatDesc.Glow("window_glass", Col.Rgb(255, 206, 120), new Col(0.9f, 0.62f, 0.25f, 1));
            MatDesc glassDark = M("window_dark", 60, 52, 64, 0.8f);
            MatDesc boxWood = MatDesc.Get("flowerbox", Col.Rgb(150, 90, 50), 0.3f, 0, "wood_grain");
            int seg = detail > 0 ? 16 : 10;

            Part cab = S.Pivot("Cabin", root, Cabin, V3.Zero);
            float r = 0.17f, hx = 1.7f, hz = 1.3f;
            int rows = 6;
            float top = rows * 2 * r;
            // front and back walls: logs along x
            for (int i = 0; i < rows; i++)
            {
                float y = r + i * 2 * r;
                foreach (float side in new float[] { -1, 1 })
                {
                    string n = side < 0 ? "Front" : "Back";
                    // the top row is a little shorter so its ends stay under the roof
                    bool shortLog = i == rows - 1;
                    float ex = shortLog ? 1.72f : 1.95f;
                    if (shortLog)
                        S.Add("Log" + n + i, cab, "log_x_short", delegate { return MeshGen.Cylinder(r, -1.72f, 1.72f, seg, 0.03f); }, log,
                              new V3(0, y, hz * side), new V3(0, 0, 90), V3.One);
                    else
                        S.Add("Log" + n + i, cab, "log_x", delegate { return MeshGen.Cylinder(r, -1.95f, 1.95f, seg, 0.03f); }, log,
                              new V3(0, y, hz * side), new V3(0, 0, 90), V3.One);
                    if (side < 0)
                    {
                        S.Add("LogEndL" + i, cab, "log_end", LogEndDisc(r * 0.98f, seg), logEnd, new V3(-ex - 0.005f, y, hz * side), new V3(0, 0, 90), V3.One);
                        S.Add("LogEndR" + i, cab, "log_end", null, logEnd, new V3(ex + 0.005f, y, hz * side), new V3(0, 0, -90), V3.One);
                    }
                }
            }
            // side walls: logs along z, half a log higher (interlocking corners)
            for (int i = 0; i < rows - 1; i++) // one row fewer, so the roof clears them
            {
                float y = 2 * r + i * 2 * r;
                foreach (float side in new float[] { -1, 1 })
                {
                    S.Add("LogSide" + side + "_" + i, cab, "log_z", delegate { return MeshGen.Cylinder(r, -1.55f, 1.55f, seg, 0.03f); }, log,
                          new V3(hx * side, y, 0), new V3(90, 0, 0), V3.One);
                    S.Add("LogSideEnd" + side + "_" + i, cab, "log_end", null, logEnd, new V3(hx * side, y, -1.555f), new V3(-90, 0, 0), V3.One);
                }
            }
            // gables (triangles under the roof), front and back: the ridge runs front to back, so the
            // gable with the CLUB sign faces the camera like in the reference picture
            float apex = 1.4f, slope = apex / hx, lift = 0.2f;
            float ga = apex + lift - 0.1f, gw = ga / slope;
            Sdf2 tri = delegate (float x, float y)
            {
                // triangle with base from -gw..gw at y = 0 and apex at y = ga
                float d1 = -y;
                float d2 = (Math.Abs(x) * slope + y - ga) / (float)Math.Sqrt(slope * slope + 1);
                return Math.Max(d1, d2);
            };
            S.Add("GableFront", cab, "gable", delegate { return MeshGen.Slab(tri, -gw, 0, gw, ga, 0.1f, 0.2f, 0.05f, true, 0.6f, 0, Facing.TowardsCamera); },
                  plank, new V3(0, top, -hz + 0.1f), V3.Zero, V3.One);
            S.Add("GableBack", cab, "gable", null, plank, new V3(0, top, hz + 0.1f), V3.Zero, V3.One);

            // "CLUB" sign on the front gable
            S.Add("Sign", cab, "club_sign", delegate
            {
                MeshData m = MeshGen.RoundBox(1.5f, 0.14f, 0.56f, 0.06f, 0.03f);
                UV.Planar(m, new V3(1, 0, 0), new V3(0, 0, 1), -0.75f, -0.28f, 1.5f, 0.56f);
                return m;
            }, MatDesc.Get("club_sign", Col.White, 0.5f, 0, "club_sign"), new V3(0, top + 0.5f, -hz - 0.08f), new V3(-90, 0, 0), V3.One);

            // roof: rows of tiles on both slopes, ridge cap on top
            float eaveX = hx + 0.5f, ridgeY = top + apex + lift, eaveY = ridgeY - eaveX * slope;
            float slopeLen = (float)Math.Sqrt(eaveX * eaveX + (ridgeY - eaveY) * (ridgeY - eaveY));
            float ang = (float)(Math.Atan2(ridgeY - eaveY, eaveX) * 180 / Math.PI);
            float roofLen = 2 * hz + 1.0f;
            int tileRows = 5;
            foreach (float side in new float[] { -1, 1 })
            {
                for (int i = 0; i < tileRows; i++)
                {
                    float t = (i + 0.5f) / tileRows;
                    float x = side * eaveX * (1 - t), y = eaveY + (ridgeY - eaveY) * t;
                    float tilt = side < 0 ? ang + 4 : -ang - 4;
                    Part tile = S.Add("Roof" + side + "_" + i, cab, "roof_row", delegate
                    {
                        return MeshGen.RoundBox(slopeLen / tileRows + 0.16f, 0.16f, roofLen, 0.07f, 0.1f);
                    }, i % 2 == 0 ? roof : roof2, new V3(x, y + 0.06f * (1 - t), 0), new V3(0, 0, tilt), V3.One);
                    tile.Tag = "roof";
                }
            }
            S.Add("Ridge", cab, "ridge", delegate { return MeshGen.Cylinder(0.14f, -roofLen / 2 - 0.05f, roofLen / 2 + 0.05f, seg, 0.05f); }, roof2,
                  new V3(0, ridgeY + 0.06f, 0), new V3(90, 0, 0), V3.One);

            // chimney on the right of the back slope
            Part chim = S.Pivot("Chimney", cab, new V3(1.25f, 0, -0.3f), V3.Zero);
            chim.Tag = "chimney"; chim.Tappable = true;
            for (int i = 0; i < 6; i++)
            {
                float y = 2.35f + i * 0.33f;
                S.Add("ChimBlock" + i, chim, "chim_block", delegate { return MeshGen.RoundBox(0.7f, 0.3f, 0.7f, 0.06f, 0.035f); },
                      i % 2 == 0 ? stone : stone2, new V3(0.02f * (i % 2 == 0 ? 1 : -1), y, 0), new V3(0, i * 7, 0), V3.One);
            }
            S.Add("ChimCap", chim, "chim_cap", delegate { return MeshGen.RoundBox(0.86f, 0.16f, 0.86f, 0.05f, 0.035f); }, stone2,
                  new V3(0, 2.35f + 6 * 0.33f - 0.05f, 0), V3.Zero, V3.One);

            // door (hinged on its left edge), arched frame and step
            float dz = -hz - r - 0.03f;
            Sdf2 arch = delegate (float x, float y)
            {
                float rect = Sdf.RoundRect(x, y, 0, 0.55f, 0.4f, 0.55f, 0.02f);
                float cap = Sdf.Circle(x, y, 0, 1.1f, 0.4f);
                return Math.Min(rect, cap);
            };
            Sdf2 frame = delegate (float x, float y)
            {
                float outer = Math.Min(Sdf.RoundRect(x, y, 0, 0.58f, 0.52f, 0.58f, 0.02f), Sdf.Circle(x, y, 0, 1.16f, 0.52f));
                return Math.Max(outer, -arch(x, y));
            };
            S.Add("DoorFrame", cab, "door_frame", delegate { return MeshGen.Slab(frame, -0.6f, 0, 0.6f, 1.75f, 0.045f, 0.1f, 0.04f, false, 1, 0, Facing.TowardsCamera); },
                  cream, new V3(0, 0, dz), V3.Zero, V3.One);
            Part hinge = S.Pivot("Door", cab, new V3(-0.4f, 0, dz + 0.02f), V3.Zero);
            hinge.Tag = "door"; hinge.Tappable = true;
            S.Add("DoorLeaf", hinge, "door_leaf", delegate { return MeshGen.Slab(arch, -0.45f, 0, 0.45f, 1.55f, 0.05f, 0.08f, 0.03f, true, 0.8f, 90, Facing.TowardsCamera); },
                  door, new V3(0.4f, 0, 0), V3.Zero, V3.One);
            AddBall("DoorKnob", hinge, gold, new V3(0.68f, 0.62f, -0.11f), new V3(0.06f, 0.06f, 0.06f));
            S.Add("Step", cab, "step", delegate { return MeshGen.RoundBox(1.2f, 0.12f, 0.5f, 0.05f, 0.04f); }, cream, new V3(0, 0.06f, dz - 0.25f), V3.Zero, V3.One);

            // windows with glowing glass and flower boxes; the right one starts boarded up (repair upgrade)
            foreach (float side in new float[] { -1, 1 })
            {
                string n = side < 0 ? "L" : "R";
                float wx = side * 1.05f, wy = 1.18f;
                Part win = S.Pivot("Window" + n, cab, new V3(wx, wy, dz), V3.Zero);
                win.Tag = "window"; win.Tappable = true;
                S.Add("WinFrame" + n, win, "win_frame", delegate { return MeshGen.RoundBox(0.84f, 0.1f, 0.74f, 0.04f, 0.025f); }, cream,
                      V3.Zero, new V3(-90, 0, 0), V3.One);
                Part g = S.Add("WinGlass" + n, win, "win_glass", delegate { return MeshGen.Quad(0.66f, 0.56f); }, glass, new V3(0, 0, -0.056f), V3.Zero, V3.One);
                g.Tag = side > 0 ? "glass;upgrade:2" : "glass";
                Part gd = S.Add("WinDark" + n, win, "win_glass", null, glassDark, new V3(0, 0, -0.056f), V3.Zero, V3.One);
                gd.Tag = side > 0 ? "before:2" : "never";
                Part mv = S.Add("WinBarV" + n, win, "win_bar_v", delegate { return MeshGen.Box(0.05f, 0.56f, 0.04f, 1); }, cream, new V3(0, 0, -0.075f), V3.Zero, V3.One);
                Part mh = S.Add("WinBarH" + n, win, "win_bar_h", delegate { return MeshGen.Box(0.66f, 0.05f, 0.04f, 1); }, cream, new V3(0, 0, -0.075f), V3.Zero, V3.One);
                Part box = S.Add("FlowerBox" + n, win, "flower_box", delegate { return MeshGen.RoundBox(0.9f, 0.18f, 0.24f, 0.05f, 0.03f); }, boxWood,
                                 new V3(0, -0.46f, -0.14f), V3.Zero, V3.One);
                string[] cols = { "flower_pink", "flower_yellow", "flower_red", "flower_purple", "flower_pink" };
                for (int i = 0; i < 5; i++)
                {
                    Part f = AddBall("Flower" + n + i, win, Flower(cols[i]), new V3(-0.32f + i * 0.16f, -0.33f, -0.16f), new V3(0.085f, 0.085f, 0.085f));
                    if (side > 0) f.Tag = "upgrade:2";
                }
                if (side > 0)
                {
                    box.Tag = "upgrade:2";
                    mv.Tag = "upgrade:2"; mh.Tag = "upgrade:2";
                    MatDesc board = MatDesc.Get("board_plank", Col.Rgb(196, 150, 96), 0.3f, 0, "wood_grain");
                    Part b1 = S.Add("Boarded1", win, "boarded", delegate { return MeshGen.RoundBox(0.95f, 0.06f, 0.16f, 0.03f, 0.02f); }, board,
                                    new V3(0, 0, -0.1f), new V3(-90, 0, 24), V3.One);
                    Part b2 = S.Add("Boarded2", win, "boarded", null, board, new V3(0, 0, -0.13f), new V3(-90, 0, -24), V3.One);
                    b1.Tag = "before:2"; b2.Tag = "before:2";
                }
            }
        }

        static Func<MeshData> LogEndDisc(float r, int seg)
        {
            return delegate { return MeshGen.Lathe(new float[] { 0, r, r, 0 }, new float[] { 0, 0, 0.02f, 0.02f }, seg, true, r); };
        }

        static MatDesc Flower(string key)
        {
            switch (key)
            {
                case "flower_yellow": return M(key, 255, 214, 64, 0.5f);
                case "flower_red": return M(key, 236, 70, 70, 0.5f);
                case "flower_purple": return M(key, 176, 110, 226, 0.5f);
                case "flower_white": return M(key, 250, 250, 246, 0.5f);
                default: return M("flower_pink", 255, 128, 170, 0.5f);
            }
        }

        // ------------------------------------------------------------------ trees

        static void Trees(Part root)
        {
            float[,] spots =
            {
                { -3.7f, 1.7f, 1.15f }, { -2.5f, 3.0f, 1.3f }, { 3.7f, 1.5f, 1.2f }, { 2.7f, 3.1f, 1.35f },
                { -4.4f, -0.4f, 0.9f }, { 4.4f, -0.2f, 0.95f }, { -1.0f, 3.6f, 1.15f }, { 1.4f, 3.75f, 1.2f }, { 0.1f, 3.9f, 1.0f }
            };
            for (int i = 0; i < spots.GetLength(0); i++)
                Tree("Tree" + i, root, new V3(spots[i, 0], 0, spots[i, 1]), spots[i, 2], i);
        }

        static void Tree(string name, Part root, V3 pos, float scale, int variant)
        {
            MatDesc trunk = M("trunk", 120, 76, 44, 0.25f);
            MatDesc[] greens = { M("leaf1", 70, 168, 70, 0.35f), M("leaf2", 86, 184, 78, 0.35f), M("leaf3", 104, 200, 88, 0.35f) };
            Part p = S.Pivot(name, root, pos, new V3(0, variant * 40, 0));
            p.Scale = new V3(scale, scale, scale);
            p.Tag = "tree"; p.Tappable = true;
            S.Add(name + "/Trunk", p, "trunk", delegate { return MeshGen.Cylinder(0.17f, 0, 0.75f, 10, 0.03f); }, trunk, V3.Zero, V3.Zero, V3.One);
            S.Add(name + "/Tier1", p, "tier1", delegate { return MeshGen.Cone(1.15f, 0.5f, 2.1f, 20); }, greens[variant % 3], V3.Zero, V3.Zero, V3.One);
            S.Add(name + "/Tier2", p, "tier2", delegate { return MeshGen.Cone(0.92f, 1.3f, 2.75f, 20); }, greens[(variant + 1) % 3], V3.Zero, V3.Zero, V3.One);
            S.Add(name + "/Tier3", p, "tier3", delegate { return MeshGen.Cone(0.66f, 2.1f, 3.35f, 18); }, greens[(variant + 2) % 3], V3.Zero, V3.Zero, V3.One);
        }

        // ------------------------------------------------------------------ props

        static void Props(Part root)
        {
            MatDesc log = MatDesc.Get("log", Col.Rgb(176, 108, 60), 0.35f, 0, "wood_grain");
            MatDesc logEnd = MatDesc.Get("log_end", Col.White, 0.3f, 0, "log_end");
            MatDesc metal = PieceLooks.Screw;
            MatDesc stem = M("mush_stem", 246, 236, 214, 0.4f);
            MatDesc cap = M("mush_cap", 232, 62, 58, 0.6f);
            MatDesc dot = M("white_gloss", 252, 252, 250, 0.8f);
            MatDesc pathStone = M("path_stone", 240, 222, 178, 0.3f);
            MatDesc bush = M("bush", 80, 172, 70, 0.3f);

            // log pile (ends towards the camera)
            Part pile = S.Pivot("LogPile", root, new V3(-3.1f, 0, -0.9f), new V3(0, 18, 0));
            pile.Tag = "logs"; pile.Tappable = true;
            float lr = 0.22f;
            float[,] lp = { { -0.46f, 0 }, { 0, 0 }, { 0.46f, 0 }, { -0.23f, 1 }, { 0.23f, 1 }, { 0, 2 } };
            for (int i = 0; i < 6; i++)
            {
                var pos = new V3(lp[i, 0], lr + lp[i, 1] * lr * 1.75f, 0);
                S.Add("PileLog" + i, pile, "pile_log", delegate { return MeshGen.Cylinder(lr, -0.6f, 0.6f, 14, 0.03f); }, log, pos, new V3(90, 0, 0), V3.One);
                S.Add("PileEnd" + i, pile, "pile_end", LogEndDisc(lr * 0.98f, 14), logEnd, pos + new V3(0, 0, -0.605f), new V3(-90, 0, 0), V3.One);
            }

            // stump with a giant screw
            Part stump = S.Pivot("Stump", root, new V3(2.35f, 0, -1.05f), V3.Zero);
            stump.Tag = "stump"; stump.Tappable = true;
            S.Add("StumpWood", stump, "stump", delegate { return MeshGen.Cylinder(0.52f, 0, 0.55f, 18, 0.04f); }, log, V3.Zero, V3.Zero, V3.One);
            S.Add("StumpTop", stump, "stump_top", LogEndDisc(0.5f, 18), logEnd, new V3(0, 0.55f, 0), V3.Zero, V3.One);
            Part giant = S.Add("GiantScrew", stump, "giant_screw", delegate { return PieceMeshes.Screw(28, true); }, metal,
                               new V3(0.05f, 0.95f, 0), new V3(0, 0, 9), new V3(1.7f, 1.7f, 1.7f));
            giant.Tag = "giantscrew";

            // mushrooms
            float[,] mp = { { 3.2f, -0.45f, 1 }, { 3.55f, -0.1f, 0.7f }, { 2.95f, 0.05f, 0.55f } };
            for (int i = 0; i < 3; i++)
            {
                float k = mp[i, 2];
                Part mu = S.Pivot("Mushroom" + i, root, new V3(mp[i, 0], 0, mp[i, 1]), new V3(0, i * 50, 0));
                mu.Scale = new V3(k, k, k);
                mu.Tag = "mushroom"; mu.Tappable = true;
                S.Add("MushStem" + i, mu, "mush_stem", delegate { return MeshGen.Cylinder(0.11f, 0, 0.32f, 12, 0.03f); }, stem, V3.Zero, V3.Zero, V3.One);
                S.Add("MushCap" + i, mu, "mush_cap", delegate
                {
                    return MeshGen.Lathe(new float[] { 0, 0.26f, 0.3f, 0.27f, 0.17f, 0 }, new float[] { 0.3f, 0.3f, 0.36f, 0.46f, 0.55f, 0.57f }, 18, false, 1);
                }, cap, V3.Zero, V3.Zero, V3.One);
                for (int d = 0; d < 4; d++)
                {
                    float a = d * 1.6f + i;
                    AddBall("MushDot" + i + "_" + d, mu, dot, new V3(0.17f * (float)Math.Cos(a), 0.47f + 0.04f * (d % 2), 0.17f * (float)Math.Sin(a)), new V3(0.045f, 0.03f, 0.045f));
                }
            }

            // bushes beside the cabin
            float[,] bp = { { 2.5f, 0.35f }, { -2.2f, 0.25f }, { 3.3f, 0.6f } };
            for (int i = 0; i < 3; i++)
            {
                Part b = S.Pivot("Bush" + i, root, new V3(bp[i, 0], 0, bp[i, 1]), V3.Zero);
                for (int j = 0; j < 4; j++)
                {
                    float a = j * 1.7f + i;
                    AddBall("BushBall" + i + "_" + j, b, bush, new V3(0.28f * (float)Math.Cos(a), 0.28f + 0.1f * (j % 2), 0.22f * (float)Math.Sin(a)), new V3(0.38f, 0.34f, 0.36f));
                }
            }

            // stone path from the door towards the front
            for (int i = 0; i < 7; i++)
            {
                float t = i / 6f;
                var pos = new V3(0.3f + 0.25f * (float)Math.Sin(t * 3.2f), 0.01f, -0.75f - t * 3.1f);
                float k = 0.34f + 0.05f * (i % 2);
                AddBall("PathStone" + i, root, pathStone, pos, new V3(k * 1.3f, 0.06f, k));
            }

            // flowers in the grass
            string[] fc = { "flower_pink", "flower_yellow", "flower_white", "flower_purple", "flower_red", "flower_yellow", "flower_pink", "flower_white", "flower_purple" };
            float[,] fp = { { -2.6f, -1.9f }, { -0.7f, -2.6f }, { 1.4f, -2.9f }, { 3.9f, -1.7f }, { -4.0f, -1.9f }, { 1.9f, -0.1f }, { -1.9f, -3.1f }, { 2.9f, -3.0f }, { -3.3f, 0.6f } };
            MatDesc green = M("leaf2", 86, 184, 78, 0.35f);
            for (int i = 0; i < fc.Length; i++)
            {
                var pos = new V3(fp[i, 0], 0, fp[i, 1]);
                AddBall("FlowerStem" + i, root, green, pos + new V3(0, 0.06f, 0), new V3(0.05f, 0.08f, 0.05f));
                AddBall("FlowerHead" + i, root, Flower(fc[i]), pos + new V3(0, 0.16f, 0), new V3(0.09f, 0.07f, 0.09f));
            }
        }

        // ------------------------------------------------------------------ clubhouse upgrades (bought with logs)

        static void Upgrades(Part root)
        {
            MatDesc fenceWood = MatDesc.Get("fence", Col.Rgb(226, 184, 126), 0.35f, 0, "wood_grain");
            MatDesc dark = M("lantern_post", 64, 54, 50, 0.5f);
            MatDesc lampGlass = MatDesc.Glow("lantern_glass", Col.Rgb(255, 222, 140), new Col(1f, 0.7f, 0.3f, 1));
            MatDesc benchWood = MatDesc.Get("bench", Col.Rgb(178, 112, 62), 0.4f, 0, "wood_grain");
            MatDesc red = M("mailbox_red", 226, 58, 52, 0.6f);
            MatDesc flag = M("mailbox_flag", 255, 206, 60, 0.6f);

            // 1: fence on both sides of the front, leaving the path open
            Part fence = S.Pivot("Fence", root, V3.Zero, V3.Zero);
            fence.Tag = "upgrade:1";
            int post = 0;
            foreach (float[] arc in new float[][] { new float[] { 192, 252 }, new float[] { 288, 348 } })
            {
                V3 prev = V3.Zero;
                int steps = 6;
                for (int i = 0; i <= steps; i++)
                {
                    float a = (arc[0] + (arc[1] - arc[0]) * i / steps) * (float)Math.PI / 180;
                    var p = new V3(4.5f * (float)Math.Cos(a), 0, 3.75f * (float)Math.Sin(a));
                    S.Add("FencePost" + post, fence, "fence_post", delegate { return MeshGen.RoundBox(0.16f, 0.75f, 0.16f, 0.05f, 0.025f); }, fenceWood,
                          p + new V3(0, 0.375f, 0), V3.Zero, V3.One);
                    if (i > 0)
                    {
                        V3 mid = (prev + p) * 0.5f;
                        V3 d = p - prev;
                        float len = d.Length;
                        float yaw = -(float)(Math.Atan2(d.Z, d.X) * 180 / Math.PI);
                        foreach (float h in new float[] { 0.28f, 0.55f })
                            S.Add("FenceRail" + post + "_" + h, fence, "fence_rail", delegate { MeshData c = MeshGen.Cylinder(0.04f, -0.5f, 0.5f, 8, 0.01f); var m = new MeshData(); m.Append(c, Mat.RotZ(90)); return m; }, fenceWood,
                                  mid + new V3(0, h, 0), new V3(0, yaw, 0), new V3(len + 0.1f, 1, 1));
                    }
                    prev = p;
                    post++;
                }
            }

            // 3: two lanterns beside the path
            foreach (float x in new float[] { -0.75f, 1.45f })
            {
                Part lp = S.Pivot("Lantern" + x, root, new V3(x, 0, -2.35f), V3.Zero);
                lp.Tag = "upgrade:3"; lp.Tappable = true;
                S.Add("LanternPost" + x, lp, "lantern_post", delegate { return MeshGen.Cylinder(0.055f, 0, 1.05f, 10, 0.02f); }, dark, V3.Zero, V3.Zero, V3.One);
                S.Add("LanternCage" + x, lp, "lantern_cage", delegate { return MeshGen.RoundBox(0.3f, 0.36f, 0.3f, 0.05f, 0.025f); }, dark,
                      new V3(0, 1.2f, 0), V3.Zero, V3.One);
                Part g = AddBall("LanternGlass" + x, lp, lampGlass, new V3(0, 1.2f, 0), new V3(0.15f, 0.16f, 0.15f));
                g.Tag = "lamp";
                S.Add("LanternRoof" + x, lp, "lantern_roof", delegate { return MeshGen.Cone(0.24f, 0, 0.18f, 12); }, dark, new V3(0, 1.38f, 0), V3.Zero, V3.One);
            }

            // 4: garden bench
            Part bench = S.Pivot("Bench", root, new V3(-2.65f, 0, -2.35f), new V3(0, 22, 0));
            bench.Tag = "upgrade:4"; bench.Tappable = true;
            S.Add("BenchSeat", bench, "bench_seat", delegate { return MeshGen.RoundBox(1.3f, 0.1f, 0.42f, 0.04f, 0.025f); }, benchWood, new V3(0, 0.42f, 0), V3.Zero, V3.One);
            S.Add("BenchBack", bench, "bench_back", delegate { return MeshGen.RoundBox(1.3f, 0.36f, 0.08f, 0.04f, 0.025f); }, benchWood, new V3(0, 0.72f, 0.2f), new V3(-8, 0, 0), V3.One);
            foreach (float x in new float[] { -0.55f, 0.55f })
                S.Add("BenchLeg" + x, bench, "bench_leg", delegate { return MeshGen.RoundBox(0.1f, 0.42f, 0.36f, 0.03f, 0.02f); }, benchWood, new V3(x, 0.2f, 0), V3.Zero, V3.One);

            // 5: mailbox
            Part mail = S.Pivot("Mailbox", root, new V3(2.75f, 0, -2.6f), new V3(0, -20, 0));
            mail.Tag = "upgrade:5"; mail.Tappable = true;
            S.Add("MailPost", mail, "mail_post", delegate { return MeshGen.RoundBox(0.12f, 0.8f, 0.12f, 0.03f, 0.02f); }, benchWood, new V3(0, 0.4f, 0), V3.Zero, V3.One);
            S.Add("MailBox", mail, "mail_box", delegate { return MeshGen.RoundBox(0.34f, 0.32f, 0.56f, 0.12f, 0.03f); }, red, new V3(0, 0.94f, 0), V3.Zero, V3.One);
            Part fl = S.Add("MailFlag", mail, "mail_flag", delegate { return MeshGen.RoundBox(0.04f, 0.28f, 0.12f, 0.015f, 0.01f); }, flag, new V3(0.2f, 1.08f, 0.12f), V3.Zero, V3.One);
            fl.Tag = "mailflag";

            // 6: flagpole with the club's flag (Phase 3)
            MatDesc pole = M("flag_pole", 210, 214, 222, 0.75f);
            MatDesc cloth = M("club_flag", 52, 150, 96, 0.35f);
            MatDesc ball = M("flag_ball", 255, 198, 44, 0.8f);
            Part fp = S.Pivot("Flagpole", root, new V3(3.45f, 0, -1.1f), new V3(0, -25, 0));
            fp.Tag = "upgrade:6"; fp.Tappable = true;
            S.Add("FlagBase", fp, "flag_base", delegate { return MeshGen.Cylinder(0.16f, 0, 0.12f, 14, 0.03f); }, dark, V3.Zero, V3.Zero, V3.One);
            S.Add("FlagPole", fp, "flag_pole", delegate { return MeshGen.Cylinder(0.04f, 0, 2.2f, 10, 0.01f); }, pole, V3.Zero, V3.Zero, V3.One);
            AddBall("FlagTop", fp, ball, new V3(0, 2.24f, 0), new V3(0.07f, 0.07f, 0.07f));
            S.Add("FlagCloth", fp, "flag_cloth", delegate { return MeshGen.RoundBox(0.62f, 0.4f, 0.03f, 0.012f, 0.008f); }, cloth, new V3(0.34f, 1.92f, 0), V3.Zero, V3.One);

            // 7: water barrel beside the cabin
            MatDesc barrel = MatDesc.Get("barrel", Col.Rgb(168, 104, 58), 0.4f, 0, "wood_grain");
            MatDesc water = M("barrel_water", 96, 170, 220, 0.9f);
            Part wb = S.Pivot("WaterBarrel", root, new V3(-1.95f, 0, -0.8f), V3.Zero);
            wb.Tag = "upgrade:7"; wb.Tappable = true;
            S.Add("Barrel", wb, "barrel_body", delegate { return MeshGen.Cylinder(0.32f, 0, 0.72f, 18, 0.04f); }, barrel, V3.Zero, V3.Zero, V3.One);
            foreach (float h in new float[] { 0.14f, 0.58f })
                S.Add("BarrelHoop" + h, wb, "barrel_hoop", delegate { return MeshGen.Cylinder(0.335f, -0.03f, 0.03f, 18, 0.01f); }, dark, new V3(0, h, 0), V3.Zero, V3.One);
            S.Add("BarrelWater", wb, "barrel_water", delegate { return MeshGen.Cylinder(0.27f, 0, 0.02f, 18, 0); }, water, new V3(0, 0.69f, 0), V3.Zero, V3.One);

            // 8: birdhouse on a post
            MatDesc bird = M("birdhouse", 236, 214, 170, 0.4f);
            MatDesc birdRoof = M("birdhouse_roof", 196, 70, 52, 0.5f);
            Part bh = S.Pivot("Birdhouse", root, new V3(-3.75f, 0, -1.25f), new V3(0, 30, 0));
            bh.Tag = "upgrade:8"; bh.Tappable = true;
            S.Add("BirdPost", bh, "bird_post", delegate { return MeshGen.RoundBox(0.1f, 1.3f, 0.1f, 0.03f, 0.02f); }, benchWood, new V3(0, 0.65f, 0), V3.Zero, V3.One);
            S.Add("BirdBox", bh, "bird_box", delegate { return MeshGen.RoundBox(0.34f, 0.36f, 0.32f, 0.04f, 0.02f); }, bird, new V3(0, 1.48f, 0), V3.Zero, V3.One);
            S.Add("BirdRoof", bh, "bird_roof", delegate { return MeshGen.Cone(0.3f, 0, 0.22f, 4); }, birdRoof, new V3(0, 1.66f, 0), new V3(0, 45, 0), V3.One);
            AddBall("BirdHole", bh, dark, new V3(0, 1.5f, -0.165f), new V3(0.06f, 0.06f, 0.02f));
        }

        // ------------------------------------------------------------------ clouds (they drift slowly)

        static void Clouds()
        {
            MatDesc cloud = MatDesc.Glow("cloud", Col.Rgb(255, 255, 255), new Col(0.42f, 0.45f, 0.5f, 1));
            float[,] cp =
            {
                { -7.5f, 3.6f, 9f, 1.4f }, { 7.0f, 2.4f, 10f, 1.6f }, { 1.0f, 5.6f, 13f, 1.2f },
                { -6.6f, -4.6f, -0.5f, 1.5f }, { 6.6f, -3.8f, 0.5f, 1.4f }, { 0.8f, -6.4f, 1.5f, 1.6f }
            };
            for (int i = 0; i < cp.GetLength(0); i++)
            {
                Part c = S.Pivot("Cloud" + i, null, new V3(cp[i, 0], cp[i, 1], cp[i, 2]), V3.Zero);
                float k = cp[i, 3];
                c.Scale = new V3(k, k, k);
                c.Tag = "cloud";
                for (int j = 0; j < 5; j++)
                {
                    float x = -1.1f + j * 0.55f;
                    float rr = 0.55f + 0.32f * (float)Math.Sin(j * 1.3f + 0.6f) * (j == 0 || j == 4 ? 0.3f : 1);
                    Part b = AddBall("CloudBall" + i + "_" + j, c, cloud, new V3(x, rr * 0.45f, 0.05f * j), new V3(rr * 1.1f, rr, rr * 0.8f));
                    b.CastShadow = false;
                }
            }
        }
    }
}
