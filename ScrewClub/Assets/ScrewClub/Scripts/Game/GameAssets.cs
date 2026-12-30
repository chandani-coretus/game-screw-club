// Screw Club - loads sprites, the font and shared materials from Resources (and caches them).

using System.Collections.Generic;
using TMPro;
using UnityEngine;

namespace ScrewClub.Game
{
    public static class GameAssets
    {
        private static readonly Dictionary<string, Sprite> Sprites = new Dictionary<string, Sprite>();
        private static readonly Dictionary<string, Material> ParticleMats = new Dictionary<string, Material>();
        private static Material _spriteMat;
        private static TMP_FontAsset _font, _titleFont;
        private static Material _titleMat, _bodyMat;
        private static Sprite _fallback;

        public static Sprite Sprite(string name)
        {
            Sprite s;
            if (Sprites.TryGetValue(name, out s)) return s;
            s = Resources.Load<Sprite>("Art/" + name);
            if (s == null)
            {
                Debug.LogWarning("Screw Club: missing sprite Resources/Art/" + name + ".png (did 'Screw Club > Set Up Project' run?)");
                s = Fallback;
            }
            Sprites[name] = s;
            return s;
        }

        private static Sprite Fallback
        {
            get
            {
                if (_fallback == null)
                    _fallback = UnityEngine.Sprite.Create(Texture2D.whiteTexture, new Rect(0, 0, 4, 4), new Vector2(0.5f, 0.5f), 4);
                return _fallback;
            }
        }

        /// <summary>Unlit sprite material that works with both the URP and the built-in renderer.</summary>
        public static Material SpriteMaterial
        {
            get
            {
                if (_spriteMat == null)
                {
                    _spriteMat = Resources.Load<Material>("Materials/SpriteUnlit");
                    if (_spriteMat == null)
                    {
                        Shader sh = Shader.Find("Universal Render Pipeline/2D/Sprite-Unlit-Default");
                        if (sh == null) sh = Shader.Find("Sprites/Default");
                        _spriteMat = new Material(sh);
                    }
                }
                return _spriteMat;
            }
        }

        public static Material ParticleMaterial(string spriteName)
        {
            Material m;
            if (ParticleMats.TryGetValue(spriteName, out m)) return m;
            m = new Material(SpriteMaterial);
            m.mainTexture = Sprite(spriteName).texture;
            ParticleMats[spriteName] = m;
            return m;
        }

        public static TMP_FontAsset Font
        {
            get
            {
                if (_font == null)
                {
                    _font = Resources.Load<TMP_FontAsset>("Fonts/Fredoka-Bold SDF");
                    if (_font == null)
                    {
                        Font ttf = Resources.Load<Font>("Fonts/Fredoka-Bold");
                        if (ttf != null) _font = TMP_FontAsset.CreateFontAsset(ttf);
                    }
                    if (_font == null) _font = TMP_Settings.defaultFontAsset;
                }
                return _font;
            }
        }

        /// <summary>Lilita One: the chunky font of the titles, numbers and buttons (Fredoka stays for body text).</summary>
        public static TMP_FontAsset TitleFont
        {
            get
            {
                if (_titleFont == null)
                {
                    _titleFont = Resources.Load<TMP_FontAsset>("Fonts/LilitaOne-Regular SDF");
                    if (_titleFont == null)
                    {
                        Font ttf = Resources.Load<Font>("Fonts/LilitaOne-Regular");
                        if (ttf != null) _titleFont = TMP_FontAsset.CreateFontAsset(ttf);
                    }
                    if (_titleFont == null) _titleFont = Font;
                }
                return _titleFont;
            }
        }

        /// <summary>Chunky title style: white Lilita One with a thick dark brown outline and a soft drop shadow.</summary>
        public static Material TitleMaterial
        {
            get
            {
                if (_titleMat == null)
                {
                    _titleMat = Resources.Load<Material>("Fonts/Lilita Title");
                    if (_titleMat == null && TitleFont != null)
                    {
                        _titleMat = new Material(TitleFont.material);
                        StyleTitle(_titleMat);
                    }
                }
                return _titleMat;
            }
        }

        /// <summary>Body text style: thin outline.</summary>
        public static Material BodyMaterial
        {
            get
            {
                if (_bodyMat == null)
                {
                    _bodyMat = Resources.Load<Material>("Fonts/Fredoka Body");
                    if (_bodyMat == null && Font != null)
                    {
                        _bodyMat = new Material(Font.material);
                        StyleBody(_bodyMat);
                    }
                }
                return _bodyMat;
            }
        }

        public static void StyleTitle(Material m)
        {
            m.SetFloat("_FaceDilate", 0.2f);
            m.SetColor("_OutlineColor", new Color32(74, 37, 17, 255));
            m.SetFloat("_OutlineWidth", 0.3f);
            m.EnableKeyword("OUTLINE_ON");
            m.EnableKeyword("UNDERLAY_ON");
            m.SetColor("_UnderlayColor", new Color(0.13f, 0.07f, 0.03f, 0.75f));
            m.SetFloat("_UnderlayOffsetX", 0f);
            m.SetFloat("_UnderlayOffsetY", -0.55f);
            m.SetFloat("_UnderlayDilate", 0.2f);
            m.SetFloat("_UnderlaySoftness", 0.15f);
        }

        public static void StyleBody(Material m)
        {
            m.SetFloat("_FaceDilate", 0.05f);
            m.SetColor("_OutlineColor", new Color32(58, 34, 20, 255));
            m.SetFloat("_OutlineWidth", 0.18f);
            m.EnableKeyword("OUTLINE_ON");
        }
    }
}
