#if UNITY_EDITOR
using System;
using UnityEditor;
using UnityEngine;
using HomeTownStory.Editor;

namespace HomeTownStory.EditorTools
{
    /// <summary>
    /// Exact pre-export hook configured on Unity Cloud Build target 'android-main'
    /// (HomeTownStory.EditorTools.CloudBuildSetup.PreExport).
    /// Runs all 12 phase setup wizards silently in batch mode and keeps APK output ready.
    /// </summary>
    public static class CloudBuildSetup
    {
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
