// Screw Club - command-line setup and builds (no Unity windows needed).
//
//   Unity -batchmode -quit -projectPath ScrewClub -executeMethod ScrewClub.EditorTools.CIBuild.Setup
//   Unity -batchmode -quit -projectPath ScrewClub -executeMethod ScrewClub.EditorTools.CIBuild.BuildAndroid [-out Builds/ScrewClub.apk] [-emulator] [-development]
//   Unity -batchmode -buildTarget iOS -projectPath ScrewClub -executeMethod ScrewClub.EditorTools.CIBuild.BuildIOS [-out Builds/iOS/ScrewClub_Xcode] [-development]
//
// BuildIOS only exports the Xcode project; the app itself is built, signed and sent to TestFlight from Xcode on a Mac.
// -emulator also adds x86_64 so the APK runs on the Android emulator. Store builds stay ARM64 only.
// Signing: without the SC_KEYSTORE* environment variables the APK is signed with Unity's debug key
// (fine for testing, not for Google Play).

using System;
using System.IO;
using UnityEditor;
using UnityEditor.Build;
using UnityEditor.Build.Reporting;
using UnityEngine;

namespace ScrewClub.EditorTools
{
    public static class CIBuild
    {
        public static void Setup()
        {
            SetupProject.RunBatch();
            AssetDatabase.SaveAssets();
        }

        public static void BuildAndroid()
        {
            string output = Arg("-out", "Builds/Android/ScrewClub.apk");
            bool emulator = HasArg("-emulator");
            bool development = HasArg("-development"); // enables the hidden test panel
            Directory.CreateDirectory(Path.GetDirectoryName(Path.GetFullPath(output)));

            if (EditorUserBuildSettings.activeBuildTarget != BuildTarget.Android)
                EditorUserBuildSettings.SwitchActiveBuildTarget(BuildTargetGroup.Android, BuildTarget.Android);

            EditorUserBuildSettings.buildAppBundle = output.EndsWith(".aab", StringComparison.OrdinalIgnoreCase);
            PlayerSettings.SetScriptingBackend(NamedBuildTarget.Android, ScriptingImplementation.IL2CPP);
            PlayerSettings.Android.targetArchitectures = emulator
                ? AndroidArchitecture.ARM64 | AndroidArchitecture.X86_64
                : AndroidArchitecture.ARM64;

            string ks = Environment.GetEnvironmentVariable("SC_KEYSTORE");
            if (!string.IsNullOrEmpty(ks) && File.Exists(ks))
            {
                PlayerSettings.Android.useCustomKeystore = true;
                PlayerSettings.Android.keystoreName = ks;
                PlayerSettings.Android.keystorePass = Environment.GetEnvironmentVariable("SC_KEYSTORE_PASS");
                PlayerSettings.Android.keyaliasName = Environment.GetEnvironmentVariable("SC_KEY_ALIAS");
                PlayerSettings.Android.keyaliasPass = Environment.GetEnvironmentVariable("SC_KEY_PASS");
            }
            else PlayerSettings.Android.useCustomKeystore = false;

            var options = new BuildPlayerOptions
            {
                scenes = new[] { SetupProject.ScenePath },
                locationPathName = output,
                target = BuildTarget.Android,
                targetGroup = BuildTargetGroup.Android,
                options = development ? BuildOptions.Development : BuildOptions.None
            };
            BuildReport report = BuildPipeline.BuildPlayer(options);
            // the emulator build must not leave x86_64 in the saved settings (Editor and store builds are ARM64 only)
            if (emulator) PlayerSettings.Android.targetArchitectures = AndroidArchitecture.ARM64;
            BuildSummary s = report.summary;
            Debug.Log("Screw Club build: " + s.result + ", " + s.totalErrors + " errors, " + (s.totalSize / (1024 * 1024)) + " MB, " + s.totalTime + " -> " + output);
            if (Application.isBatchMode) EditorApplication.Exit(s.result == BuildResult.Succeeded ? 0 : 1);
        }

        /// <summary>
        /// Exports the iOS Xcode project (works on Windows, Linux and macOS; building and signing the app then needs a
        /// Mac with Xcode). Start Unity with -buildTarget iOS, or the first run switches the platform (slow).
        /// </summary>
        public static void BuildIOS()
        {
            string output = Arg("-out", "Builds/iOS/ScrewClub_Xcode");
            bool development = HasArg("-development");
            Directory.CreateDirectory(Path.GetFullPath(output));

            if (EditorUserBuildSettings.activeBuildTarget != BuildTarget.iOS)
                EditorUserBuildSettings.SwitchActiveBuildTarget(BuildTargetGroup.iOS, BuildTarget.iOS);
            PlayerSettings.SetScriptingBackend(NamedBuildTarget.iOS, ScriptingImplementation.IL2CPP);

            var options = new BuildPlayerOptions
            {
                scenes = new[] { SetupProject.ScenePath },
                locationPathName = output,
                target = BuildTarget.iOS,
                targetGroup = BuildTargetGroup.iOS,
                options = development ? BuildOptions.Development : BuildOptions.None
            };
            BuildReport report = BuildPipeline.BuildPlayer(options);
            BuildSummary s = report.summary;
            Debug.Log("Screw Club iOS export: " + s.result + ", " + s.totalErrors + " errors, " + s.totalTime + " -> " + output);
            if (Application.isBatchMode) EditorApplication.Exit(s.result == BuildResult.Succeeded ? 0 : 1);
        }

        private static string Arg(string name, string fallback)
        {
            string[] a = Environment.GetCommandLineArgs();
            for (int i = 0; i < a.Length - 1; i++) if (a[i] == name) return a[i + 1];
            return fallback;
        }

        private static bool HasArg(string name)
        {
            return Array.IndexOf(Environment.GetCommandLineArgs(), name) >= 0;
        }
    }
}
