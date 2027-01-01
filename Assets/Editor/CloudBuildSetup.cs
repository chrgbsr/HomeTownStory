#if UNITY_EDITOR
using System.IO;
using HomeTownStory.Core;
using HomeTownStory.TownSystem;
using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;
using UnityEngine.Rendering;
using UnityEngine.Rendering.Universal;
using UnityEngine.SceneManagement;

namespace HomeTownStory.EditorTools
{
    /// <summary>
    /// Zero-local-Editor setup hook for Unity Build Automation (Cloud Build).
    /// Runs automatically before Android export in Cloud Build, and can also be
    /// triggered manually via Tools > HomeTown Story > Setup Main Scene (Cloud Build).
    /// - Creates & assigns a mobile-ready URP Pipeline Asset (no pink materials!)
    /// - Generates the Kushalgarh Phase 1 Town Pack & TownPackRegistry
    /// - Builds Assets/Scenes/MainScene.unity with GameBootstrap wired
    /// - Enforces Android Landscape, IL2CPP, ARM64, and bundle ID
    /// </summary>
    public static class CloudBuildSetup
    {
        public const string ScenePath = "Assets/Scenes/MainScene.unity";
        public const string UrpAssetPath = "Assets/Settings/HomeTownURP.asset";
        public const string RendererAssetPath = "Assets/Settings/HomeTownURPRenderer.asset";

        [MenuItem("Tools/HomeTown Story/Setup Main Scene (Cloud Build)")]
        public static void SetupProject()
        {
            Debug.Log("[CloudBuildSetup] Running automated Phase 1 project setup...");
            EnsureFolder("Assets", "Settings");
            EnsureFolder("Assets", "Scenes");
            EnsureFolder("Assets", "Data");
            EnsureFolder("Assets/Data", "TownPacks");

            EnsureAndroidPlayerSettings();
            EnsureUrpPipelineAsset();
            TownPackRegistry registry = TownPackCreatorWindow.CreateKushalgarhPhase1PackStatic();
            BuildMainScene(registry);

            AssetDatabase.SaveAssets();
            AssetDatabase.Refresh();
            Debug.Log("[CloudBuildSetup] Automated Phase 1 setup complete!");
        }

#if UNITY_CLOUD_BUILD
        public static void PreExport(UnityEngine.CloudBuild.BuildManifestObject manifest)
        {
            SetupProject();
        }
#else
        public static void PreExport()
        {
            SetupProject();
        }
#endif

        private static void EnsureAndroidPlayerSettings()
        {
            PlayerSettings.companyName = "HomeTownStory";
            PlayerSettings.productName = "HomeTown Story";
            PlayerSettings.SetApplicationIdentifier(UnityEditor.Build.NamedBuildTarget.Android, "com.hometownstory.game");
            PlayerSettings.defaultInterfaceOrientation = UIOrientation.LandscapeLeft;
            PlayerSettings.allowedAutorotateToPortrait = false;
            PlayerSettings.allowedAutorotateToPortraitUpsideDown = false;
            PlayerSettings.allowedAutorotateToLandscapeLeft = true;
            PlayerSettings.allowedAutorotateToLandscapeRight = true;
            PlayerSettings.SetScriptingBackend(UnityEditor.Build.NamedBuildTarget.Android, ScriptingImplementation.IL2CPP);
            PlayerSettings.Android.targetArchitectures = AndroidArchitecture.ARM64;
            PlayerSettings.Android.minSdkVersion = AndroidSdkVersions.AndroidApiLevel25;
            PlayerSettings.colorSpace = ColorSpace.Linear;
        }

        private static void EnsureUrpPipelineAsset()
        {
            var urp = AssetDatabase.LoadAssetAtPath<UniversalRenderPipelineAsset>(UrpAssetPath);
            if (urp == null)
            {
                var rendererData = ScriptableObject.CreateInstance<UniversalRendererData>();
                AssetDatabase.CreateAsset(rendererData, RendererAssetPath);

                urp = UniversalRenderPipelineAsset.Create(rendererData);
                urp.shadowDistance = 45f;
                urp.renderScale = 0.90f;
                urp.msaaSampleCount = 2;
                AssetDatabase.CreateAsset(urp, UrpAssetPath);
            }

            GraphicsSettings.defaultRenderPipeline = urp;
            // Also ensure QualitySettings for all tiers keep the URP asset and safe Android defaults
            int prevLevel = QualitySettings.GetQualityLevel();
            int count = QualitySettings.names.Length;
            for (int i = 0; i < count; i++)
            {
                QualitySettings.SetQualityLevel(i, false);
                QualitySettings.renderPipeline = urp;
            }
            QualitySettings.SetQualityLevel(prevLevel, false);
        }

        private static void BuildMainScene(TownPackRegistry registry)
        {
            Scene scene = EditorSceneManager.NewScene(NewSceneSetup.EmptyScene, NewSceneMode.Single);

            // Main camera
            var camGo = new GameObject("Main Camera");
            camGo.tag = "MainCamera";
            camGo.transform.position = new Vector3(0f, 3.5f, -20f);
            var cam = camGo.AddComponent<Camera>();
            cam.clearFlags = CameraClearFlags.Skybox;
            cam.nearClipPlane = 0.15f;
            cam.farClipPlane = 260f;
            camGo.AddComponent<AudioListener>();

            // Warm Rajasthan directional sun
            var sunGo = new GameObject("SunLight_Directional");
            var light = sunGo.AddComponent<Light>();
            light.type = LightType.Directional;
            light.color = Palette.SunWarm;
            light.intensity = 1.35f;
            light.shadows = LightShadows.Soft;
            sunGo.transform.rotation = Quaternion.Euler(42f, -35f, 0f);

            // Root bootstrap wired to TownPackRegistry
            var bootGo = new GameObject("GameBootstrap");
            var boot = bootGo.AddComponent<GameBootstrap>();
            boot.townRegistry = registry;
            boot.alwaysShowCustomizationOnBoot = true;

            EditorSceneManager.SaveScene(scene, ScenePath);

            EditorBuildSettings.scenes = new[]
            {
                new EditorBuildSettingsScene(ScenePath, true)
            };
        }

        private static void EnsureFolder(string parent, string child)
        {
            string full = $"{parent}/{child}";
            if (!AssetDatabase.IsValidFolder(full))
                AssetDatabase.CreateFolder(parent, child);
        }
    }
}
#endif
