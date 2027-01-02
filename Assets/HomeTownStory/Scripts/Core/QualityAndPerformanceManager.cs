using UnityEngine;
using UnityEngine.Rendering;
using UnityEngine.Rendering.Universal;

namespace HomeTownStory.Core
{
    /// <summary>
    /// Central Game / Quality manager enforcing fixed timestep 0.02s,
    /// Android 30-60 FPS targets, URP presets, and clean pause/focus lifecycle.
    /// </summary>
    public class QualityAndPerformanceManager : MonoBehaviour
    {
        public static QualityAndPerformanceManager Instance { get; private set; }

        [SerializeField] private GameSettingsConfig settingsConfig;
        public GraphicsPreset CurrentPreset { get; private set; } = GraphicsPreset.Auto;
        public bool IsPaused { get; private set; }

        private void Awake()
        {
            if (Instance != null && Instance != this)
            {
                Destroy(gameObject);
                return;
            }
            Instance = this;
            DontDestroyOnLoad(gameObject);

            if (settingsConfig == null)
                settingsConfig = ScriptableObject.CreateInstance<GameSettingsConfig>();

            Time.fixedDeltaTime = settingsConfig.fixedTimestep;
            Screen.sleepTimeout = SleepTimeout.NeverSleep;
            QualitySettings.vSyncCount = 0;

            ApplyPreset(settingsConfig.defaultPreset);
        }

        public void ApplyPreset(GraphicsPreset requested)
        {
            CurrentPreset = requested;
            var effective = requested == GraphicsPreset.Auto ? DetectBestPreset() : requested;

            var urp = GraphicsSettings.currentRenderPipeline as UniversalRenderPipelineAsset;
            switch (effective)
            {
                case GraphicsPreset.Low:
                    Application.targetFrameRate = settingsConfig.lowTargetFps;
                    if (urp != null)
                    {
                        urp.renderScale = settingsConfig.lowRenderScale;
                        urp.shadowDistance = settingsConfig.lowShadowDistance;
                    }
                    break;
                case GraphicsPreset.Medium:
                    Application.targetFrameRate = settingsConfig.mediumTargetFps;
                    if (urp != null)
                    {
                        urp.renderScale = settingsConfig.mediumRenderScale;
                        urp.shadowDistance = settingsConfig.mediumShadowDistance;
                    }
                    break;
                default:
                    Application.targetFrameRate = settingsConfig.highTargetFps;
                    if (urp != null)
                    {
                        urp.renderScale = settingsConfig.highRenderScale;
                        urp.shadowDistance = settingsConfig.highShadowDistance;
                    }
                    break;
            }

            EventBus.Publish(new QualityChangedEvent(effective));
        }

        private static GraphicsPreset DetectBestPreset()
        {
            int ramMb = SystemInfo.systemMemorySize;
            if (ramMb <= 4200) return GraphicsPreset.Low;
            if (ramMb <= 6500) return GraphicsPreset.Medium;
            return GraphicsPreset.High;
        }

        public void SetPaused(bool paused)
        {
            IsPaused = paused;
            Time.timeScale = paused ? 0f : 1f;
            EventBus.Publish(new GamePausedEvent(paused));
        }

        private void OnApplicationPause(bool pauseStatus)
        {
            if (pauseStatus) AudioListener.pause = true;
            else AudioListener.pause = IsPaused;
        }

        private void OnApplicationFocus(bool hasFocus)
        {
            AudioListener.pause = !hasFocus || IsPaused;
        }

        private void OnDestroy()
        {
            if (Instance == this)
            {
                Time.timeScale = 1f;
                Instance = null;
            }
        }
    }
}
