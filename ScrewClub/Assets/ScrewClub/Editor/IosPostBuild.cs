// Screw Club - after an iOS build: adds the Sign in with Apple capability (entitlement) and links
// AuthenticationServices (used by Plugins/iOS/ScrewClubAuth.mm), so no manual Xcode steps are needed.
// Compiled only while the build target is iOS (UnityEditor.iOS.Xcode exists only then).

#if UNITY_IOS
using System.IO;
using UnityEditor;
using UnityEditor.Callbacks;
using UnityEditor.iOS.Xcode;

namespace ScrewClub.EditorTools
{
    public static class IosPostBuild
    {
        [PostProcessBuild(100)]
        public static void OnPostprocessBuild(BuildTarget target, string path)
        {
            if (target != BuildTarget.iOS) return;

            string pbxPath = PBXProject.GetPBXProjectPath(path);
            var pbx = new PBXProject();
            pbx.ReadFromFile(pbxPath);
            string mainGuid = pbx.GetUnityMainTargetGuid();
            string frameworkGuid = pbx.GetUnityFrameworkTargetGuid();
            pbx.AddFrameworkToProject(frameworkGuid, "AuthenticationServices.framework", false);
            string entitlements = pbx.GetBuildPropertyForAnyConfig(mainGuid, "CODE_SIGN_ENTITLEMENTS");
            pbx.WriteToFile(pbxPath);

            if (string.IsNullOrEmpty(entitlements)) entitlements = "Unity-iPhone/ScrewClub.entitlements";
            var caps = new ProjectCapabilityManager(pbxPath, entitlements, targetGuid: mainGuid);
            caps.AddSignInWithApple();
            caps.WriteToFile();

            UnityEngine.Debug.Log("Screw Club iOS: Sign in with Apple capability and AuthenticationServices added (" + Path.GetFileName(path) + ").");
        }
    }
}
#endif
