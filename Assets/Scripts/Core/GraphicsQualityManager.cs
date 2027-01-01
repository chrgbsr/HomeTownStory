using UnityEngine;
using UnityEngine.Rendering;
using UnityEngine.Rendering.Universal;

namespace HomeTownStory.Core
{
    public enum GraphicsTier
    {
        Low = 0,
        Medium = 1,
        High = 2
    }

    /// <summary>
    /// Low / Medium / High graphics presets tuned for 4 GB RAM Android devices (30 FPS floor).
    /// </summary>
    public static class GraphicsQualityManager
    {
        public static GraphicsTier CurrentTier { get; private set; } = GraphicsTier.Medium;

        public static void Apply(GraphicsTier tier, bool persist = true)
        {
            CurrentTier = tier;
            QualitySettings.vSyncCount = 0;

            var urp = GraphicsSettings.currentRenderPipeline as UniversalRenderPipelineAsset;

            switch (tier)
            {
                case GraphicsTier.Low:
                    Application.targetFrameRate = 30;
                    QualitySettings.globalTextureMipmapLimit = 1;
                    QualitySettings.shadows = UnityEngine.ShadowQuality.Disable;
                    QualitySettings.shadowDistance = 0f;
                    QualitySettings.lodBias = 0.6f;
                    if (urp != null)
                    {
                        urp.renderScale = 0.75f;
                        urp.shadowDistance = 0f;
                    }
                    RenderSettings.fog = true;
                    RenderSettings.fogEndDistance = 120f;
                    break;

                case GraphicsTier.Medium:
                    Application.targetFrameRate = 30;
                    QualitySettings.globalTextureMipmapLimit = 0;
                    QualitySettings.shadows = UnityEngine.ShadowQuality.HardOnly;
                    QualitySettings.shadowDistance = 45f;
                    QualitySettings.lodBias = 1.0f;
                    if (urp != null)
                    {
                        urp.renderScale = 0.90f;
                        urp.shadowDistance = 45f;
                    }
                    RenderSettings.fog = true;
                    RenderSettings.fogEndDistance = 180f;
                    break;

                case GraphicsTier.High:
                    Application.targetFrameRate = 60;
                    QualitySettings.globalTextureMipmapLimit = 0;
                    QualitySettings.shadows = UnityEngine.ShadowQuality.All;
                    QualitySettings.shadowDistance = 75f;
                    QualitySettings.lodBias = 1.5f;
                    if (urp != null)
                    {
                        urp.renderScale = 1.0f;
                        urp.shadowDistance = 75f;
                    }
                    RenderSettings.fog = true;
                    RenderSettings.fogEndDistance = 240f;
                    break;
            }

            if (persist)
            {
                SaveManager.Data.graphicsQuality = (int)tier;
                SaveManager.Save();
            }
        }

        public static GraphicsTier CycleNext()
        {
            int next = ((int)CurrentTier + 1) % 3;
            Apply((GraphicsTier)next, true);
            return CurrentTier;
        }
    }
}
