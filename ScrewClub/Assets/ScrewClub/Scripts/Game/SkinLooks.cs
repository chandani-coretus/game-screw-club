// Screw Club - puts the chosen skins on the 3D pieces (Phase 3): screw heads, the board's frame wood, the board and Maple's
// hard hat. Skins only recolour shared materials, so every piece changes at once (board, clubhouse and Maple on the map).

using ScrewClub.Core;
using ScrewClub.Geo;
using ScrewClub.Services;

namespace ScrewClub.Game
{
    public static class SkinLooks
    {
        // Satin, not glossy: the screw head is a small dome, so most of it is seen at a grazing angle, where a smooth
        // surface mirrors the pale sky. At 0.6 the Golden skin rendered cream (Phase 3 test r28, tablet emulator).
        public const float ColouredScrewSmooth = 0.3f, ColouredScrewMetal = 0f;
        // The small dome is lit mostly by the blue sky light, which greys out warm colours: at satin alone the Golden
        // skin rendered khaki (about 155,136,78 for 252,204,64 on the realme, r29) and close to Brass. A faint glow
        // in the skin's own colour brings it back without the sky reflection that made it cream. The glow colour is
        // the skin colour squared (its strongest channel kept, the weak ones cut), which puts back the saturation the
        // sky light takes away; it shines through the screw texture, so the cross slot stays dark.
        public const float ColouredScrewGlow = 0.32f;

        public static void Apply(Wallet w)
        {
            if (w == null) return;
            SkinDef screw = w.EquippedSkin(SkinKind.Screw);
            Tint(PieceLooks.Screw.Key, screw, 1f);
            // Steel keeps the chrome look. The sky reflection saturates to white, so on a metal every skin colour (and
            // the dark cross slot) washed out: Golden looked like Steel, and fully metallic screws turned plain white
            // (Phase 3 test, realme and emulator, material checked correct). Coloured screws are therefore a glossy
            // enamel, lit mostly like the planks, whose colours show correctly.
            if (screw == null || screw.Default)
            {
                Mats.Surface(PieceLooks.Screw.Key, PieceLooks.ScrewSmooth, PieceLooks.ScrewMetal);
                Mats.SetGlow(PieceLooks.Screw.Key, UnityEngine.Color.black);
            }
            else
            {
                Mats.Surface(PieceLooks.Screw.Key, ColouredScrewSmooth, ColouredScrewMetal);
                float g = ColouredScrewGlow / (255f * 255f);
                Mats.SetGlow(PieceLooks.Screw.Key, new UnityEngine.Color(screw.R * screw.R * g, screw.G * screw.G * g, screw.B * screw.B * g, 1));
            }
            if (UnityEngine.Debug.isDebugBuild)
                UnityEngine.Debug.Log("Screw Club test: skins screw=" + w.EquippedSkin(SkinKind.Screw).Id + " wood=" + w.EquippedSkin(SkinKind.Wood).Id +
                                      " board=" + w.EquippedSkin(SkinKind.Board).Id + " outfit=" + w.EquippedSkin(SkinKind.Outfit).Id + " " + Mats.Describe(PieceLooks.Screw.Key));
            Tint(PieceLooks.Rim.Key, w.EquippedSkin(SkinKind.Wood), 1f);
            Tint(PieceLooks.Board.Key, w.EquippedSkin(SkinKind.Board), 1f);
            SkinDef hat = w.EquippedSkin(SkinKind.Outfit);
            if (hat != null)
            {
                // make sure the hat materials exist before tinting them (Maple may not be built yet)
                MatDesc.Get("hat_yellow", Col.Rgb(hat.R, hat.G, hat.B), 0.75f);
                MatDesc.Get("hat_yellow_dark", Col.Rgb(hat.R, hat.G, hat.B), 0.7f);
                Tint("hat_yellow", hat, 1f);
                Tint("hat_yellow_dark", hat, 0.86f);
            }
        }

        private static void Tint(string key, SkinDef s, float k)
        {
            if (s == null) return;
            Mats.Tint(key, new Col(s.R / 255f * k, s.G / 255f * k, s.B / 255f * k, 1));
        }
    }
}
