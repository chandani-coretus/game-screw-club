// Screw Club - "Screw Club > Set Up Project".
// One click prepares a freshly opened project: text system resources, font, render pipeline,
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
        public const string UrpRenderer = Root + "/Settings/ScrewClub2DRenderer.asset";
        public const string AppId = "com.blueferal.screwclub";
        public const string ExpectedUnity = "6000.3";

        private static readonly List<string> Log = new List<string>();
        private static bool _waitingForTmp;

        [MenuItem("Screw Club/Set Up Project", false, 0)]
        public static void Run()
        {
            Log.Clear();
            if (!Application.unityVersion.StartsWith(ExpectedUnity))
                Note("WARNING: this project is made for Unity " + ExpectedUnity + " (6000.3.31f1). You are using " + Application.unityVersion + ".");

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
            Step("Sprite material...", 0.4f, delegate { SetupSpriteMaterial(urp); });
            Step("Font...", 0.5f, delegate { SetupFont(); });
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
            foreach (string folder in new[] { ScrewClubImport.ArtFolder.TrimEnd('/'), ScrewClubImport.AudioFolder.TrimEnd('/') })
                if (AssetDatabase.IsValidFolder(folder))
                    AssetDatabase.ImportAsset(folder, ImportAssetOptions.ImportRecursive | ImportAssetOptions.ForceUpdate);
            Note("Pictures and sounds: import settings applied (sizes, 9-slice borders, compression).");
        }

        // ------------------------------------------------------------------ render pipeline (URP 2D)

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
                Type rendererType = FindType("UnityEngine.Rendering.Universal.Renderer2DData");
                Type baseRendererType = FindType("UnityEngine.Rendering.Universal.ScriptableRendererData");
                if (assetType == null || rendererType == null || baseRendererType == null)
                {
                    Note("Render pipeline: URP package not found - using the built-in renderer (the game still works).");
                    return false;
                }
                EnsureFolder(Root + "/Settings");
                var asset = AssetDatabase.LoadAssetAtPath<RenderPipelineAsset>(UrpAsset);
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
                    SetProp(asset, "supportsHDR", false);
                    SetProp(asset, "msaaSampleCount", 1);
                    EditorUtility.SetDirty(asset);
                }
                GraphicsSettings.defaultRenderPipeline = asset;
                int current = QualitySettings.GetQualityLevel();
                for (int i = 0; i < QualitySettings.names.Length; i++)
                {
                    QualitySettings.SetQualityLevel(i, false);
                    QualitySettings.renderPipeline = asset;
                }
                QualitySettings.SetQualityLevel(current, false);
                Note("Render pipeline: URP with the 2D renderer is active.");
                return true;
            }
            catch (Exception e)
            {
                Debug.LogException(e);
                Note("Render pipeline: could not create the URP asset automatically (" + e.Message + "). The game still works with the built-in renderer. " +
                     "To use URP: Assets > Create > Rendering > URP Asset (with 2D Renderer), then set it in Project Settings > Graphics and > Quality.");
                return false;
            }
        }

        private static void SetProp(object o, string name, object value)
        {
            PropertyInfo p = o.GetType().GetProperty(name, BindingFlags.Public | BindingFlags.Instance);
            if (p != null && p.CanWrite) { try { p.SetValue(o, value, null); } catch (Exception) { } }
        }

        // ------------------------------------------------------------------ materials and font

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

        private static void SetupFont()
        {
            var ttf = AssetDatabase.LoadAssetAtPath<Font>(FontTtf);
            if (ttf == null) { Note("WARNING: font file missing: " + FontTtf); return; }
            var fa = AssetDatabase.LoadAssetAtPath<TMP_FontAsset>(FontAsset);
            if (fa == null)
            {
                fa = TMP_FontAsset.CreateFontAsset(ttf, 90, 14, GlyphRenderMode.SDFAA, 1024, 1024, AtlasPopulationMode.Dynamic, true);
                if (fa == null) { Note("WARNING: could not create the font asset."); return; }
                fa.name = "Fredoka-Bold SDF";
                AssetDatabase.CreateAsset(fa, FontAsset);
                if (fa.atlasTextures != null && fa.atlasTextures.Length > 0 && fa.atlasTextures[0] != null)
                {
                    fa.atlasTextures[0].name = "Fredoka-Bold Atlas";
                    AssetDatabase.AddObjectToAsset(fa.atlasTextures[0], fa);
                }
                if (fa.material != null)
                {
                    fa.material.name = "Fredoka-Bold Material";
                    AssetDatabase.AddObjectToAsset(fa.material, fa);
                }
                fa.TryAddCharacters("ABCDEFGHIJKLMNOPQRSTUVWXYZabcdefghijklmnopqrstuvwxyz0123456789 !?.,:;'\"-+&()/%#*<>=@");
                EditorUtility.SetDirty(fa);
                AssetDatabase.SaveAssets();
                Note("Font: Fredoka Bold text asset created.");
            }
            else Note("Font: already set up.");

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

            // Android: 64-bit (required by Google Play), IL2CPP, Android 7.0+.
            PlayerSettings.SetScriptingBackend(NamedBuildTarget.Android, ScriptingImplementation.IL2CPP);
            PlayerSettings.Android.targetArchitectures = AndroidArchitecture.ARM64;
            PlayerSettings.Android.minSdkVersion = (AndroidSdkVersions)24;
            PlayerSettings.Android.targetSdkVersion = AndroidSdkVersions.AndroidApiLevelAuto;
            if (PlayerSettings.Android.bundleVersionCode < 1) PlayerSettings.Android.bundleVersionCode = 1;

            // iOS
            PlayerSettings.SetScriptingBackend(NamedBuildTarget.iOS, ScriptingImplementation.IL2CPP);
            PlayerSettings.iOS.targetOSVersionString = "13.0";
            if (string.IsNullOrEmpty(PlayerSettings.iOS.buildNumber)) PlayerSettings.iOS.buildNumber = "1";

            PlayerSettings.SplashScreen.backgroundColor = new Color32(70, 44, 28, 255);

            var icon = AssetDatabase.LoadAssetAtPath<Texture2D>(ScrewClubImport.ArtFolder + "app_icon.png");
            if (icon != null) PlayerSettings.SetIcons(NamedBuildTarget.Unknown, new[] { icon }, IconKind.Any);

            Note("Player settings: BlueFeral / Screw Club / " + AppId + ", portrait, IL2CPP, ARM64, Android 7.0+, iOS 13+.");
        }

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
                cam.orthographic = true;
                cam.orthographicSize = 8;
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
