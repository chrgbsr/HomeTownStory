#if UNITY_EDITOR
using System.Collections.Generic;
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
    /// - Creates & assigns a mobile-ready URP Pipeline Asset across ALL quality tiers
    /// - Creates Resources/BaseMaterials/* AND registers core URP/UI/Skybox shaders in
    ///   GraphicsSettings Always Included Shaders so Android IL2CPP NEVER strips them!
    /// - Generates the Kushalgarh Phase 1 Town Pack & TownPackRegistry
    /// - Builds Assets/Scenes/MainScene.unity with GameBootstrap wired
    /// - Enforces Android Landscape, IL2CPP, ARM64, API 25+, and bundle ID
    /// </summary>
    public static class CloudBuildSetup
    {
        public const string ScenePath = "Assets/Scenes/MainScene.unity";
        public const string UrpAssetPath = "Assets/Settings/HomeTownURP.asset";
        public const string RendererAssetPath = "Assets/Settings/HomeTownURPRenderer.asset";
        public const string BaseMatDir = "Assets/Resources/BaseMaterials";

        [MenuItem("Tools/HomeTown Story/Setup Main Scene (Cloud Build)")]
        public static void SetupProject()
        {
            Debug.Log("[CloudBuildSetup] Running automated Phase 1 project setup...");
            EnsureFolder("Assets", "Settings");
            EnsureFolder("Assets", "Scenes");
            EnsureFolder("Assets", "Data");
            EnsureFolder("Assets/Data", "TownPacks");
            EnsureFolder("Assets", "Resources");
            EnsureFolder("Assets/Resources", "BaseMaterials");

            EnsureAndroidPlayerSettings();
            EnsureAndroidAppIcon();
            EnsureUrpPipelineAsset();
            EnsureIncludedShadersAndBaseMaterials();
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
            PlayerSettings.bundleVersion = "1.4.0";
            PlayerSettings.Android.bundleVersionCode = 11;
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

        private static void EnsureAndroidAppIcon()
        {
            const string iconPath = "Assets/Icons/app_icon.png";
            var importer = AssetImporter.GetAtPath(iconPath) as TextureImporter;
            if (importer != null)
            {
                importer.textureType = TextureImporterType.Default;
                importer.alphaIsTransparency = true;
                importer.mipmapEnabled = false;
                importer.maxTextureSize = 512;
                importer.textureCompression = TextureImporterCompression.Uncompressed;
                importer.SaveAndReimport();
            }

            var iconTex = AssetDatabase.LoadAssetAtPath<Texture2D>(iconPath);
            if (iconTex == null)
            {
                Debug.LogWarning($"[CloudBuildSetup] App icon not found at {iconPath}");
                return;
            }

            // Set as Default Icon (fallback for every launcher slot)
            PlayerSettings.SetIcons(UnityEditor.Build.NamedBuildTarget.Unknown, new[] { iconTex }, IconKind.Any);

            // Set all Android icon kinds (Legacy, Round, Adaptive)
            var target = UnityEditor.Build.NamedBuildTarget.Android;
            foreach (var kind in PlayerSettings.GetSupportedIconKinds(target))
            {
                var slots = PlayerSettings.GetPlatformIcons(target, kind);
                if (slots == null || slots.Length == 0) continue;
                foreach (var slot in slots)
                {
                    if (slot.maxLayerCount >= 2)
                        slot.SetTextures(iconTex, iconTex);
                    else
                        slot.SetTextures(iconTex);
                }
                PlayerSettings.SetPlatformIcons(target, kind, slots);
            }
            Debug.Log($"[CloudBuildSetup] Assigned Android App Icon from {iconPath} (Default + Android Legacy/Round/Adaptive)");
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
            int prevLevel = QualitySettings.GetQualityLevel();
            int count = QualitySettings.names.Length;
            for (int i = 0; i < count; i++)
            {
                QualitySettings.SetQualityLevel(i, false);
                QualitySettings.renderPipeline = urp;
            }
            QualitySettings.SetQualityLevel(prevLevel, false);
        }

        private static void EnsureIncludedShadersAndBaseMaterials()
        {
            string[] requiredShaders =
            {
                "Universal Render Pipeline/Simple Lit",
                "Universal Render Pipeline/Lit",
                "Universal Render Pipeline/Unlit",
                "Skybox/Procedural",
                "UI/Default",
                "Sprites/Default"
            };

            // Save template materials into Assets/Resources/BaseMaterials so Unity ALWAYS bundles their shaders
            CreateTemplateMaterial($"{BaseMatDir}/SimpleLit.mat", "Universal Render Pipeline/Simple Lit", Palette.WallCream);
            CreateTemplateMaterial($"{BaseMatDir}/Lit.mat", "Universal Render Pipeline/Lit", Palette.WallCream);
            CreateTemplateMaterial($"{BaseMatDir}/Unlit.mat", "Universal Render Pipeline/Unlit", Palette.WallCream);
            CreateTemplateMaterial($"{BaseMatDir}/ProceduralSky.mat", "Skybox/Procedural", Palette.SkyTop);
            CreateTemplateMaterial($"{BaseMatDir}/UIDefault.mat", "UI/Default", Palette.TextPrimary);

            // Also add them directly to GraphicsSettings.m_AlwaysIncludedShaders
            var graphicsSettings = AssetDatabase.LoadAllAssetsAtPath("ProjectSettings/GraphicsSettings.asset");
            if (graphicsSettings != null && graphicsSettings.Length > 0)
            {
                var so = new SerializedObject(graphicsSettings[0]);
                var prop = so.FindProperty("m_AlwaysIncludedShaders");
                if (prop != null && prop.isArray)
                {
                    var existingNames = new HashSet<string>();
                    for (int i = 0; i < prop.arraySize; i++)
                    {
                        var el = prop.GetArrayElementAtIndex(i).objectReferenceValue as Shader;
                        if (el != null) existingNames.Add(el.name);
                    }

                    foreach (var shName in requiredShaders)
                    {
                        if (existingNames.Contains(shName)) continue;
                        var sh = Shader.Find(shName);
                        if (sh == null) continue;
                        int idx = prop.arraySize;
                        prop.InsertArrayElementAtIndex(idx);
                        prop.GetArrayElementAtIndex(idx).objectReferenceValue = sh;
                        Debug.Log($"[CloudBuildSetup] Added Always Included Shader: {shName}");
                    }
                    so.ApplyModifiedPropertiesWithoutUndo();
                }
            }
        }

        private static void CreateTemplateMaterial(string assetPath, string shaderName, Color baseColor)
        {
            var sh = Shader.Find(shaderName);
            if (sh == null)
            {
                Debug.LogWarning($"[CloudBuildSetup] Shader not found during setup: {shaderName}");
                return;
            }

            var existing = AssetDatabase.LoadAssetAtPath<Material>(assetPath);
            if (existing != null)
            {
                existing.shader = sh;
                EditorUtility.SetDirty(existing);
                return;
            }

            var mat = new Material(sh);
            mat.color = baseColor;
            if (mat.HasProperty("_BaseColor")) mat.SetColor("_BaseColor", baseColor);
            if (mat.HasProperty("_SkyTint")) mat.SetColor("_SkyTint", Palette.SkyTop);
            if (mat.HasProperty("_GroundColor")) mat.SetColor("_GroundColor", Palette.SkyHorizon);
            mat.enableInstancing = true;
            AssetDatabase.CreateAsset(mat, assetPath);
            Debug.Log($"[CloudBuildSetup] Created template material: {assetPath} ({shaderName})");
        }

        private static void BuildMainScene(TownPackRegistry registry)
        {
            Scene scene = EditorSceneManager.NewScene(NewSceneSetup.EmptyScene, NewSceneMode.Single);

            // Main camera
            var camGo = new GameObject("Main Camera");
            camGo.tag = "MainCamera";
            camGo.transform.position = new Vector3(0f, 3.5f, -20f);
            var cam = camGo.AddComponent<Camera>();
            cam.clearFlags = CameraClearFlags.SolidColor;
            cam.backgroundColor = Palette.SkyTop;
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
            boot.alwaysShowCustomizationOnBoot = false;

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
