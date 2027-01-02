// Screw Club - "Screw Club > Set Up Project".
// One click prepares a freshly opened project: text system resources, fonts, 3D render pipeline,
// materials, import settings, the Main scene, the GameRoot prefab, build list and player settings.
// Safe to run again at any time: it only creates what is missing and re-applies settings.

using System;
using System.Collections.Generic;
using System.IO;
using System.Reflection;
using ScrewClub.Game;
using TMPro;
using UnityEditor;
using UnityEditor.Build;
using UnityEditor.SceneManagement;
using UnityEngine;
using UnityEngine.Rendering;
using UnityEngine.SceneManagement;
using UnityEngine.TextCore.LowLevel;

namespace ScrewClub.EditorTools
{
    public static class SetupProject
    {
        public const string Root = "Assets/ScrewClub";
        public const string ScenePath = Root + "/Scenes/Main.unity";
        public const string PrefabPath = Root + "/Prefabs/GameRoot.prefab";
        public const string FontTtf = Root + "/Resources/Fonts/Fredoka-Bold.ttf";
        public const string FontAsset = Root + "/Resources/Fonts/Fredoka-Bold SDF.asset";
        public const string TitleMat = Root + "/Resources/Fonts/Fredoka Title.mat";
        public const string BodyMat = Root + "/Resources/Fonts/Fredoka Body.mat";
        public const string SpriteMat = Root + "/Resources/Materials/SpriteUnlit.mat";
        public const string UrpAsset = Root + "/Settings/ScrewClubURP.asset";
        public const string UrpRenderer = Root + "/Settings/ScrewClubRenderer.asset";
        public const string LitMat = Root + "/Resources/Materials/Lit3D.mat";
        public const string LitEmissiveMat = Root + "/Resources/Materials/Lit3DEmissive.mat";
        public const string UnlitMat = Root + "/Resources/Materials/Unlit3D.mat";
        public const string TitleTtf = Root + "/Resources/Fonts/LilitaOne-Regular.ttf";
        public const string TitleFontAsset = Root + "/Resources/Fonts/LilitaOne-Regular SDF.asset";
        public const string LilitaTitleMat = Root + "/Resources/Fonts/Lilita Title.mat";
        public const string AppId = "com.blueferal.screwclub";
        public const string IconsFolder = Root + "/Icons/"; // Android adaptive icon layers (not in Resources: build-time only)
        public const string ExpectedUnity = "6000.3";

        private static readonly List<string> Log = new List<string>();
        private static bool _waitingForTmp;

        [MenuItem("Screw Club/Set Up Project", false, 0)]
        public static void Run()
        {
            Log.Clear();
            if (!Application.unityVersion.StartsWith(ExpectedUnity))
                Note("WARNING: this project is made for Unity " + ExpectedUnity + " (built and tested with 6000.3.29f1). You are using " + Application.unityVersion + ".");

            if (TmpEssentialsPresent())
            {
                Note("Text resources: already imported.");
                Continue();
                return;
            }
            string pkg = FindTmpEssentialsPackage();
            if (pkg == null)
            {
                Note("WARNING: could not find 'TMP Essential Resources'. Use Window > TextMeshPro > Import TMP Essential Resources, then run Set Up Project again.");
                Continue();
                return;
            }
            Note("Text resources: importing TMP Essential Resources...");
            _waitingForTmp = true;
            AssetDatabase.importPackageCompleted += OnTmpImported;
            AssetDatabase.importPackageFailed += OnTmpFailed;
            AssetDatabase.importPackageCancelled += OnTmpCancelled;
            AssetDatabase.ImportPackage(pkg, false);
        }

        /// <summary>
        /// Command-line version of Set Up Project (no windows). Used by CIBuild:
        /// Unity -batchmode -quit -projectPath ScrewClub -executeMethod ScrewClub.EditorTools.CIBuild.Setup
        /// </summary>
        public static void RunBatch()
        {
            Log.Clear();
            if (!TmpEssentialsPresent())
            {
                string pkg = FindTmpEssentialsPackage();
                if (pkg != null)
                {
                    AssetDatabase.ImportPackage(pkg, false); // non-interactive import finishes before returning
                    AssetDatabase.Refresh(ImportAssetOptions.ForceSynchronousImport);
                    Note("Text resources: imported (" + (TmpEssentialsPresent() ? "ok" : "NOT FOUND after import") + ").");
                }
                else Note("WARNING: TMP Essential Resources package not found.");
            }
            Continue();
        }

        private static void OnTmpImported(string name) { FinishTmpWait("imported"); }
        private static void OnTmpFailed(string name, string error) { FinishTmpWait("FAILED: " + error); }
        private static void OnTmpCancelled(string name) { FinishTmpWait("cancelled"); }

        private static void FinishTmpWait(string result)
        {
            if (!_waitingForTmp) return;
            _waitingForTmp = false;
            AssetDatabase.importPackageCompleted -= OnTmpImported;
            AssetDatabase.importPackageFailed -= OnTmpFailed;
            AssetDatabase.importPackageCancelled -= OnTmpCancelled;
            Note("Text resources: " + result + ".");
            EditorApplication.delayCall += Continue;
        }

        private static void Continue()
        {
            if (EditorApplication.isPlaying)
            {
                EditorUtility.DisplayDialog("Screw Club - Set Up Project", "Please stop Play mode first, then run Set Up Project again.", "OK");
                return;
            }
            bool urp = false;
            // each step on its own, so one problem does not stop the others
            Step("Applying import settings...", 0.1f, delegate { Reimport(); });
            Step("Render pipeline...", 0.25f, delegate { urp = SetupRenderPipeline(); });
            Step("Materials...", 0.4f, delegate { SetupSpriteMaterial(urp); Setup3DMaterials(urp); });
            Step("Fonts...", 0.5f, delegate { SetupFont(); SetupTitleFont(); });
            Step("Player settings...", 0.65f, delegate { SetupPlayerSettings(); });
            EditorUtility.ClearProgressBar(); // the scene step may show a "save changes?" window
            Step("Scene and prefab...", 0.85f, delegate { SetupSceneAndPrefab(); });
            Step("Saving...", 0.95f, delegate { AssetDatabase.SaveAssets(); });
            EditorUtility.ClearProgressBar();
            Note("Finished. Press Play in the Main scene to try the game.");
            string report = string.Join("\n", Log.ToArray());
            Debug.Log("Screw Club - Set Up Project\n" + report);
            EditorUtility.DisplayDialog("Screw Club - Set Up Project", report, "OK");
        }

        private static void Step(string label, float progress, Action action)
        {
            try
            {
                EditorUtility.DisplayProgressBar("Screw Club", label, progress);
                action();
            }
            catch (Exception e)
            {
                Note("ERROR during '" + label.TrimEnd('.') + "': " + e.Message + " (details in the Console)");
                Debug.LogException(e);
            }
        }

        private static void Note(string s) { Log.Add("• " + s); }

        // ------------------------------------------------------------------ text resources

        private static bool TmpEssentialsPresent()
        {
            return File.Exists("Assets/TextMesh Pro/Resources/TMP Settings.asset") || Resources.Load<TMP_Settings>("TMP Settings") != null;
        }

        private static string FindTmpEssentialsPackage()
        {
            foreach (string id in new[] { "com.unity.ugui", "com.unity.textmeshpro" })
            {
                var info = UnityEditor.PackageManager.PackageInfo.FindForAssetPath("Packages/" + id);
                if (info == null || string.IsNullOrEmpty(info.resolvedPath) || !Directory.Exists(info.resolvedPath)) continue;
                string[] found = Directory.GetFiles(info.resolvedPath, "TMP Essential Resources.unitypackage", SearchOption.AllDirectories);
                if (found.Length > 0) return found[0];
            }
            return null;
        }

        // ------------------------------------------------------------------ import settings

        private static void Reimport()
        {
            foreach (string folder in new[] { ScrewClubImport.ArtFolder.TrimEnd('/'), ScrewClubImport.AudioFolder.TrimEnd('/'), ScrewClubImport.TexturesFolder.TrimEnd('/') })
                if (AssetDatabase.IsValidFolder(folder))
                    AssetDatabase.ImportAsset(folder, ImportAssetOptions.ImportRecursive | ImportAssetOptions.ForceUpdate);
            Note("Pictures and sounds: import settings applied (sizes, 9-slice borders, compression).");
        }

        // ------------------------------------------------------------------ render pipeline (URP, Universal 3D renderer)

        private static Type FindType(string fullName)
        {
            foreach (Assembly a in AppDomain.CurrentDomain.GetAssemblies())
            {
                Type t = a.GetType(fullName, false);
                if (t != null) return t;
            }
            return null;
        }

        private static bool SetupRenderPipeline()
        {
            try
            {
                Type assetType = FindType("UnityEngine.Rendering.Universal.UniversalRenderPipelineAsset");
                Type rendererType = FindType("UnityEngine.Rendering.Universal.UniversalRendererData");
                Type baseRendererType = FindType("UnityEngine.Rendering.Universal.ScriptableRendererData");
                if (assetType == null || rendererType == null || baseRendererType == null)
                {
                    Note("WARNING: Render pipeline: the URP package was not found. The 3D look needs URP (Window > Package Manager > Universal RP).");
                    return false;
                }
                EnsureFolder(Root + "/Settings");
                var asset = AssetDatabase.LoadAssetAtPath<RenderPipelineAsset>(UrpAsset);
                // Stage 1 projects used the 2D renderer: replace it with the 3D one
                if (asset != null)
                {
                    var so0 = new SerializedObject(asset);
                    SerializedProperty list = so0.FindProperty("m_RendererDataList");
                    bool is2D = list != null && list.arraySize > 0 && list.GetArrayElementAtIndex(0).objectReferenceValue != null &&
                                list.GetArrayElementAtIndex(0).objectReferenceValue.GetType().Name == "Renderer2DData";
                    if (is2D)
                    {
                        AssetDatabase.DeleteAsset(UrpAsset);
                        asset = null;
                        Note("Render pipeline: replaced the old 2D renderer with the 3D renderer.");
                    }
                }
                if (asset == null)
                {
                    var renderer = AssetDatabase.LoadAssetAtPath<ScriptableObject>(UrpRenderer);
                    if (renderer == null)
                    {
                        renderer = ScriptableObject.CreateInstance(rendererType);
                        AssetDatabase.CreateAsset(renderer, UrpRenderer);
                    }
                    MethodInfo create = assetType.GetMethod("Create", BindingFlags.Public | BindingFlags.Static, null, new[] { baseRendererType }, null);
                    asset = (RenderPipelineAsset)create.Invoke(null, new object[] { renderer });
                    AssetDatabase.CreateAsset(asset, UrpAsset);
                }
                // soft sun shadows, 4x anti-aliasing, no HDR (the low quality mode turns shadows and MSAA down at run time)
                var so = new SerializedObject(asset);
                var missing = new List<string>();
                SetBool(so, "m_SupportsHDR", false, missing);
                SetInt(so, "m_MSAA", 4, missing);
                SetFloat(so, "m_RenderScale", 1f, missing);
                SetBool(so, "m_MainLightShadowsSupported", true, missing);
                SetInt(so, "m_MainLightShadowmapResolution", 2048, missing);
                SetFloat(so, "m_ShadowDistance", 60f, missing);
                SetInt(so, "m_ShadowCascadeCount", 1, missing);
                SetBool(so, "m_SoftShadowsSupported", true, missing);
                SetInt(so, "m_AdditionalLightsRenderingMode", 0, missing); // the game uses only the sun
                so.ApplyModifiedPropertiesWithoutUndo();
                EditorUtility.SetDirty(asset);
                if (missing.Count > 0)
                    Note("WARNING: Render pipeline: please check these by hand on " + UrpAsset + ": " + string.Join(", ", missing.ToArray()) +
                         " (wanted: HDR off, MSAA 4x, main light shadows on, soft shadows on, shadow distance 60).");

                GraphicsSettings.defaultRenderPipeline = asset;
                int current = QualitySettings.GetQualityLevel();
                for (int i = 0; i < QualitySettings.names.Length; i++)
                {
                    QualitySettings.SetQualityLevel(i, false);
                    QualitySettings.renderPipeline = asset;
                }
                QualitySettings.SetQualityLevel(current, false);
                Note("Render pipeline: URP with the Universal (3D) renderer, soft shadows and 4x anti-aliasing.");
                return true;
            }
            catch (Exception e)
            {
                Debug.LogException(e);
                Note("ERROR: Render pipeline: could not set up URP automatically (" + e.Message + "). By hand: Assets > Create > Rendering > URP Asset (with Universal Renderer), " +
                     "set it in Project Settings > Graphics and > Quality, turn on soft shadows and set MSAA to 4x.");
                return false;
            }
        }

        private static void SetBool(SerializedObject so, string name, bool v, List<string> missing)
        {
            SerializedProperty p = so.FindProperty(name);
            if (p != null && p.propertyType == SerializedPropertyType.Boolean) p.boolValue = v; else missing.Add(name);
        }

        private static void SetInt(SerializedObject so, string name, int v, List<string> missing)
        {
            SerializedProperty p = so.FindProperty(name);
            if (p == null) { missing.Add(name); return; }
            if (p.propertyType == SerializedPropertyType.Integer) p.intValue = v;
            else if (p.propertyType == SerializedPropertyType.Enum) p.intValue = v;
            else missing.Add(name);
        }

        private static void SetFloat(SerializedObject so, string name, float v, List<string> missing)
        {
            SerializedProperty p = so.FindProperty(name);
            if (p != null && p.propertyType == SerializedPropertyType.Float) p.floatValue = v; else missing.Add(name);
        }

        // ------------------------------------------------------------------ materials and fonts

        /// <summary>The 3D materials the game copies for every look (code sets colours and textures).</summary>
        private static void Setup3DMaterials(bool urp)
        {
            EnsureFolder(Root + "/Resources/Materials");
            Shader lit = urp ? Shader.Find("Universal Render Pipeline/Lit") : null;
            Shader unlit = urp ? Shader.Find("Universal Render Pipeline/Unlit") : null;
            if (lit == null) lit = Shader.Find("Standard");
            if (unlit == null) unlit = Shader.Find("Unlit/Color");
            Material m = MakeMaterial(LitMat, lit);
            m.SetFloat("_Smoothness", 0.5f);
            EditorUtility.SetDirty(m);
            Material e = MakeMaterial(LitEmissiveMat, lit);
            e.EnableKeyword("_EMISSION");                      // so the glowing version is kept in the build
            e.globalIlluminationFlags = MaterialGlobalIlluminationFlags.RealtimeEmissive;
            e.SetColor("_EmissionColor", Color.black);
            EditorUtility.SetDirty(e);
            MakeMaterial(UnlitMat, unlit);
            Note("3D materials: Lit3D, Lit3DEmissive and Unlit3D (" + lit.name + ").");
        }

        private static Material MakeMaterial(string path, Shader sh)
        {
            var m = AssetDatabase.LoadAssetAtPath<Material>(path);
            if (m == null)
            {
                m = new Material(sh);
                AssetDatabase.CreateAsset(m, path);
            }
            else if (m.shader != sh) m.shader = sh;
            EditorUtility.SetDirty(m);
            return m;
        }


        private static void SetupSpriteMaterial(bool urp)
        {
            EnsureFolder(Root + "/Resources/Materials");
            Shader sh = urp ? Shader.Find("Universal Render Pipeline/2D/Sprite-Unlit-Default") : null;
            if (sh == null) sh = Shader.Find("Sprites/Default");
            var m = AssetDatabase.LoadAssetAtPath<Material>(SpriteMat);
            if (m == null)
            {
                m = new Material(sh);
                AssetDatabase.CreateAsset(m, SpriteMat);
            }
            else m.shader = sh;
            EditorUtility.SetDirty(m);
            Note("Sprite material: " + sh.name + ".");
        }

        private static TMP_FontAsset MakeFontAsset(string ttfPath, string assetPath, string baseName)
        {
            var ttf = AssetDatabase.LoadAssetAtPath<Font>(ttfPath);
            if (ttf == null) { Note("WARNING: font file missing: " + ttfPath); return null; }
            var fa = AssetDatabase.LoadAssetAtPath<TMP_FontAsset>(assetPath);
            if (fa != null) { Note("Font " + baseName + ": already set up."); return fa; }
            fa = TMP_FontAsset.CreateFontAsset(ttf, 90, 14, GlyphRenderMode.SDFAA, 1024, 1024, AtlasPopulationMode.Dynamic, true);
            if (fa == null) { Note("WARNING: could not create the " + baseName + " font asset."); return null; }
            fa.name = baseName + " SDF";
            AssetDatabase.CreateAsset(fa, assetPath);
            if (fa.atlasTextures != null && fa.atlasTextures.Length > 0 && fa.atlasTextures[0] != null)
            {
                fa.atlasTextures[0].name = baseName + " Atlas";
                AssetDatabase.AddObjectToAsset(fa.atlasTextures[0], fa);
            }
            if (fa.material != null)
            {
                fa.material.name = baseName + " Material";
                AssetDatabase.AddObjectToAsset(fa.material, fa);
            }
            fa.TryAddCharacters("ABCDEFGHIJKLMNOPQRSTUVWXYZabcdefghijklmnopqrstuvwxyz0123456789 !?.,:;'\"-+&()/%#*<>=@");
            EditorUtility.SetDirty(fa);
            AssetDatabase.SaveAssets();
            Note("Font " + baseName + ": text asset created.");
            return fa;
        }

        /// <summary>Lilita One: titles, numbers and buttons, white with a thick dark brown outline.</summary>
        private static void SetupTitleFont()
        {
            TMP_FontAsset fa = MakeFontAsset(TitleTtf, TitleFontAsset, "LilitaOne-Regular");
            if (fa != null) MakeFontMaterial(fa, LilitaTitleMat, true);
        }

        /// <summary>Fredoka Bold: body text, and the default for any new text.</summary>
        private static void SetupFont()
        {
            TMP_FontAsset fa = MakeFontAsset(FontTtf, FontAsset, "Fredoka-Bold");
            if (fa == null) return;

            MakeFontMaterial(fa, TitleMat, true);
            MakeFontMaterial(fa, BodyMat, false);

            // make Fredoka the default font for any new text
            var settings = Resources.Load<TMP_Settings>("TMP Settings");
            if (settings != null)
            {
                var so = new SerializedObject(settings);
                SerializedProperty p = so.FindProperty("m_defaultFontAsset");
                if (p != null) { p.objectReferenceValue = fa; so.ApplyModifiedPropertiesWithoutUndo(); }
            }
        }

        private static void MakeFontMaterial(TMP_FontAsset fa, string path, bool title)
        {
            if (fa.material == null) return;
            var m = AssetDatabase.LoadAssetAtPath<Material>(path);
            if (m == null)
            {
                m = new Material(fa.material);
                AssetDatabase.CreateAsset(m, path);
            }
            else
            {
                m.shader = fa.material.shader;
                m.CopyPropertiesFromMaterial(fa.material);
            }
            if (title) GameAssets.StyleTitle(m); else GameAssets.StyleBody(m);
            EditorUtility.SetDirty(m);
        }

        // ------------------------------------------------------------------ player settings

        private static void SetupPlayerSettings()
        {
            PlayerSettings.companyName = "BlueFeral";
            PlayerSettings.productName = "Screw Club";
            if (string.IsNullOrEmpty(PlayerSettings.bundleVersion) || PlayerSettings.bundleVersion == "1.0" || PlayerSettings.bundleVersion == "0.1")
                PlayerSettings.bundleVersion = "0.1.0";
            PlayerSettings.SetApplicationIdentifier(NamedBuildTarget.Android, AppId);
            PlayerSettings.SetApplicationIdentifier(NamedBuildTarget.iOS, AppId);

            PlayerSettings.defaultInterfaceOrientation = UIOrientation.Portrait;
            PlayerSettings.allowedAutorotateToPortrait = true;
            PlayerSettings.allowedAutorotateToPortraitUpsideDown = false;
            PlayerSettings.allowedAutorotateToLandscapeLeft = false;
            PlayerSettings.allowedAutorotateToLandscapeRight = false;
            PlayerSettings.statusBarHidden = true;
            PlayerSettings.runInBackground = false;

            // Android: 64-bit (required by Google Play), IL2CPP, Android 7.1+ (API 25, the lowest Unity 6.3 accepts).
            PlayerSettings.SetScriptingBackend(NamedBuildTarget.Android, ScriptingImplementation.IL2CPP);
            PlayerSettings.Android.targetArchitectures = AndroidArchitecture.ARM64;
            PlayerSettings.Android.minSdkVersion = (AndroidSdkVersions)25;
            PlayerSettings.Android.targetSdkVersion = AndroidSdkVersions.AndroidApiLevelAuto;
            if (PlayerSettings.Android.bundleVersionCode < 1) PlayerSettings.Android.bundleVersionCode = 1;

            // iOS
            PlayerSettings.SetScriptingBackend(NamedBuildTarget.iOS, ScriptingImplementation.IL2CPP);
            PlayerSettings.iOS.targetOSVersionString = "15.0"; // the lowest Unity 6.3 accepts (it raises 13.0 to 15.0 itself)
            if (string.IsNullOrEmpty(PlayerSettings.iOS.buildNumber)) PlayerSettings.iOS.buildNumber = "1";

            PlayerSettings.SplashScreen.backgroundColor = new Color32(70, 44, 28, 255);

            var icon = AssetDatabase.LoadAssetAtPath<Texture2D>(ScrewClubImport.ArtFolder + "app_icon.png");
            if (icon != null) PlayerSettings.SetIcons(NamedBuildTarget.Unknown, new[] { icon }, IconKind.Any);
#if UNITY_ANDROID
            SetAndroidAdaptiveIcon();
#endif

            Note("Player settings: BlueFeral / Screw Club / " + AppId + ", portrait, IL2CPP, ARM64, Android 7.1+, iOS 15+.");
        }

#if UNITY_ANDROID
        /// <summary>
        /// Android 8+ adaptive icon: background (sky) and foreground (plank and screw) layers, so the launcher can
        /// crop the icon to its own shape. The foreground is shrunk to the always-visible safe zone by
        /// Tools/LogoGen/adaptive_icon.py. Older Android versions keep the single app_icon.png.
        /// Compiled only while the build target is Android (UnityEditor.Android is needed).
        /// </summary>
        private static void SetAndroidAdaptiveIcon()
        {
            var bg = AssetDatabase.LoadAssetAtPath<Texture2D>(IconsFolder + "app_icon_adaptive_background.png");
            var fg = AssetDatabase.LoadAssetAtPath<Texture2D>(IconsFolder + "app_icon_adaptive_foreground.png");
            if (bg == null || fg == null) { Note("Adaptive icon layers missing in " + IconsFolder + ": kept the single icon."); return; }

            PlatformIcon[] icons = PlayerSettings.GetPlatformIcons(NamedBuildTarget.Android, UnityEditor.Android.AndroidPlatformIconKind.Adaptive);
            foreach (PlatformIcon slot in icons)
            {
                // two layers per slot: background first, then foreground
                var layers = new Texture2D[slot.maxLayerCount];
                layers[0] = bg;
                if (layers.Length > 1) layers[1] = fg;
                slot.SetTextures(layers);
            }
            PlayerSettings.SetPlatformIcons(NamedBuildTarget.Android, UnityEditor.Android.AndroidPlatformIconKind.Adaptive, icons);
            Note("Android adaptive icon set (" + icons.Length + " sizes).");
        }
#endif

        // ------------------------------------------------------------------ scene, prefab, build list

        private static void SetupSceneAndPrefab()
        {
            if (!EditorSceneManager.SaveCurrentModifiedScenesIfUserWantsTo())
            {
                Note("Scene: skipped (you chose not to save the open scene). Run Set Up Project again to create it.");
                return;
            }
            EnsureFolder(Root + "/Scenes");
            EnsureFolder(Root + "/Prefabs");

            // GameRoot prefab: created once, kept afterwards
            var prefab = AssetDatabase.LoadAssetAtPath<GameObject>(PrefabPath);
            if (prefab == null)
            {
                var tmp = new GameObject("GameRoot");
                tmp.AddComponent<GameRoot>();
                prefab = PrefabUtility.SaveAsPrefabAsset(tmp, PrefabPath);
                UnityEngine.Object.DestroyImmediate(tmp);
            }

            // Main scene: opened and completed if it exists (manual changes are kept), created otherwise
            bool existed = File.Exists(ScenePath);
            Scene scene = existed ? EditorSceneManager.OpenScene(ScenePath)
                                  : EditorSceneManager.NewScene(NewSceneSetup.EmptyScene, NewSceneMode.Single);
            if (Camera.main == null)
            {
                var camGo = new GameObject("Main Camera");
                camGo.tag = "MainCamera";
                var cam = camGo.AddComponent<Camera>();
                cam.orthographic = false;   // the game builds a tilted 3D view (CameraRig sets the rest)
                cam.fieldOfView = 30;
                cam.nearClipPlane = 0.3f;
                cam.farClipPlane = 200;
                cam.clearFlags = CameraClearFlags.SolidColor;
                cam.backgroundColor = new Color32(70, 44, 28, 255);
                camGo.transform.position = new Vector3(0, 0, -10);
                camGo.AddComponent<AudioListener>();
            }
            if (UnityEngine.Object.FindAnyObjectByType<GameRoot>() == null)
                PrefabUtility.InstantiatePrefab(prefab, scene);

            EditorSceneManager.SaveScene(scene, ScenePath);
            EditorBuildSettings.scenes = new[] { new EditorBuildSettingsScene(ScenePath, true) };
            Note("Scene: " + ScenePath + (existed ? " checked" : " created") + " with the GameRoot prefab, and set as the only scene in the build.");
        }

        private static void EnsureFolder(string path)
        {
            if (AssetDatabase.IsValidFolder(path)) return;
            string parent = Path.GetDirectoryName(path).Replace('\\', '/');
            EnsureFolder(parent);
            AssetDatabase.CreateFolder(parent, Path.GetFileName(path));
        }
    }
}
