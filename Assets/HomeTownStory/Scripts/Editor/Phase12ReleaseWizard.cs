#if UNITY_EDITOR
using System.IO;
using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;
using HomeTownStory.UI;

namespace HomeTownStory.Editor
{
    /// <summary>
    /// Final Phase 12 Release & Optimization Wizard:
    /// - Wires Android AppIcon.jpg
    /// - Configures Play Store AAB settings (IL2CPP, ARM64, API 26+, ASTC, Landscape, Stripping)
    /// - Adds lightweight DebugOverlayMenu (FPS, chunks, GC mem, spawn, wanted, mission jump)
    /// - Provides one-click "Build All Phases (1 → 12)" entry point
    /// </summary>
    public static class Phase12ReleaseWizard
    {
        private const string Phase3ScenePath = "Assets/HomeTownStory/Scenes/Phase3_KushalgarhGreybox.unity";
        private const string IconPath = "Assets/HomeTownStory/Textures/AppIcon.jpg";

        [MenuItem("HomeTown Story/Phase 12/Prepare Play Store AAB Release")]
        public static void PrepareRelease()
        {
            if (File.Exists(Phase3ScenePath))
            {
                EditorSceneManager.OpenScene(Phase3ScenePath, OpenSceneMode.Single);
                var managers = GameObject.Find("_Managers") ?? new GameObject("_Managers");
                var player = GameObject.Find("Player_Veer");
                var dbg = managers.GetComponent<DebugOverlayMenu>() ?? managers.AddComponent<DebugOverlayMenu>();
                dbg.Configure(player != null ? player.transform : null);

                // Permanently fix pink URP shaders, textures, button layout, and touch input!
                UrpPipelineAndTextureFixer.ApplyAll();
                HudLayoutPolisher.Polish();

                EditorSceneManager.SaveScene(EditorSceneManager.GetActiveScene(), Phase3ScenePath);

                // Register release scene cleanly in Build Settings
                EditorBuildSettings.scenes = new[]
                {
                    new EditorBuildSettingsScene(Phase3ScenePath, true)
                };
            }

            // Android Play Store Production Settings (Section 1 & 16)
            PlayerSettings.companyName = "HomeTownStudio";
            PlayerSettings.productName = "HomeTown Story";
            PlayerSettings.bundleVersion = "1.0.0";
            PlayerSettings.Android.bundleVersionCode = 1;
            PlayerSettings.SetApplicationIdentifier(BuildTargetGroup.Android, "com.hometownstudio.hometownstory");
            PlayerSettings.SetScriptingBackend(BuildTargetGroup.Android, ScriptingImplementation.IL2CPP);
            PlayerSettings.Android.targetArchitectures = AndroidArchitecture.ARM64;
            PlayerSettings.Android.minSdkVersion = AndroidSdkVersions.AndroidApiLevel26;
            PlayerSettings.Android.targetSdkVersion = AndroidSdkVersions.AndroidApiLevelAuto;
            PlayerSettings.SetManagedStrippingLevel(BuildTargetGroup.Android, ManagedStrippingLevel.Medium);
            EditorUserBuildSettings.buildAppBundle = true;
            EditorUserBuildSettings.androidBuildSubtarget = MobileTextureSubtarget.ASTC;

            // Landscape Lock
            PlayerSettings.defaultInterfaceOrientation = UIOrientation.AutoRotation;
            PlayerSettings.allowedAutorotateToPortrait = false;
            PlayerSettings.allowedAutorotateToPortraitUpsideDown = false;
            PlayerSettings.allowedAutorotateToLandscapeLeft = true;
            PlayerSettings.allowedAutorotateToLandscapeRight = true;

            // Wire Uploaded Launcher Icon if present
            AssetDatabase.Refresh();
            var iconTex = AssetDatabase.LoadAssetAtPath<Texture2D>(IconPath);
            if (iconTex != null)
            {
                PlayerSettings.SetIconsForTargetGroup(BuildTargetGroup.Unknown, new[] { iconTex });
                PlayerSettings.SetIconsForTargetGroup(BuildTargetGroup.Android, new[] { iconTex });
            }

            AssetDatabase.SaveAssets();
            if (!Application.isBatchMode) EditorUtility.DisplayDialog(
                "HomeTown Story — Release Ready!",
                "Play Store AAB settings configured:\n• Package: com.hometownstudio.hometownstory (v1.0.0)\n• Backend: IL2CPP • ARM64 • API 26+\n• Textures: ASTC • Stripping: Medium\n• Output: Google Play App Bundle (.aab)\n• Launcher Icon: " + (iconTex != null ? "AppIcon.jpg applied" : "Not found") + "\n• Debug Overlay (DBG button) added.\n\nNext: Run 'HomeTown Story → Phase 12 → Run Core Logic Self-Tests', then File → Build Profiles → Android → Build.",
                "OK");
        }

        [MenuItem("HomeTown Story/Build All Phases (1 → 12)")]
        public static void BuildAllPhases()
        {
            Phase1SetupWizard.BuildPhase1Scene();
            Phase2SetupWizard.BuildPhase2Content();
            Phase3SetupWizard.BuildPhase3Kushalgarh();
            Phase4SetupWizard.BuildPhase4();
            Phase5SetupWizard.BuildPhase5Combat();
            Phase6SetupWizard.BuildPhase6();
            Phase7SetupWizard.BuildPhase7();
            Phase8SetupWizard.BuildPhase8();
            Phase9SetupWizard.BuildPhase9Fleet();
            Phase10SetupWizard.BuildPhase10();
            Phase11SetupWizard.BuildPhase11();
            PrepareRelease();
        }
    }
}
#endif
