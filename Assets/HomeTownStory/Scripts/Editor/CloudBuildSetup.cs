#if UNITY_EDITOR
using System;
using System.IO;
using UnityEditor;
using UnityEditor.Build.Reporting;
using UnityEngine;
using HomeTownStory.Editor;

namespace HomeTownStory.EditorTools
{
    /// <summary>
    /// Pre-export hook for Unity Cloud Build ('HomeTownStory.EditorTools.CloudBuildSetup.PreExport')
    /// AND full headless APK builder for GitHub Actions / GameCI ('BuildAndroidApkCI').
    /// Runs all 12 phase setup wizards, URP pipeline/texture fixer, rounded HUD polisher,
    /// runtime button binder, and core self-tests silently.
    /// </summary>
    public static class CloudBuildSetup
    {
        private const string ReleaseScenePath = "Assets/HomeTownStory/Scenes/Phase3_KushalgarhGreybox.unity";

        public static void BuildAndroidApkCI()
        {
            PreExport();

            string outDir = "build/Android";
            Directory.CreateDirectory(outDir);
            string outPath = Path.Combine(outDir, "HomeTownStory-Fixed.apk");

            var opts = new BuildPlayerOptions
            {
                scenes = new[] { ReleaseScenePath },
                locationPathName = outPath,
                target = BuildTarget.Android,
                options = BuildOptions.None
            };

            BuildReport report = BuildPipeline.BuildPlayer(opts);
            if (report.summary.result != BuildResult.Succeeded)
            {
                Debug.LogError($"[CloudBuildSetup] BuildPlayer FAILED: {report.summary.result} ({report.summary.totalErrors} errors)");
                EditorApplication.Exit(1);
                return;
            }
            Debug.Log($"[CloudBuildSetup] BuildPlayer SUCCEEDED: {outPath} ({report.summary.totalSize} bytes)");
        }

        public static void PreExport()
        {
            Debug.Log("[CloudBuildSetup] Starting HomeTown Story V2 full build prep (Phases 1 -> 12)...");
            try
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
                Phase12ReleaseWizard.PrepareRelease();

                // Match android-main cloud target (direct installable APK)
                EditorUserBuildSettings.buildAppBundle = false;
                // Keep consistent package ID with Cloud Build target
                PlayerSettings.SetApplicationIdentifier(UnityEditor.Build.NamedBuildTarget.Android, "com.hometownstory.game");

                AssetDatabase.SaveAssets();
                CoreSelfTests.RunAllTests();
                Debug.Log("[CloudBuildSetup] HomeTown Story V2 PreExport completed cleanly!");
            }
            catch (Exception ex)
            {
                Debug.LogError("[CloudBuildSetup] PreExport FAILED: " + ex);
                throw;
            }
        }
    }
}
#endif
