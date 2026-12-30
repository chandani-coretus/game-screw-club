// Stand-ins for the Unity Editor features used by Screw Club's editor scripts (compile check only).
#pragma warning disable 0067, 0649, 0626, 0169, 0414
using System;
using UnityEngine;

namespace UnityEditor
{
    public sealed class MenuItem : Attribute { public MenuItem(string path, bool validate, int priority) { } }

    public class AssetImporter : UnityEngine.Object { }
    public class AssetPostprocessor { public string assetPath { get { return ""; } } public AssetImporter assetImporter { get { return null; } } }

    public enum TextureImporterType { Sprite, Default }
    public enum SpriteImportMode { Single, Multiple }
    public enum TextureImporterCompression { Uncompressed, Compressed, CompressedHQ, CompressedLQ }
    public enum TextureImporterAlphaSource { None, FromInput, FromGrayScale }
    public enum TextureImporterNPOTScale { None }
    public enum SpriteMeshType { FullRect, Tight }
    public sealed class TextureImporterSettings
    {
        public SpriteMeshType spriteMeshType;
        public int spriteAlignment;
        public Vector4 spriteBorder;
        public bool spriteGenerateFallbackPhysicsShape;
    }
    public sealed class TextureImporter : AssetImporter
    {
        public TextureImporterType textureType { get; set; }
        public SpriteImportMode spriteImportMode { get; set; }
        public float spritePixelsPerUnit { get; set; }
        public bool mipmapEnabled { get; set; }
        public bool alphaIsTransparency { get; set; }
        public TextureWrapMode wrapMode { get; set; }
        public FilterMode filterMode { get; set; }
        public TextureImporterCompression textureCompression { get; set; }
        public int maxTextureSize { get; set; }
        public TextureImporterNPOTScale npotScale { get; set; }
        public bool sRGBTexture { get; set; }
        public TextureImporterAlphaSource alphaSource { get; set; }
        public int anisoLevel { get; set; }
        public void ReadTextureSettings(TextureImporterSettings s) { }
        public void SetTextureSettings(TextureImporterSettings s) { }
    }

    public struct AudioImporterSampleSettings
    {
        public AudioClipLoadType loadType;
        public AudioCompressionFormat compressionFormat;
        public float quality;
        public bool preloadAudioData;
    }
    public sealed class AudioImporter : AssetImporter
    {
        public AudioImporterSampleSettings defaultSampleSettings { get; set; }
        public bool forceToMono { get; set; }
        public bool loadInBackground { get; set; }
    }

    [Flags] public enum ImportAssetOptions { Default = 0, ForceUpdate = 1, ImportRecursive = 256 }

    public static class AssetDatabase
    {
        public static bool DeleteAsset(string path) { return true; }
        public delegate void ImportPackageCallback(string packageName);
        public delegate void ImportPackageFailedCallback(string packageName, string errorMessage);
        public static event ImportPackageCallback importPackageCompleted;
        public static event ImportPackageCallback importPackageCancelled;
        public static event ImportPackageFailedCallback importPackageFailed;
        public static void ImportPackage(string path, bool interactive) { }
        public static bool IsValidFolder(string p) { return true; }
        public static string CreateFolder(string parent, string name) { return ""; }
        public static void ImportAsset(string p, ImportAssetOptions o) { }
        public static T LoadAssetAtPath<T>(string p) where T : UnityEngine.Object { return null; }
        public static void CreateAsset(UnityEngine.Object o, string p) { }
        public static void AddObjectToAsset(UnityEngine.Object o, UnityEngine.Object asset) { }
        public static void SaveAssets() { }
    }

    public static class EditorUtility
    {
        public static void DisplayProgressBar(string t, string i, float p) { }
        public static void ClearProgressBar() { }
        public static bool DisplayDialog(string t, string m, string ok) { return true; }
        public static bool DisplayDialog(string t, string m, string ok, string cancel) { return true; }
        public static void SetDirty(UnityEngine.Object o) { }
    }

    public static class EditorApplication
    {
        public delegate void CallbackFunction();
        public static CallbackFunction delayCall;
        public static bool isPlaying { get; set; }
    }

    public static class EditorPrefs
    {
        public static int GetInt(string k, int d) { return d; }
        public static void SetInt(string k, int v) { }
        public static void DeleteKey(string k) { }
    }

    public enum SerializedPropertyType { Generic = -1, Integer = 0, Boolean = 1, Float = 2, String = 3, Color = 4, ObjectReference = 5, Enum = 7 }
    public class SerializedProperty
    {
        public UnityEngine.Object objectReferenceValue { get; set; }
        public SerializedPropertyType propertyType { get { return SerializedPropertyType.Generic; } }
        public bool boolValue { get; set; }
        public int intValue { get; set; }
        public float floatValue { get; set; }
        public int arraySize { get { return 0; } }
        public SerializedProperty GetArrayElementAtIndex(int i) { return null; }
    }
    public class SerializedObject
    {
        public SerializedObject(UnityEngine.Object o) { }
        public SerializedProperty FindProperty(string n) { return null; }
        public bool ApplyModifiedPropertiesWithoutUndo() { return true; }
    }

    public enum UIOrientation { Portrait, LandscapeLeft }
    public enum ScriptingImplementation { Mono2x, IL2CPP }
    public enum AndroidArchitecture { None = 0, ARMv7 = 1, ARM64 = 2 }
    public enum AndroidSdkVersions { AndroidApiLevelAuto = 0, AndroidApiLevel23 = 23 }
    public enum IconKind { Any = -1 }

    public static class PlayerSettings
    {
        public static string companyName { get; set; }
        public static string productName { get; set; }
        public static string bundleVersion { get; set; }
        public static UIOrientation defaultInterfaceOrientation { get; set; }
        public static bool allowedAutorotateToPortrait { get; set; }
        public static bool allowedAutorotateToPortraitUpsideDown { get; set; }
        public static bool allowedAutorotateToLandscapeLeft { get; set; }
        public static bool allowedAutorotateToLandscapeRight { get; set; }
        public static bool statusBarHidden { get; set; }
        public static bool runInBackground { get; set; }
        public static void SetApplicationIdentifier(UnityEditor.Build.NamedBuildTarget t, string id) { }
        public static void SetScriptingBackend(UnityEditor.Build.NamedBuildTarget t, ScriptingImplementation s) { }
        public static void SetIcons(UnityEditor.Build.NamedBuildTarget t, Texture2D[] icons, IconKind k) { }
        public static class Android
        {
            public static AndroidArchitecture targetArchitectures { get; set; }
            public static AndroidSdkVersions minSdkVersion { get; set; }
            public static AndroidSdkVersions targetSdkVersion { get; set; }
            public static int bundleVersionCode { get; set; }
        }
        public static class iOS
        {
            public static string targetOSVersionString { get; set; }
            public static string buildNumber { get; set; }
        }
        public static class SplashScreen { public static Color backgroundColor { get; set; } }
    }

    public sealed class EditorBuildSettingsScene { public EditorBuildSettingsScene(string p, bool e) { } }
    public static class EditorBuildSettings { public static EditorBuildSettingsScene[] scenes { get; set; } }

    public enum InteractionMode { AutomatedAction, UserAction }
    public static class PrefabUtility
    {
        public static GameObject SaveAsPrefabAssetAndConnect(GameObject g, string p, InteractionMode m) { return null; }
        public static GameObject SaveAsPrefabAsset(GameObject g, string p) { return null; }
        public static UnityEngine.Object InstantiatePrefab(UnityEngine.Object o, UnityEngine.SceneManagement.Scene s) { return null; }
    }

    public class EditorWindow : ScriptableObject
    {
        public Vector2 minSize { get; set; }
        public static T GetWindow<T>(bool utility, string title, bool focus) where T : EditorWindow { return null; }
        public void Close() { }
    }

    public static class EditorGUILayout { public static int IntSlider(string l, int v, int a, int b) { return v; } }
}

namespace UnityEditor.Build
{
    public struct NamedBuildTarget
    {
        public static NamedBuildTarget Android { get { return new NamedBuildTarget(); } }
        public static NamedBuildTarget iOS { get { return new NamedBuildTarget(); } }
        public static NamedBuildTarget Unknown { get { return new NamedBuildTarget(); } }
    }
}

namespace UnityEditor.SceneManagement
{
    public enum NewSceneSetup { EmptyScene, DefaultGameObjects }
    public enum NewSceneMode { Single, Additive }
    public static class EditorSceneManager
    {
        public static UnityEngine.SceneManagement.Scene NewScene(NewSceneSetup s, NewSceneMode m) { return new UnityEngine.SceneManagement.Scene(); }
        public static bool SaveScene(UnityEngine.SceneManagement.Scene s, string p) { return true; }
        public static bool SaveCurrentModifiedScenesIfUserWantsTo() { return true; }
        public static UnityEngine.SceneManagement.Scene GetActiveScene() { return new UnityEngine.SceneManagement.Scene(); }
        public static UnityEngine.SceneManagement.Scene OpenScene(string p) { return new UnityEngine.SceneManagement.Scene(); }
    }
}

namespace UnityEditor.PackageManager
{
    public sealed class PackageInfo
    {
        public string resolvedPath { get { return ""; } }
        public static PackageInfo FindForAssetPath(string p) { return null; }
    }
}

namespace UnityEngine
{
    public enum SpriteAlignment { Center = 0 }
    public enum AudioClipLoadType { DecompressOnLoad, CompressedInMemory, Streaming }
    public enum AudioCompressionFormat { PCM, Vorbis, ADPCM }
    public static class GUILayout
    {
        public static void Space(float f) { }
        public static bool Button(string t, params GUILayoutOption[] o) { return false; }
        public static GUILayoutOption Height(float h) { return null; }
    }
    public sealed class GUILayoutOption { }
}
