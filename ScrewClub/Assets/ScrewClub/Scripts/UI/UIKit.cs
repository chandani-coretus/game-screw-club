// Screw Club - small toolkit used to build every screen in code (so no hand-made UI files are needed).

using System;
using ScrewClub.Game;
using TMPro;
using UnityEngine;
using UnityEngine.EventSystems;
using UnityEngine.UI;

namespace ScrewClub.UI
{
    public enum TextStyle { Title, Body, Plain }

    public static class Palette
    {
        public static readonly Color Cream = new Color32(255, 247, 228, 255);
        public static readonly Color DarkWood = new Color32(74, 44, 26, 255);
        public static readonly Color Ink = new Color32(92, 58, 34, 255);
        public static readonly Color Gold = new Color32(255, 214, 92, 255);
        public static readonly Color Green = new Color32(140, 220, 90, 255);
        public static readonly Color Red = new Color32(255, 112, 92, 255);
        public static readonly Color Dim = new Color(0.08f, 0.04f, 0.02f, 0.62f);
    }

    public static class UIKit
    {
        public static RectTransform Rect(Transform parent, string name)
        {
            var go = new GameObject(name, typeof(RectTransform));
            go.layer = 5; // UI
            var rt = (RectTransform)go.transform;
            rt.SetParent(parent, false);
            return rt;
        }

        public static RectTransform Stretch(RectTransform rt)
        {
            rt.anchorMin = Vector2.zero; rt.anchorMax = Vector2.one;
            rt.offsetMin = Vector2.zero; rt.offsetMax = Vector2.zero;
            rt.pivot = new Vector2(0.5f, 0.5f);
            return rt;
        }

        /// <summary>Anchor to one point of the parent (0..1), then position and size in reference pixels.</summary>
        public static RectTransform Place(RectTransform rt, float ax, float ay, float x, float y, float w, float h)
        {
            rt.anchorMin = rt.anchorMax = new Vector2(ax, ay);
            rt.pivot = new Vector2(0.5f, 0.5f);
            rt.anchoredPosition = new Vector2(x, y);
            rt.sizeDelta = new Vector2(w, h);
            return rt;
        }

        public static Image Image(Transform parent, string name, string sprite, bool raycast = false)
        {
            RectTransform rt = Rect(parent, name);
            var img = rt.gameObject.AddComponent<Image>();
            img.sprite = GameAssets.Sprite(sprite);
            img.raycastTarget = raycast;
            if (img.sprite != null && img.sprite.border.sqrMagnitude > 0) img.type = UnityEngine.UI.Image.Type.Sliced;
            else img.preserveAspect = true;
            return img;
        }

        /// <summary>Full-screen dark layer; also blocks taps to whatever is behind it.</summary>
        public static Image Dim(Transform parent)
        {
            Image img = Image(parent, "Dim", "white", true);
            img.preserveAspect = false;
            img.color = Palette.Dim;
            Stretch(img.rectTransform);
            // reach under the notch/home bar as well
            img.rectTransform.offsetMin = new Vector2(-400, -400);
            img.rectTransform.offsetMax = new Vector2(400, 400);
            return img;
        }

        public static TextMeshProUGUI Text(Transform parent, string name, string text, float size, TextStyle style, Color color)
        {
            RectTransform rt = Rect(parent, name);
            var t = rt.gameObject.AddComponent<TextMeshProUGUI>();
            if (style == TextStyle.Title && GameAssets.TitleFont != null) t.font = GameAssets.TitleFont;
            else if (GameAssets.Font != null) t.font = GameAssets.Font;
            if (style == TextStyle.Title && GameAssets.TitleMaterial != null) t.fontSharedMaterial = GameAssets.TitleMaterial;
            else if (style == TextStyle.Body && GameAssets.BodyMaterial != null) t.fontSharedMaterial = GameAssets.BodyMaterial;
            t.text = text;
            t.fontSize = size;
            t.color = color;
            t.alignment = TextAlignmentOptions.Center;
            t.raycastTarget = false;
            UIKit.Wrap(t, true);
            t.overflowMode = TextOverflowModes.Overflow;
            return t;
        }

        /// <summary>Word wrapping on or off (TextMeshPro in Unity 6 uses textWrappingMode).</summary>
        public static void Wrap(TMP_Text t, bool on)
        {
            t.textWrappingMode = on ? TextWrappingModes.Normal : TextWrappingModes.NoWrap;
        }

        public static WoodButton Button(Transform parent, string name, string color, string label, string icon, float w, float h, Action onClick)
        {
            return WoodButton.Create(parent, name, color, label, icon, w, h, onClick);
        }
    }

    /// <summary>A chunky button that presses down when touched (sprite swap + label moves down).</summary>
    public sealed class WoodButton : MonoBehaviour, IPointerDownHandler, IPointerUpHandler, IPointerClickHandler, IPointerExitHandler
    {
        public Action OnClick;
        public Image Background { get; private set; }
        public Image Icon { get; private set; }
        public TextMeshProUGUI Label { get; private set; }
        public bool Interactable = true;
        public RectTransform Content { get { return _content; } }
        public string ClickSound = "sfx_button";

        private Sprite _up, _down;
        private RectTransform _content;
        private float _pressDepth;
        private bool _pressed;
        private TweenHandle _scale;

        public static WoodButton Create(Transform parent, string name, string color, string label, string icon, float w, float h, Action onClick)
        {
            RectTransform rt = UIKit.Rect(parent, name);
            rt.sizeDelta = new Vector2(w, h);
            var b = rt.gameObject.AddComponent<WoodButton>();
            b.OnClick = onClick;
            b.Background = rt.gameObject.AddComponent<Image>();
            string baseName = color.StartsWith("ui_") ? color : "btn_" + color;
            b._up = GameAssets.Sprite(baseName);
            b._down = GameAssets.Sprite(baseName + "_pressed");
            b.Background.sprite = b._up;
            b.Background.raycastTarget = true;
            bool round = color.StartsWith("round") || color == "ui_close";
            if (!round) b.Background.type = Image.Type.Sliced;
            else b.Background.preserveAspect = true;
            b._pressDepth = h * 0.06f;

            b._content = UIKit.Stretch(UIKit.Rect(rt, "Content"));
            b._content.offsetMin = new Vector2(0, h * 0.07f); // the button's 3D lip is at the bottom
            b._content.offsetMax = new Vector2(0, 0);
            float contentH = h * 0.86f;
            if (!string.IsNullOrEmpty(icon))
            {
                b.Icon = UIKit.Image(b._content, "Icon", icon.StartsWith("ic_") ? icon : "icon_" + icon);
                float s = string.IsNullOrEmpty(label) ? contentH * 0.62f : contentH * 0.5f;
                float x = string.IsNullOrEmpty(label) ? 0 : -w * 0.5f + s * 0.5f + w * 0.12f;
                UIKit.Place(b.Icon.rectTransform, 0.5f, 0.5f, x, 0, s, s);
            }
            if (!string.IsNullOrEmpty(label))
            {
                b.Label = UIKit.Text(b._content, "Label", label, contentH * 0.42f, TextStyle.Title, Color.white);
                UIKit.Stretch(b.Label.rectTransform);
                UIKit.Wrap(b.Label, false);
                b.Label.enableAutoSizing = true;
                b.Label.fontSizeMin = 18;
                b.Label.fontSizeMax = contentH * 0.42f;
                if (b.Icon != null) b.Label.rectTransform.offsetMin = new Vector2(contentH * 0.55f, 0);
                b.Label.margin = new Vector4(w * 0.08f, 0, w * 0.08f, 0);
            }
            return b;
        }

        /// <summary>Changes the button colour (e.g. green = on, red = off).</summary>
        public void SetColor(string color)
        {
            string baseName = color.StartsWith("ui_") ? color : "btn_" + color;
            _up = GameAssets.Sprite(baseName);
            _down = GameAssets.Sprite(baseName + "_pressed");
            Background.sprite = _pressed ? _down : _up;
        }

        public void SetIcon(string icon)
        {
            if (Icon != null) Icon.sprite = GameAssets.Sprite(icon.StartsWith("ic_") ? icon : "icon_" + icon);
        }

        public void OnPointerDown(PointerEventData e)
        {
            if (!Interactable) return;
            SetPressed(true);
        }

        public void OnPointerUp(PointerEventData e) { SetPressed(false); }
        public void OnPointerExit(PointerEventData e) { SetPressed(false); }

        public void OnPointerClick(PointerEventData e)
        {
            if (!Interactable) return;
            if (GameRoot.I != null)
            {
                if (!string.IsNullOrEmpty(ClickSound)) GameRoot.I.Audio.Play(ClickSound);
                GameRoot.I.Haptics.Play(ScrewClub.Services.Haptic.Light);
            }
            if (OnClick != null) OnClick();
        }

        private void SetPressed(bool on)
        {
            if (_pressed == on) return;
            _pressed = on;
            if (_down != null) Background.sprite = on ? _down : _up;
            _content.anchoredPosition = new Vector2(0, on ? -_pressDepth : 0);
            if (_scale != null) _scale.Kill();
            Transform tr = transform;
            float from = tr.localScale.x, to = on ? 0.95f : 1f;
            _scale = Tween.Run(on ? 0.06f : 0.18f, delegate (float t)
            {
                float k = Mathf.LerpUnclamped(from, to, t);
                tr.localScale = new Vector3(k, k, 1);
            }, on ? Ease.OutQuad : Ease.OutBack, null, this);
        }

        private void OnDisable()
        {
            _pressed = false;
            if (_up != null && Background != null) Background.sprite = _up;
            if (_content != null) _content.anchoredPosition = Vector2.zero;
            transform.localScale = Vector3.one;
        }
    }

    /// <summary>Number that counts up smoothly, with a little bump.</summary>
    public sealed class CountText : MonoBehaviour
    {
        public TextMeshProUGUI Text;
        public string Prefix = "";
        private int _shown;
        private TweenHandle _anim;

        public int Value { get { return _shown; } }

        public void Set(int value, bool animate)
        {
            if (_anim != null) _anim.Kill();
            if (!animate || value == _shown)
            {
                _shown = value;
                Text.text = Prefix + value;
                return;
            }
            int from = _shown;
            _anim = Tween.Run(Mathf.Clamp(Mathf.Abs(value - from) * 0.02f, 0.25f, 0.8f), delegate (float t)
            {
                _shown = Mathf.RoundToInt(Mathf.Lerp(from, value, t));
                Text.text = Prefix + _shown;
            }, Ease.OutQuad, null, this);
            Bump();
        }

        public void Bump()
        {
            Transform tr = transform;
            Tween.Run(0.25f, delegate (float t)
            {
                float k = 1 + Mathf.Sin(t * Mathf.PI) * 0.18f;
                tr.localScale = new Vector3(k, k, 1);
            }, Ease.Linear, delegate { tr.localScale = Vector3.one; }, this);
        }
    }

    /// <summary>Base for pop-up windows: dark background, panel pops in, closes with a shrink.</summary>
    public abstract class Popup : MonoBehaviour
    {
        protected RectTransform Panel;
        protected Image DimImage;
        public bool IsOpen { get; private set; }
        public Action Closed;
        private CanvasGroup _group;
        private TweenHandle _closing;

        protected RectTransform BuildFrame(float w, float h, string title)
        {
            var rt = (RectTransform)transform;
            UIKit.Stretch(rt);
            _group = gameObject.AddComponent<CanvasGroup>();
            DimImage = UIKit.Dim(rt);
            Panel = UIKit.Rect(rt, "Panel");
            UIKit.Place(Panel, 0.5f, 0.5f, 0, 0, w, h);
            Image frame = UIKit.Image(Panel, "Frame", "ui_popup", true);
            UIKit.Stretch(frame.rectTransform);
            if (!string.IsNullOrEmpty(title))
            {
                Image ribbon = UIKit.Image(Panel, "Ribbon", "ui_ribbon");
                ribbon.preserveAspect = false;
                UIKit.Place(ribbon.rectTransform, 0.5f, 1f, 0, 10, Mathf.Min(w + 150, 1040), 216);
                TextMeshProUGUI t = UIKit.Text(ribbon.rectTransform, "Title", title, 80, TextStyle.Title, Color.white);
                UIKit.Stretch(t.rectTransform);
                t.rectTransform.offsetMin = new Vector2(150, 64);
                t.rectTransform.offsetMax = new Vector2(-150, -36);
                t.enableAutoSizing = true; t.fontSizeMin = 34; t.fontSizeMax = 80;
                UIKit.Wrap(t, false);
            }
            gameObject.SetActive(false);
            return Panel;
        }

        /// <summary>Red round close button on the top-right corner of the window.</summary>
        protected WoodButton AddCloseButton(Action onClick)
        {
            WoodButton close = UIKit.Button(Panel, "Close", "ui_close", null, null, 124, 130, onClick);
            UIKit.Place((RectTransform)close.transform, 1, 1, -24, -4, 124, 130);
            return close;
        }

        public virtual void Open()
        {
            if (_closing != null) { _closing.Kill(); _closing = null; } // reopened while closing
            _group.alpha = 1;
            gameObject.SetActive(true);
            transform.SetAsLastSibling();
            IsOpen = true;
            _group.interactable = true;
            _group.blocksRaycasts = true;
            if (GameRoot.I != null) GameRoot.I.Audio.Play("sfx_popup");
            DimImage.color = new Color(Palette.Dim.r, Palette.Dim.g, Palette.Dim.b, 0);
            Panel.localScale = Vector3.one * 0.6f;
            Tween.Run(0.22f, delegate (float t) { DimImage.color = new Color(Palette.Dim.r, Palette.Dim.g, Palette.Dim.b, Palette.Dim.a * t); }, Ease.OutQuad, null, this);
            Tween.Run(0.38f, delegate (float t) { Panel.localScale = Vector3.one * Mathf.LerpUnclamped(0.6f, 1f, t); }, Ease.OutBack, null, this);
        }

        public virtual void Close()
        {
            if (!IsOpen) return;
            IsOpen = false;
            _group.interactable = false;
            _group.blocksRaycasts = false;
            _closing = Tween.Run(0.18f, delegate (float t)
            {
                Panel.localScale = Vector3.one * Mathf.Lerp(1f, 0.75f, t);
                DimImage.color = new Color(Palette.Dim.r, Palette.Dim.g, Palette.Dim.b, Palette.Dim.a * (1 - t));
                _group.alpha = 1 - t;
            }, Ease.InQuad, delegate
            {
                _closing = null;
                _group.alpha = 1;
                gameObject.SetActive(false);
                if (Closed != null) { Action c = Closed; Closed = null; c(); }
            }, this);
        }

        /// <summary>Called by the Android back button. Return true if handled.</summary>
        public virtual bool OnBack() { Close(); return true; }
    }
}

namespace ScrewClub.UI
{
    /// <summary>Any picture that works as a button: shrinks a little while pressed, clicks, vibrates lightly.</summary>
    public sealed class Pressable : MonoBehaviour, IPointerDownHandler, IPointerUpHandler, IPointerClickHandler, IPointerExitHandler
    {
        public Action OnClick;
        public string ClickSound = "sfx_button";
        private TweenHandle _scale;
        private bool _pressed;

        public static Pressable Create(Transform parent, string name, string sprite, float w, float h, Action onClick)
        {
            Image img = UIKit.Image(parent, name, sprite, true);
            img.rectTransform.sizeDelta = new Vector2(w, h);
            var p = img.gameObject.AddComponent<Pressable>();
            p.OnClick = onClick;
            return p;
        }

        public void OnPointerDown(PointerEventData e) { SetPressed(true); }
        public void OnPointerUp(PointerEventData e) { SetPressed(false); }
        public void OnPointerExit(PointerEventData e) { SetPressed(false); }

        public void OnPointerClick(PointerEventData e)
        {
            if (GameRoot.I != null)
            {
                if (!string.IsNullOrEmpty(ClickSound)) GameRoot.I.Audio.Play(ClickSound);
                GameRoot.I.Haptics.Play(ScrewClub.Services.Haptic.Light);
            }
            if (OnClick != null) OnClick();
        }

        private void SetPressed(bool on)
        {
            if (_pressed == on) return;
            _pressed = on;
            if (_scale != null) _scale.Kill();
            Transform tr = transform;
            float from = tr.localScale.x, to = on ? 0.9f : 1f;
            _scale = Tween.Run(on ? 0.06f : 0.2f, delegate (float t)
            {
                float k = Mathf.LerpUnclamped(from, to, t);
                tr.localScale = new Vector3(k, k, 1);
            }, on ? Ease.OutQuad : Ease.OutBack, null, this);
        }

        private void OnDisable()
        {
            _pressed = false;
            transform.localScale = Vector3.one;
        }
    }
}

namespace ScrewClub.UI
{
    /// <summary>Calls an action when its picture is tapped, without any press animation (e.g. tap to skip).</summary>
    public sealed class TapCatcher : MonoBehaviour, IPointerClickHandler
    {
        public Action OnTap;

        public static TapCatcher Add(GameObject go, Action onTap)
        {
            var c = go.AddComponent<TapCatcher>();
            c.OnTap = onTap;
            return c;
        }

        public void OnPointerClick(PointerEventData e) { if (OnTap != null) OnTap(); }
    }
}
