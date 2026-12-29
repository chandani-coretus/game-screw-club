// Stand-ins for Unity UI, TextMeshPro, the event system and the Input System (compile check only).
#pragma warning disable 0067, 0649, 0626, 0169, 0414
using System;
using UnityEngine;

namespace UnityEngine.EventSystems
{
    public class UIBehaviour : MonoBehaviour { }
    public sealed class EventSystem : UIBehaviour { }
    public class BaseInputModule : UIBehaviour { }
    public sealed class StandaloneInputModule : BaseInputModule { }
    public class PointerEventData { public Vector2 position { get { return new Vector2(); } } public int pointerId { get { return 0; } } }
    public interface IPointerDownHandler { void OnPointerDown(PointerEventData e); }
    public interface IPointerUpHandler { void OnPointerUp(PointerEventData e); }
    public interface IPointerClickHandler { void OnPointerClick(PointerEventData e); }
    public interface IPointerExitHandler { void OnPointerExit(PointerEventData e); }
}

namespace UnityEngine.UI
{
    using UnityEngine.EventSystems;

    public sealed class VertexHelper { public void Clear() { } }

    public abstract class Graphic : UIBehaviour
    {
        public virtual Color color { get; set; }
        public bool raycastTarget { get; set; }
        public RectTransform rectTransform { get { return null; } }
        protected virtual void OnPopulateMesh(VertexHelper vh) { }
    }

    public abstract class MaskableGraphic : Graphic { }

    public class Image : MaskableGraphic
    {
        public enum Type { Simple, Sliced, Tiled, Filled }
        public Sprite sprite { get; set; }
        public Type type { get; set; }
        public bool preserveAspect { get; set; }
    }

    public sealed class CanvasScaler : UIBehaviour
    {
        public enum ScaleMode { ConstantPixelSize, ScaleWithScreenSize, ConstantPhysicalSize }
        public enum ScreenMatchMode { MatchWidthOrHeight, Expand, Shrink }
        public ScaleMode uiScaleMode { get; set; }
        public Vector2 referenceResolution { get; set; }
        public ScreenMatchMode screenMatchMode { get; set; }
        public float matchWidthOrHeight { get; set; }
        public float referencePixelsPerUnit { get; set; }
    }

    public sealed class GraphicRaycaster : UIBehaviour { }

    public class Selectable : UIBehaviour
    {
        public enum Transition { None, ColorTint }
        public Transition transition { get; set; }
    }

    public sealed class Button : Selectable
    {
        public sealed class ButtonClickedEvent { public void AddListener(UnityEngine.Events.UnityAction a) { } }
        public ButtonClickedEvent onClick { get { return null; } }
    }
}

namespace UnityEngine.Events
{
    public delegate void UnityAction();
}

namespace TMPro
{
    using UnityEngine.UI;

    public enum TextAlignmentOptions { Center, Left, Right }
    public enum TextOverflowModes { Overflow, Ellipsis }
    public enum TextWrappingModes { NoWrap, Normal, PreserveWhitespace, PreserveWhitespaceNoWrap }
    public enum AtlasPopulationMode { Static, Dynamic }

    public struct VertexGradient { public VertexGradient(Color a, Color b, Color c, Color d) { } }

    public class TMP_FontAsset : UnityEngine.ScriptableObject
    {
        public Material material { get; set; }
        public Texture2D[] atlasTextures { get; set; }
        public static TMP_FontAsset CreateFontAsset(Font f) { return null; }
        public static TMP_FontAsset CreateFontAsset(Font f, int size, int padding, UnityEngine.TextCore.LowLevel.GlyphRenderMode mode, int w, int h, AtlasPopulationMode pop, bool multiAtlas) { return null; }
        public bool TryAddCharacters(string s) { return true; }
    }

    public class TMP_Settings : UnityEngine.ScriptableObject { public static TMP_FontAsset defaultFontAsset { get { return null; } } }

    public abstract class TMP_Text : MaskableGraphic
    {
        public string text { get; set; }
        public TMP_FontAsset font { get; set; }
        public Material fontSharedMaterial { get; set; }
        public float fontSize { get; set; }
        public float fontSizeMin { get; set; }
        public float fontSizeMax { get; set; }
        public bool enableAutoSizing { get; set; }
        public TextAlignmentOptions alignment { get; set; }
        public TextWrappingModes textWrappingMode { get; set; }
        public TextOverflowModes overflowMode { get; set; }
        public Vector4 margin { get; set; }
        public float alpha { get; set; }
        public VertexGradient colorGradient { get; set; }
        public bool enableVertexGradient { get; set; }
    }

    public class TextMeshProUGUI : TMP_Text { }
}

namespace UnityEngine.InputSystem
{
    public sealed class KeyControl { public bool wasPressedThisFrame { get { return false; } } }
    public sealed class Keyboard { public static Keyboard current { get { return null; } } public KeyControl escapeKey { get { return null; } } }
}

namespace UnityEngine.InputSystem.UI
{
    public sealed class InputSystemUIInputModule : UnityEngine.EventSystems.BaseInputModule { }
}

namespace NUnit.Framework
{
    public sealed class TestAttribute : Attribute { }
    public sealed class TestCaseSourceAttribute : Attribute { public TestCaseSourceAttribute(string s) { } }
    public static class Assert
    {
        public static void IsTrue(bool b, string m) { }
        public static void IsNotNull(object o, string m) { }
        public static void IsEmpty(System.Collections.IEnumerable e, string m) { }
        public static void AreEqual(object a, object b) { }
        public static void AreEqual(object a, object b, string m) { }
        public static void Greater(int a, int b, string m) { }
    }
}
