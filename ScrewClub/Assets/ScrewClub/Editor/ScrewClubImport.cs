// Screw Club - import settings for the game's pictures and sounds, applied automatically.
// When an artist replaces a placeholder with a final file of the SAME name and size, it keeps
// these settings (see Docs/ArtAndAudioNeeds.md).

using System.Collections.Generic;
using System.IO;
using UnityEditor;
using UnityEngine;

namespace ScrewClub.EditorTools
{
    public sealed class ScrewClubImport : AssetPostprocessor
    {
        public const string ArtFolder = "Assets/ScrewClub/Resources/Art/";
        public const string AudioFolder = "Assets/ScrewClub/Resources/Audio/";

        private struct SpriteRule
        {
            public float Ppu;
            public Vector4 Border; // left, bottom, right, top (pixels)
            public SpriteRule(float ppu, float l, float b, float r, float t) { Ppu = ppu; Border = new Vector4(l, b, r, t); }
        }

        // World sprites: pixels-per-unit chosen so sizes match the puzzle rules (1 unit = 1 grid step).
        private static readonly Dictionary<string, SpriteRule> Rules = new Dictionary<string, SpriteRule>
        {
            { "plank_shadow", new SpriteRule(120, 64, 0, 64, 0) },
            { "plank_hole",   new SpriteRule(80, 0, 0, 0, 0) },
            { "board_hole",   new SpriteRule(80, 0, 0, 0, 0) },
            { "hole_glow",    new SpriteRule(72, 0, 0, 0, 0) },
            { "screw_head",   new SpriteRule(175, 0, 0, 0, 0) },
            { "screw_shadow", new SpriteRule(175, 0, 0, 0, 0) },
            { "screw_thread", new SpriteRule(200, 0, 0, 0, 0) },
            { "board",        new SpriteRule(120, 72, 72, 72, 72) },
            // interface (100 pixels per unit, 9-slice borders so they stretch without blurring the corners)
            { "panel_wood",   new SpriteRule(100, 96, 96, 96, 96) },
            { "panel_paper",  new SpriteRule(100, 56, 56, 56, 56) },
            { "ribbon",       new SpriteRule(100, 150, 0, 150, 0) },
            { "counter_pill", new SpriteRule(100, 48, 48, 48, 48) },
        };

        private static SpriteRule RuleFor(string name)
        {
            SpriteRule r;
            if (Rules.TryGetValue(name, out r)) return r;
            if (name.StartsWith("plank_")) return new SpriteRule(120, 48, 0, 48, 0);           // plank_0..5
            if (name.StartsWith("btn_round_")) return new SpriteRule(100, 0, 0, 0, 0);
            if (name.StartsWith("btn_")) return new SpriteRule(100, 60, 72, 60, 56);            // wide buttons
            return new SpriteRule(100, 0, 0, 0, 0);
        }

        private void OnPreprocessTexture()
        {
            if (!assetPath.Replace('\\', '/').StartsWith(ArtFolder)) return;
            var ti = (TextureImporter)assetImporter;
            string name = Path.GetFileNameWithoutExtension(assetPath);
            SpriteRule rule = RuleFor(name);
            ti.textureType = TextureImporterType.Sprite;
            ti.spriteImportMode = SpriteImportMode.Single;
            ti.spritePixelsPerUnit = rule.Ppu;
            ti.mipmapEnabled = false;
            ti.alphaIsTransparency = true;
            ti.wrapMode = TextureWrapMode.Clamp;
            ti.filterMode = FilterMode.Bilinear;
            ti.textureCompression = TextureImporterCompression.CompressedHQ;
            ti.maxTextureSize = 2048;
            ti.npotScale = TextureImporterNPOTScale.None;

            var settings = new TextureImporterSettings();
            ti.ReadTextureSettings(settings);
            settings.spriteMeshType = SpriteMeshType.FullRect; // needed for 9-slicing
            settings.spriteAlignment = (int)SpriteAlignment.Center;
            settings.spriteBorder = rule.Border;
            settings.spriteGenerateFallbackPhysicsShape = false;
            ti.SetTextureSettings(settings);
        }

        private void OnPreprocessAudio()
        {
            if (!assetPath.Replace('\\', '/').StartsWith(AudioFolder)) return;
            var ai = (AudioImporter)assetImporter;
            string name = Path.GetFileNameWithoutExtension(assetPath);
            bool music = name.StartsWith("music_");
            AudioImporterSampleSettings s = ai.defaultSampleSettings;
            s.loadType = music ? AudioClipLoadType.Streaming : AudioClipLoadType.DecompressOnLoad;
            s.compressionFormat = AudioCompressionFormat.Vorbis;
            s.quality = music ? 0.55f : 0.7f;
            s.preloadAudioData = !music;
            ai.defaultSampleSettings = s;
            ai.forceToMono = true;
            ai.loadInBackground = music;
        }
    }
}
