// Stand-ins for the parts of Unity used by Screw Club, so the game scripts can be COMPILED on a
// computer without Unity. They contain no real behaviour. Passing this check means the scripts
// have no C# mistakes against these stand-ins; it does NOT prove they work inside Unity.
#pragma warning disable 0067, 0649, 0626, 0169, 0414
using System;
using System.Collections;
using System.Collections.Generic;

namespace UnityEngine
{
    public class Object
    {
        public string name { get; set; }
        public static void Destroy(Object o) { }
        public static void DestroyImmediate(Object o) { }
        public static void DontDestroyOnLoad(Object o) { }
        public static T FindAnyObjectByType<T>() where T : Object { return null; }
        public static bool operator ==(Object a, Object b) { return ReferenceEquals(a, b); }
        public static bool operator !=(Object a, Object b) { return !ReferenceEquals(a, b); }
        public static implicit operator bool(Object o) { return !ReferenceEquals(o, null); }
        public override bool Equals(object o) { return ReferenceEquals(this, o); }
        public override int GetHashCode() { return 0; }
    }

    public class Component : Object
    {
        public GameObject gameObject { get { return null; } }
        public Transform transform { get { return null; } }
        public string tag { get; set; }
        public T GetComponent<T>() { return default(T); }
        public T[] GetComponentsInChildren<T>(bool includeInactive) { return new T[0]; }
        public T GetComponentInParent<T>() { return default(T); }
    }

    public class Behaviour : Component { public bool enabled { get; set; } }

    public class MonoBehaviour : Behaviour
    {
        public void StopAllCoroutines() { }
        public Coroutine StartCoroutine(IEnumerator e) { return null; }
    }

    public sealed class Coroutine { }

    public sealed class GameObject : Object
    {
        public GameObject() { }
        public GameObject(string name) { }
        public GameObject(string name, params Type[] components) { }
        public Transform transform { get { return null; } }
        public int layer { get; set; }
        public string tag { get; set; }
        public bool activeSelf { get { return true; } }
        public bool activeInHierarchy { get { return true; } }
        public void SetActive(bool on) { }
        public T AddComponent<T>() where T : Component { return null; }
        public T GetComponent<T>() { return default(T); }
    }

    public class Transform : Component, IEnumerable
    {
        public Vector3 position { get; set; }
        public Vector3 localPosition { get; set; }
        public Quaternion localRotation { get; set; }
        public Quaternion rotation { get; set; }
        public Vector3 lossyScale { get { return new Vector3(); } }
        public Vector3 InverseTransformPoint(Vector3 p) { return p; }
        public Vector3 localScale { get; set; }
        public Transform parent { get { return null; } }
        public int childCount { get { return 0; } }
        public void SetParent(Transform p, bool worldPositionStays) { }
        public void SetParent(Transform p) { }
        public Transform Find(string n) { return null; }
        public Transform GetChild(int i) { return null; }
        public void SetAsLastSibling() { }
        public Vector3 TransformPoint(Vector3 p) { return p; }
        public IEnumerator GetEnumerator() { yield break; }
    }

    public sealed class RectTransform : Transform
    {
        public Vector2 anchorMin { get; set; }
        public Vector2 anchorMax { get; set; }
        public Vector2 anchoredPosition { get; set; }
        public Vector2 sizeDelta { get; set; }
        public Vector2 pivot { get; set; }
        public Vector2 offsetMin { get; set; }
        public Vector2 offsetMax { get; set; }
        public Rect rect { get { return new Rect(); } }
    }

    public struct Vector2
    {
        public float x, y;
        public Vector2(float x, float y) { this.x = x; this.y = y; }
        public static Vector2 zero { get { return new Vector2(); } }
        public static Vector2 one { get { return new Vector2(1, 1); } }
        public float magnitude { get { return 0; } }
        public float sqrMagnitude { get { return 0; } }
        public static float Distance(Vector2 a, Vector2 b) { return 0; }
        public static Vector2 Lerp(Vector2 a, Vector2 b, float t) { return a; }
        public static Vector2 operator +(Vector2 a, Vector2 b) { return a; }
        public static Vector2 operator -(Vector2 a, Vector2 b) { return a; }
        public static Vector2 operator -(Vector2 a) { return a; }
        public static Vector2 operator *(Vector2 a, float k) { return a; }
        public static Vector2 operator *(float k, Vector2 a) { return a; }
        public static Vector2 operator /(Vector2 a, float k) { return a; }
        public static bool operator ==(Vector2 a, Vector2 b) { return true; }
        public static bool operator !=(Vector2 a, Vector2 b) { return false; }
        public static implicit operator Vector3(Vector2 v) { return new Vector3(); }
        public static implicit operator Vector2(Vector3 v) { return new Vector2(); }
        public override bool Equals(object o) { return false; }
        public override int GetHashCode() { return 0; }
    }

    public struct Vector2Int
    {
        public int x, y;
        public Vector2Int(int x, int y) { this.x = x; this.y = y; }
    }

    public struct Vector3
    {
        public float x, y, z;
        public Vector3(float x, float y, float z) { this.x = x; this.y = y; this.z = z; }
        public Vector3(float x, float y) { this.x = x; this.y = y; z = 0; }
        public static Vector3 zero { get { return new Vector3(); } }
        public static Vector3 one { get { return new Vector3(1, 1, 1); } }
        public static Vector3 Lerp(Vector3 a, Vector3 b, float t) { return a; }
        public static Vector3 operator +(Vector3 a, Vector3 b) { return a; }
        public static Vector3 operator -(Vector3 a, Vector3 b) { return a; }
        public static Vector3 operator *(Vector3 a, float k) { return a; }
        public static Vector3 operator *(float k, Vector3 a) { return a; }
        public static Vector3 operator /(Vector3 a, float k) { return a; }
        public static Vector3 operator -(Vector3 a) { return a; }
        public static Vector3 right { get { return new Vector3(); } }
        public static Vector3 up { get { return new Vector3(); } }
        public static Vector3 down { get { return new Vector3(); } }
        public static Vector3 forward { get { return new Vector3(); } }
        public Vector3 normalized { get { return this; } }
        public float magnitude { get { return 0; } }
        public static float Dot(Vector3 a, Vector3 b) { return 0; }
        public static Vector3 Cross(Vector3 a, Vector3 b) { return a; }
        public static float Distance(Vector3 a, Vector3 b) { return 0; }
    }

    public struct Vector4
    {
        public float x, y, z, w;
        public Vector4(float x, float y, float z, float w) { this.x = x; this.y = y; this.z = z; this.w = w; }
        public float sqrMagnitude { get { return 0; } }
    }

    public struct Quaternion
    {
        public static Quaternion Euler(float x, float y, float z) { return new Quaternion(); }
        public static Quaternion identity { get { return new Quaternion(); } }
        public static Quaternion LookRotation(Vector3 f) { return new Quaternion(); }
        public static Quaternion operator *(Quaternion a, Quaternion b) { return a; }
        public static Vector3 operator *(Quaternion a, Vector3 v) { return v; }
    }

    public struct Color
    {
        public float r, g, b, a;
        public Color(float r, float g, float b, float a) { this.r = r; this.g = g; this.b = b; this.a = a; }
        public Color(float r, float g, float b) { this.r = r; this.g = g; this.b = b; a = 1; }
        public static Color white { get { return new Color(1, 1, 1, 1); } }
        public static Color black { get { return new Color(0, 0, 0, 1); } }
        public static Color clear { get { return new Color(); } }
        public static Color Lerp(Color a, Color b, float t) { return a; }
        public static implicit operator Color(Color32 c) { return new Color(); }
        public static Color operator *(Color a, float k) { return a; }
        public static Color operator +(Color a, Color b) { return a; }
        public static Color operator -(Color a, Color b) { return a; }
    }

    public struct Color32
    {
        public byte r, g, b, a;
        public Color32(byte r, byte g, byte b, byte a) { this.r = r; this.g = g; this.b = b; this.a = a; }
        public static implicit operator Color32(Color c) { return new Color32(); }
    }

    public struct Rect
    {
        public Rect(float x, float y, float w, float h) { }
        public static Rect MinMaxRect(float a, float b, float c, float d) { return new Rect(); }
        public float xMin { get { return 0; } }
        public float yMin { get { return 0; } }
        public float xMax { get { return 0; } }
        public float yMax { get { return 0; } }
        public float width { get { return 0; } }
        public float height { get { return 0; } }
        public Vector2 center { get { return new Vector2(); } }
        public Vector2 size { get { return new Vector2(); } }
        public static bool operator ==(Rect a, Rect b) { return true; }
        public static bool operator !=(Rect a, Rect b) { return false; }
        public override bool Equals(object o) { return false; }
        public override int GetHashCode() { return 0; }
    }

    public static class Mathf
    {
        public const float PI = 3.14159265f;
        public const float Deg2Rad = PI / 180f, Rad2Deg = 180f / PI;
        public static float Sin(float f) { return 0; }
        public static float Cos(float f) { return 0; }
        public static float Atan2(float y, float x) { return 0; }
        public static float Pow(float a, float b) { return 0; }
        public static float Exp(float a) { return 0; }
        public static float Log(float a, float b) { return 0; }
        public static float Abs(float a) { return 0; }
        public static int Abs(int a) { return 0; }
        public static float Sign(float a) { return 0; }
        public static float Max(float a, float b) { return 0; }
        public static int Max(int a, int b) { return 0; }
        public static float Min(float a, float b) { return 0; }
        public static int Min(int a, int b) { return 0; }
        public static float Clamp(float v, float a, float b) { return 0; }
        public static int Clamp(int v, int a, int b) { return 0; }
        public static float Clamp01(float v) { return 0; }
        public static float SmoothStep(float a, float b, float t) { return 0; }
        public static float MoveTowards(float a, float b, float d) { return 0; }
        public static float InverseLerp(float a, float b, float v) { return 0; }
        public static float Tan(float a) { return 0; }
        public static float Lerp(float a, float b, float t) { return 0; }
        public static float LerpUnclamped(float a, float b, float t) { return 0; }
        public static float Repeat(float a, float b) { return 0; }
        public static float PerlinNoise(float a, float b) { return 0; }
        public static int RoundToInt(float a) { return 0; }
        public static int FloorToInt(float a) { return 0; }
        public static int CeilToInt(float a) { return 0; }
    }

    public static class Random
    {
        public static float Range(float a, float b) { return a; }
        public static int Range(int a, int b) { return a; }
        public static float value { get { return 0; } }
        public static Vector3 insideUnitSphere { get { return new Vector3(); } }
    }

    public static class Time
    {
        public static float time { get { return 0; } }
        public static float unscaledTime { get { return 0; } }
        public static float deltaTime { get { return 0; } }
        public static float unscaledDeltaTime { get { return 0; } }
        public static int frameCount { get { return 0; } }
        public static float timeScale { get; set; }
    }

    public static class Screen
    {
        public static int width { get { return 0; } }
        public static int height { get { return 0; } }
        public static Rect safeArea { get { return new Rect(); } }
        public static int sleepTimeout { get; set; }
    }

    public static class SleepTimeout { public const int NeverSleep = -1; }

    public static class Application
    {
        public static int targetFrameRate { get; set; }
        public static string persistentDataPath { get { return ""; } }
        public static string version { get { return ""; } }
        public static string unityVersion { get { return ""; } }
        public static void Quit() { }
    }

    public static class QualitySettings
    {
        public static int vSyncCount { get; set; }
        public static string[] names { get { return new string[0]; } }
        public static int GetQualityLevel() { return 0; }
        public static void SetQualityLevel(int i, bool expensive) { }
        public static UnityEngine.Rendering.RenderPipelineAsset renderPipeline { get; set; }
    }

    public static class Debug
    {
        public static bool isDebugBuild { get { return true; } }
        public static void Log(object o) { }
        public static void LogWarning(object o) { }
        public static void LogError(object o) { }
        public static void LogException(Exception e) { }
    }

    public static class Resources
    {
        public static T Load<T>(string path) where T : Object { return null; }
        public static T[] LoadAll<T>(string path) where T : Object { return new T[0]; }
    }

    public static class PlayerPrefs
    {
        public static string GetString(string k, string d) { return d; }
        public static void SetString(string k, string v) { }
        public static void Save() { }
    }

    public static class JsonUtility
    {
        public static T FromJson<T>(string s) { return default(T); }
        public static string ToJson(object o, bool pretty) { return ""; }
    }

    public static class Handheld { public static void Vibrate() { } }

    public enum KeyCode { Escape }
    public static class Input { public static bool GetKeyDown(KeyCode k) { return false; } }

    public enum RuntimeInitializeLoadType { AfterSceneLoad, BeforeSceneLoad }
    public sealed class RuntimeInitializeOnLoadMethodAttribute : Attribute { public RuntimeInitializeOnLoadMethodAttribute(RuntimeInitializeLoadType t) { } }
    public sealed class RequireComponent : Attribute { public RequireComponent(Type t) { } }

    public class TextAsset : Object { public string text { get { return ""; } } }
    public class Texture : Object { }
    public enum TextureWrapMode { Clamp, Repeat }
    public enum FilterMode { Point, Bilinear, Trilinear }
    public enum TextureFormat { RGBA32, ARGB32 }
    public class Texture2D : Texture
    {
        public Texture2D(int w, int h, TextureFormat f, bool mips) { }
        public static Texture2D whiteTexture { get { return null; } }
        public TextureWrapMode wrapMode { get; set; }
        public FilterMode filterMode { get; set; }
        public void SetPixels(Color[] c) { }
        public void Apply() { }
    }
    public class Font : Object { }

    public class Sprite : Object
    {
        public static Sprite Create(Texture2D t, Rect r, Vector2 pivot, float ppu) { return null; }
        public Vector4 border { get { return new Vector4(); } }
        public Bounds bounds { get { return new Bounds(); } }
        public Texture2D texture { get { return null; } }
    }

    public struct Bounds
    {
        public Bounds(Vector3 c, Vector3 s) { }
        public Vector3 size { get { return new Vector3(); } }
        public Vector3 center { get { return new Vector3(); } }
        public Vector3 min { get { return new Vector3(); } }
        public Vector3 max { get { return new Vector3(); } }
        public void Encapsulate(Vector3 p) { }
    }

    public class Shader : Object { public static Shader Find(string n) { return null; } public static int PropertyToID(string n) { return 0; } }

    public class Material : Object
    {
        public Material(Shader s) { }
        public Material(Material m) { }
        public Shader shader { get; set; }
        public Texture mainTexture { get; set; }
        public void SetFloat(string n, float v) { }
        public void SetColor(string n, Color c) { }
        public void SetColor(int n, Color c) { }
        public void SetTexture(string n, Texture t) { }
        public Color color { get; set; }
        public MaterialGlobalIlluminationFlags globalIlluminationFlags { get; set; }
        public void EnableKeyword(string k) { }
        public void CopyPropertiesFromMaterial(Material m) { }
    }

    public class Renderer : Component
    {
        public Material sharedMaterial { get; set; }
        public Material material { get; set; }
        public int sortingOrder { get; set; }
        public bool enabled { get; set; }
    }

    public enum SpriteDrawMode { Simple, Sliced, Tiled }

    public sealed class SpriteRenderer : Renderer
    {
        public Sprite sprite { get; set; }
        public Color color { get; set; }
        public SpriteDrawMode drawMode { get; set; }
        public Vector2 size { get; set; }
    }

    public enum CameraClearFlags { SolidColor, Skybox }

    public sealed class Camera : Behaviour
    {
        public static Camera main { get { return null; } }
        public bool orthographic { get; set; }
        public float orthographicSize { get; set; }
        public float aspect { get { return 1; } }
        public CameraClearFlags clearFlags { get; set; }
        public Color backgroundColor { get; set; }
        public float nearClipPlane { get; set; }
        public float farClipPlane { get; set; }
        public float fieldOfView { get; set; }
        public bool allowMSAA { get; set; }
        public Ray ScreenPointToRay(Vector3 p) { return new Ray(); }
        public Ray ViewportPointToRay(Vector3 p) { return new Ray(); }
        public Vector3 ScreenToWorldPoint(Vector3 p) { return p; }
        public Vector3 WorldToScreenPoint(Vector3 p) { return p; }
    }

    public sealed class AudioListener : Behaviour { }
    public sealed class AudioClip : Object { }

    public sealed class AudioSource : Behaviour
    {
        public AudioClip clip { get; set; }
        public float volume { get; set; }
        public float pitch { get; set; }
        public bool loop { get; set; }
        public bool playOnAwake { get; set; }
        public bool isPlaying { get { return false; } }
        public void Play() { }
        public void Stop() { }
    }

    public struct GradientColorKey { public GradientColorKey(Color c, float t) { } }
    public struct GradientAlphaKey { public GradientAlphaKey(float a, float t) { } }
    public sealed class Gradient { public void SetKeys(GradientColorKey[] c, GradientAlphaKey[] a) { } }

    public sealed class AnimationCurve { public static AnimationCurve Linear(float a, float b, float c, float d) { return null; } }

    public enum ParticleSystemStopBehavior { StopEmittingAndClear, StopEmitting }
    public enum ParticleSystemSimulationSpace { Local, World }
    public enum ParticleSystemScalingMode { Hierarchy, Local, Shape }
    public enum ParticleSystemRenderMode { Billboard }

    public sealed class ParticleSystemRenderer : Renderer { public ParticleSystemRenderMode renderMode { get; set; } }

    public sealed class ParticleSystem : Component
    {
        public void Stop(bool children, ParticleSystemStopBehavior b) { }
        public void Play() { }
        public void Emit(EmitParams p, int count) { }
        public MainModule main { get { return new MainModule(); } }
        public EmissionModule emission { get { return new EmissionModule(); } }
        public ShapeModule shape { get { return new ShapeModule(); } }
        public ColorOverLifetimeModule colorOverLifetime { get { return new ColorOverLifetimeModule(); } }
        public SizeOverLifetimeModule sizeOverLifetime { get { return new SizeOverLifetimeModule(); } }

        public struct MinMaxCurve
        {
            public MinMaxCurve(float c) { }
            public MinMaxCurve(float m, AnimationCurve c) { }
            public static implicit operator MinMaxCurve(float f) { return new MinMaxCurve(); }
        }
        public struct MinMaxGradient { public MinMaxGradient(Gradient g) { } }

        public struct MainModule
        {
            public bool loop { get { return false; } set { } }
            public bool playOnAwake { get { return false; } set { } }
            public float duration { get { return 0; } set { } }
            public MinMaxCurve startLifetime { get { return new MinMaxCurve(); } set { } }
            public MinMaxCurve gravityModifier { get { return new MinMaxCurve(); } set { } }
            public ParticleSystemSimulationSpace simulationSpace { get { return 0; } set { } }
            public int maxParticles { get { return 0; } set { } }
            public ParticleSystemScalingMode scalingMode { get { return 0; } set { } }
        }
        public struct EmissionModule { public bool enabled { get { return false; } set { } } }
        public struct ShapeModule { public bool enabled { get { return false; } set { } } }
        public struct ColorOverLifetimeModule
        {
            public bool enabled { get { return false; } set { } }
            public MinMaxGradient color { get { return new MinMaxGradient(); } set { } }
        }
        public struct SizeOverLifetimeModule
        {
            public bool enabled { get { return false; } set { } }
            public MinMaxCurve size { get { return new MinMaxCurve(); } set { } }
        }
        public struct EmitParams
        {
            public Vector3 position { get { return new Vector3(); } set { } }
            public Vector3 velocity { get { return new Vector3(); } set { } }
            public float startSize { get { return 0; } set { } }
            public Color32 startColor { get { return new Color32(); } set { } }
            public float startLifetime { get { return 0; } set { } }
            public float rotation { get { return 0; } set { } }
        }
    }

    public enum RenderMode { ScreenSpaceOverlay, ScreenSpaceCamera, WorldSpace }

    public sealed class Canvas : Behaviour
    {
        public RenderMode renderMode { get; set; }
        public int sortingOrder { get; set; }
        public float scaleFactor { get { return 1; } }
    }

    public sealed class CanvasGroup : Behaviour
    {
        public float alpha { get; set; }
        public bool interactable { get; set; }
        public bool blocksRaycasts { get; set; }
    }

    public sealed class CanvasRenderer : Component { }

    public static class RectTransformUtility
    {
        public static bool ScreenPointToLocalPointInRectangle(RectTransform rt, Vector2 screen, Camera cam, out Vector2 local) { local = new Vector2(); return true; }
    }

    public class AndroidJavaObject : IDisposable
    {
        public T Call<T>(string m, params object[] a) { return default(T); }
        public void Call(string m, params object[] a) { }
        public T GetStatic<T>(string f) { return default(T); }
        public T CallStatic<T>(string m, params object[] a) { return default(T); }
        public void Dispose() { }
    }
    public class AndroidJavaClass : AndroidJavaObject { public AndroidJavaClass(string c) { } }
}

namespace UnityEngine.Rendering
{
    public class RenderPipelineAsset : UnityEngine.ScriptableObject { }
    public static class GraphicsSettings { public static RenderPipelineAsset defaultRenderPipeline { get; set; } }
}

namespace UnityEngine
{
    public class ScriptableObject : Object
    {
        public static ScriptableObject CreateInstance(Type t) { return null; }
        public static T CreateInstance<T>() where T : ScriptableObject { return null; }
    }
}

namespace UnityEngine.SceneManagement
{
    public struct Scene { public string name { get { return ""; } } public string path { get { return ""; } } }
    public static class SceneManager { public static Scene GetActiveScene() { return new Scene(); } }
}

namespace UnityEngine.TextCore.LowLevel
{
    public enum GlyphRenderMode { SDFAA, SDF }
}
