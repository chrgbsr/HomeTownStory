#if UNITY_EDITOR
using System.IO;
using UnityEditor;
using UnityEngine;
using UnityEngine.Rendering;
using UnityEngine.Rendering.Universal;

namespace HomeTownStory.Editor
{
    /// <summary>
    /// Permanently eliminates solid-pink/magenta URP fallback rendering in Android builds:
    /// - Creates & assigns a real UniversalRenderPipelineAsset + RendererData
    /// - Writes it to GraphicsSettings.defaultRenderPipeline and every QualitySettings level
    /// - Generates crisp procedural PNG textures for terrain, asphalt, dirt, and buildings
    /// - Rebinds all materials under Assets/HomeTownStory/Materials to safe URP/Simple Lit
    /// </summary>
    public static class UrpPipelineAndTextureFixer
    {
        private const string SettingsDir = "Assets/HomeTownStory/Settings";
        private const string TexDir = "Assets/HomeTownStory/Textures";
        private const string MatDir = "Assets/HomeTownStory/Materials";
        private const string AssetPath = SettingsDir + "/HomeTownURP.asset";
        private const string RendererPath = SettingsDir + "/HomeTownURPRenderer.asset";

        [MenuItem("HomeTown Story/Fixes/Apply URP Pipeline & Textures (Fix Pink)")]
        public static void ApplyAll()
        {
            Directory.CreateDirectory(SettingsDir);
            Directory.CreateDirectory(TexDir);
            Directory.CreateDirectory(MatDir);

            // 1. Ensure a real URP Pipeline Asset & RendererData exist and are assigned globally!
            var pipeline = AssetDatabase.LoadAssetAtPath<UniversalRenderPipelineAsset>(AssetPath);
            if (pipeline == null)
            {
                var rendererData = AssetDatabase.LoadAssetAtPath<UniversalRendererData>(RendererPath);
                if (rendererData == null)
                {
                    rendererData = ScriptableObject.CreateInstance<UniversalRendererData>();
                    AssetDatabase.CreateAsset(rendererData, RendererPath);
                }

                pipeline = UniversalRenderPipelineAsset.Create(rendererData);
                pipeline.name = "HomeTownURP";
                pipeline.shadowDistance = 65f;
                pipeline.renderScale = 0.85f;
                pipeline.msaaSampleCount = 1;
                pipeline.supportsHDR = false;
                AssetDatabase.CreateAsset(pipeline, AssetPath);
            }

            GraphicsSettings.defaultRenderPipeline = pipeline;
            int qCount = QualitySettings.names.Length;
            for (int i = 0; i < qCount; i++)
            {
                QualitySettings.SetQualityLevel(i, false);
                QualitySettings.renderPipeline = pipeline;
            }
            QualitySettings.SetQualityLevel(Mathf.Min(1, qCount - 1), false);

            // 2. Restrict Android to OpenGLES3 only (prevents slow duplicate Vulkan shader compile & pink fallbacks)
            PlayerSettings.SetUseDefaultGraphicsAPIs(BuildTarget.Android, false);
            PlayerSettings.SetGraphicsAPIs(BuildTarget.Android, new[] { GraphicsDeviceType.OpenGLES3 });

            // 3. Generate real seamless procedural PNG textures
            var terrainTex = CreateOrLoadTexture(TexDir + "/Tex_Terrain.png", 256, MakeTerrainPixel);
            var asphaltTex = CreateOrLoadTexture(TexDir + "/Tex_Asphalt.png", 256, MakeAsphaltPixel);
            var dirtTex = CreateOrLoadTexture(TexDir + "/Tex_Dirt.png", 256, MakeDirtPixel);
            var facadeTex = CreateOrLoadTexture(TexDir + "/Tex_Facade.png", 256, MakeFacadePixel);
            var groundGridTex = CreateOrLoadTexture(TexDir + "/Tex_GroundGrid.png", 256, MakeGridPixel);

            // 4. Repair EVERY material in Assets/HomeTownStory/Materials so NONE can ever render magenta!
            Shader safeLit = Shader.Find("Universal Render Pipeline/Simple Lit")
                          ?? Shader.Find("Universal Render Pipeline/Lit")
                          ?? Shader.Find("Standard");

            foreach (var file in Directory.GetFiles(MatDir, "*.mat"))
            {
                string assetPath = file.Replace('\\', '/');
                var mat = AssetDatabase.LoadAssetAtPath<Material>(assetPath);
                if (mat == null) continue;

                // Preserve base color while switching to mobile-safe URP/Simple Lit
                Color col = Color.white;
                if (mat.HasProperty("_BaseColor")) col = mat.GetColor("_BaseColor");
                else if (mat.HasProperty("_Color")) col = mat.GetColor("_Color");

                if (mat.shader == null || mat.shader.name.Contains("InternalError") || mat.shader.name == "Universal Render Pipeline/Lit")
                    mat.shader = safeLit;

                if (mat.HasProperty("_BaseColor")) mat.SetColor("_BaseColor", col);
                if (mat.HasProperty("_Color")) mat.SetColor("_Color", col);

                string n = mat.name.ToLowerInvariant();
                Texture2D targetTex = null;
                Vector2 tiling = Vector2.one;
                if (n.Contains("terrain")) { targetTex = terrainTex; tiling = new Vector2(18f, 18f); }
                else if (n.Contains("asphalt")) { targetTex = asphaltTex; tiling = new Vector2(1f, 6f); }
                else if (n.Contains("dirt") || n.Contains("mud")) { targetTex = dirtTex; tiling = new Vector2(2f, 4f); }
                else if (n.Contains("building")) { targetTex = facadeTex; tiling = Vector2.one; }
                else if (n.Contains("groundgrid")) { targetTex = groundGridTex; tiling = new Vector2(24f, 24f); }

                if (targetTex != null)
                {
                    if (mat.HasProperty("_BaseMap")) { mat.SetTexture("_BaseMap", targetTex); mat.SetTextureScale("_BaseMap", tiling); }
                    if (mat.HasProperty("_MainTex")) { mat.SetTexture("_MainTex", targetTex); mat.SetTextureScale("_MainTex", tiling); }
                }

                EditorUtility.SetDirty(mat);
            }

            AssetDatabase.SaveAssets();
            Debug.Log("[UrpPipelineAndTextureFixer] Assigned HomeTownURP.asset + OpenGLES3 + procedural PNG textures to all materials!");
        }

        private static Texture2D CreateOrLoadTexture(string path, int size, System.Func<int, int, int, Color32> generator)
        {
            if (!File.Exists(path))
            {
                var tex = new Texture2D(size, size, TextureFormat.RGBA32, false);
                var pixels = new Color32[size * size];
                for (int y = 0; y < size; y++)
                    for (int x = 0; x < size; x++)
                        pixels[y * size + x] = generator(x, y, size);
                tex.SetPixels32(pixels);
                tex.Apply();
                File.WriteAllBytes(path, tex.EncodeToPNG());
                Object.DestroyImmediate(tex);
                AssetDatabase.ImportAsset(path, ImportAssetOptions.ForceUpdate);
            }

            var imp = AssetImporter.GetAtPath(path) as TextureImporter;
            if (imp != null)
            {
                imp.textureType = TextureImporterType.Default;
                imp.wrapMode = TextureWrapMode.Repeat;
                imp.mipmapEnabled = true;
                imp.maxTextureSize = 512;
                imp.SaveAndReimport();
            }
            return AssetDatabase.LoadAssetAtPath<Texture2D>(path);
        }

        private static Color32 MakeTerrainPixel(int x, int y, int s)
        {
            int n = ((x * 73 + y * 137) ^ (x * 19)) & 31;
            byte r = (byte)(98 + n / 2);
            byte g = (byte)(126 + (n % 24));
            byte b = (byte)(72 + n / 3);
            return new Color32(r, g, b, 255);
        }

        private static Color32 MakeAsphaltPixel(int x, int y, int s)
        {
            int grain = ((x * 59 + y * 97) ^ (x * y)) & 15;
            byte v = (byte)(52 + grain);
            bool centerLine = Mathf.Abs(x - s / 2) < 4 && (y % 64) < 34;
            if (centerLine) return new Color32(236, 188, 72, 255);
            return new Color32(v, (byte)(v + 3), (byte)(v + 7), 255);
        }

        private static Color32 MakeDirtPixel(int x, int y, int s)
        {
            int grain = ((x * 43 + y * 89) ^ (y * 13)) & 31;
            return new Color32((byte)(138 + grain / 2), (byte)(102 + grain / 3), (byte)(66 + grain / 4), 255);
        }

        private static Color32 MakeFacadePixel(int x, int y, int s)
        {
            // Subtle warm plaster blocks with painted blue-grey windows (tinted by MaterialPropertyBlock!)
            int row = y / 64;
            int col = x / 64;
            int lx = x % 64;
            int ly = y % 64;
            bool inWindow = lx > 14 && lx < 50 && ly > 16 && ly < 48 && row < 4;
            if (inWindow)
            {
                bool frame = lx < 18 || lx > 46 || ly < 20 || ly > 44;
                return frame ? new Color32(232, 232, 238, 255) : new Color32(68, 108, 146, 255);
            }
            bool seam = (ly < 2) || (((row + col) % 2 == 0) && lx < 2);
            if (seam) return new Color32(198, 198, 200, 255);
            return new Color32(240, 240, 240, 255);
        }

        private static Color32 MakeGridPixel(int x, int y, int s)
        {
            bool line = x < 4 || y < 4 || Mathf.Abs(x - s / 2) < 2 || Mathf.Abs(y - s / 2) < 2;
            return line ? new Color32(118, 134, 152, 255) : new Color32(76, 92, 106, 255);
        }
    }
}
#endif
