// Screw Club - Maple the beaver, built from rounded 3D parts in a toy style.
// The parts have pivots named for animation (see BeaverRig.cs): Body, Head, EyeL/EyeR, ArmL/ArmR, Tail.
// Feet stand on y = 0, the beaver faces the camera (-z). About 2 units tall with the hard hat.

namespace ScrewClub.Geo
{
    public static class BeaverModel
    {
        static readonly Col Fur = Col.Rgb(158, 92, 48);
        static readonly Col FurDark = Col.Rgb(112, 64, 34);
        static readonly Col CreamC = Col.Rgb(244, 218, 176);
        static readonly Col HatC = Col.Rgb(255, 198, 44);

        public static Part Build(SceneDesc s, Part parent, string prefix, V3 pos, float yaw, float scale, int detail)
        {
            int seg = detail > 0 ? 16 : 10, rings = detail > 0 ? 12 : 8;
            MatDesc fur = MatDesc.Get("beaver_fur", Fur, 0.35f);
            MatDesc dark = MatDesc.Get("beaver_dark", FurDark, 0.3f);
            MatDesc cream = MatDesc.Get("beaver_cream", CreamC, 0.35f);
            MatDesc white = MatDesc.Get("white_gloss", Col.Rgb(252, 252, 250), 0.8f);
            MatDesc black = MatDesc.Get("black_gloss", Col.Rgb(26, 20, 18), 0.9f);
            MatDesc pink = MatDesc.Get("beaver_pink", Col.Rgb(246, 150, 150), 0.4f);
            MatDesc nose = MatDesc.Get("beaver_nose", Col.Rgb(52, 30, 24), 0.85f);
            MatDesc hat = MatDesc.Get("hat_yellow", HatC, 0.75f);
            MatDesc hatDark = MatDesc.Get("hat_yellow_dark", Col.Rgb(236, 160, 24), 0.7f);

            System.Func<MeshData> ball = delegate { return MeshGen.Ellipsoid(1, 1, 1, seg, rings); };
            string bk = "ball_" + seg;

            Part root = s.Pivot(prefix, parent, pos, new V3(0, yaw, 0));
            root.Scale = new V3(scale, scale, scale);
            root.Tag = "beaver";
            root.Tappable = true;

            s.Add(prefix + "/FootL", root, bk, ball, dark, new V3(-0.26f, 0.08f, -0.12f), V3.Zero, new V3(0.22f, 0.1f, 0.3f));
            s.Add(prefix + "/FootR", root, bk, ball, dark, new V3(0.26f, 0.08f, -0.12f), V3.Zero, new V3(0.22f, 0.1f, 0.3f));

            Part body = s.Pivot(prefix + "/Body", root, new V3(0, 0.05f, 0), V3.Zero);
            s.Add(prefix + "/Torso", body, bk, ball, fur, new V3(0, 0.66f, 0), V3.Zero, new V3(0.56f, 0.62f, 0.48f));
            s.Add(prefix + "/Belly", body, bk, ball, cream, new V3(0, 0.6f, -0.3f), V3.Zero, new V3(0.4f, 0.46f, 0.22f));

            Part tail = s.Pivot(prefix + "/Tail", body, new V3(0, 0.3f, 0.36f), V3.Zero);
            s.Add(prefix + "/TailMesh", tail, bk, ball, dark, new V3(0, -0.06f, 0.42f), new V3(-28, 0, 0), new V3(0.34f, 0.08f, 0.52f));

            Part head = s.Pivot(prefix + "/Head", body, new V3(0, 1.18f, 0), V3.Zero);
            s.Add(prefix + "/Skull", head, bk, ball, fur, new V3(0, 0.3f, 0), V3.Zero, new V3(0.52f, 0.47f, 0.47f));
            s.Add(prefix + "/EarL", head, bk, ball, fur, new V3(-0.38f, 0.62f, 0.02f), V3.Zero, new V3(0.12f, 0.12f, 0.07f));
            s.Add(prefix + "/EarR", head, bk, ball, fur, new V3(0.38f, 0.62f, 0.02f), V3.Zero, new V3(0.12f, 0.12f, 0.07f));
            s.Add(prefix + "/Muzzle", head, bk, ball, cream, new V3(0, 0.13f, -0.36f), V3.Zero, new V3(0.29f, 0.21f, 0.19f));
            s.Add(prefix + "/Nose", head, bk, ball, nose, new V3(0, 0.25f, -0.53f), V3.Zero, new V3(0.11f, 0.075f, 0.07f));
            s.Add(prefix + "/ToothL", head, "tooth", delegate { return MeshGen.RoundBox(0.075f, 0.14f, 0.05f, 0.02f, 0.012f); }, white,
                  new V3(-0.042f, -0.03f, -0.5f), V3.Zero, V3.One);
            s.Add(prefix + "/ToothR", head, "tooth", null, white, new V3(0.042f, -0.03f, -0.5f), V3.Zero, V3.One);
            s.Add(prefix + "/CheekL", head, bk, ball, pink, new V3(-0.31f, 0.12f, -0.33f), V3.Zero, new V3(0.1f, 0.07f, 0.05f));
            s.Add(prefix + "/CheekR", head, bk, ball, pink, new V3(0.31f, 0.12f, -0.33f), V3.Zero, new V3(0.1f, 0.07f, 0.05f));
            foreach (float side in new float[] { -1, 1 })
            {
                string n = side < 0 ? "L" : "R";
                Part eye = s.Pivot(prefix + "/Eye" + n, head, new V3(0.17f * side, 0.38f, -0.37f), V3.Zero);
                s.Add(prefix + "/EyeWhite" + n, eye, bk, ball, white, V3.Zero, V3.Zero, new V3(0.12f, 0.14f, 0.08f));
                s.Add(prefix + "/Pupil" + n, eye, bk, ball, black, new V3(0.005f * side, -0.01f, -0.055f), V3.Zero, new V3(0.072f, 0.085f, 0.04f));
                s.Add(prefix + "/Shine" + n, eye, bk, ball, white, new V3(-0.02f + 0.004f * side, 0.03f, -0.09f), V3.Zero, new V3(0.024f, 0.024f, 0.012f));
            }

            Part hatP = s.Pivot(prefix + "/Hat", head, new V3(0, 0.6f, 0.02f), new V3(-6, 0, 0));
            s.Add(prefix + "/HatDome", hatP, "hat_dome", delegate
            {
                return MeshGen.Lathe(new float[] { 0.5f, 0.5f, 0.47f, 0.38f, 0.22f, 0 },
                                     new float[] { 0, 0.06f, 0.2f, 0.32f, 0.4f, 0.42f }, seg + 4, false, 1);
            }, hat, V3.Zero, V3.Zero, V3.One);
            s.Add(prefix + "/HatBrim", hatP, "hat_brim", delegate { return MeshGen.Cylinder(0.64f, -0.02f, 0.04f, seg + 4, 0.03f); },
                  hat, new V3(0, 0, -0.04f), V3.Zero, new V3(1, 1, 0.96f));
            s.Add(prefix + "/HatRidge", hatP, bk, ball, hatDark, new V3(0, 0.33f, 0), V3.Zero, new V3(0.08f, 0.1f, 0.42f));

            foreach (float side in new float[] { -1, 1 })
            {
                string n = side < 0 ? "L" : "R";
                Part arm = s.Pivot(prefix + "/Arm" + n, body, new V3(0.47f * side, 0.98f, -0.04f), new V3(0, 0, 18 * side));
                s.Add(prefix + "/Upper" + n, arm, bk, ball, fur, new V3(0, -0.26f, 0), V3.Zero, new V3(0.15f, 0.33f, 0.15f));
                s.Add(prefix + "/Hand" + n, arm, bk, ball, dark, new V3(0, -0.56f, -0.02f), V3.Zero, new V3(0.15f, 0.14f, 0.15f));
            }
            return root;
        }
    }
}
