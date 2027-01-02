using UnityEngine;
using HomeTownStory.Core;

namespace HomeTownStory.World
{
    /// <summary>
    /// Manages Clear, Cloudy, MonsoonRain, Fog, and HeatHaze weather states.
    /// Exposes GlobalTyreGripMultiplier (0.75 in MonsoonRain per Section 2) so VehicleController
    /// feels slick monsoon roads without hard-coupling. Drives camera-following pooled rain FX.
    /// </summary>
    public class WeatherManager : MonoBehaviour
    {
        public static WeatherManager Instance { get; private set; }
        public static float GlobalTyreGripMultiplier { get; private set; } = 1.0f;

        [SerializeField] private TimeAndWeatherConfig config;
        [SerializeField] private ParticleSystem rainParticles;
        [SerializeField] private Transform followCamera;
        [SerializeField] private AudioClip rainAmbienceClip;

        public WeatherType CurrentWeather { get; private set; } = WeatherType.Clear;
        public bool IsRaining => CurrentWeather == WeatherType.MonsoonRain;
        public float SunDimMultiplier { get; private set; } = 1.0f;

        private AudioSource _rainAudio;
        private float _weatherHoursRemaining = 4f;
        private float _targetFogStart;
        private float _targetFogEnd;
        private Color _targetFogColor;

        public void Configure(TimeAndWeatherConfig cfg, ParticleSystem rain, Transform cam)
        {
            config = cfg;
            rainParticles = rain;
            followCamera = cam;
        }

        private void Awake()
        {
            if (Instance != null && Instance != this) { Destroy(gameObject); return; }
            Instance = this;
            if (config == null) config = ScriptableObject.CreateInstance<TimeAndWeatherConfig>();
            if (followCamera == null && Camera.main != null) followCamera = Camera.main.transform;

            _rainAudio = gameObject.AddComponent<AudioSource>();
            _rainAudio.loop = true;
            _rainAudio.playOnAwake = false;
            _rainAudio.spatialBlend = 0f;
            _rainAudio.volume = 0.28f;
            _rainAudio.clip = rainAmbienceClip != null ? rainAmbienceClip : BuildProceduralRainClip();

            SetWeather(config.startWeather);
        }

        private void Update()
        {
            if (QualityAndPerformanceManager.Instance != null && QualityAndPerformanceManager.Instance.IsPaused)
                return;

            // Keep rain particle box centered over camera (zero wasted off-screen particles)
            if (rainParticles != null && followCamera != null && rainParticles.isPlaying)
                rainParticles.transform.position = followCamera.position + Vector3.up * 16f;

            // Smooth fog blend (night-tinted when sun is down)
            Color goalFog = _targetFogColor;
            if (TimeManager.Instance != null && TimeManager.Instance.IsNight)
                goalFog = Color.Lerp(goalFog, config.nightFogColor, 0.78f);

            RenderSettings.fog = true;
            RenderSettings.fogMode = FogMode.Linear;
            float lerp = Time.deltaTime * 1.4f;
            RenderSettings.fogStartDistance = Mathf.Lerp(RenderSettings.fogStartDistance, _targetFogStart, lerp);
            RenderSettings.fogEndDistance = Mathf.Lerp(RenderSettings.fogEndDistance, _targetFogEnd, lerp);
            RenderSettings.fogColor = Color.Lerp(RenderSettings.fogColor, goalFog, lerp);

            if (config.autoCycleWeather)
            {
                float hoursPerSec = 24f / Mathf.Max(60f, config.dayDurationRealMinutes * 60f);
                _weatherHoursRemaining -= Time.deltaTime * hoursPerSec;
                if (_weatherHoursRemaining <= 0f)
                {
                    int next = (Random.Range(0, 5));
                    SetWeather((WeatherType)next);
                }
            }
        }

        public void SetWeather(WeatherType weather)
        {
            CurrentWeather = weather;
            _weatherHoursRemaining = Random.Range(config.minWeatherHours, config.maxWeatherHours);

            switch (weather)
            {
                case WeatherType.Clear:
                    GlobalTyreGripMultiplier = 1.0f;
                    SunDimMultiplier = 1.0f;
                    _targetFogStart = config.clearFogStart;
                    _targetFogEnd = config.clearFogEnd;
                    _targetFogColor = config.clearFogColor;
                    break;
                case WeatherType.Cloudy:
                    GlobalTyreGripMultiplier = 0.96f;
                    SunDimMultiplier = 0.76f;
                    _targetFogStart = config.cloudyFogStart;
                    _targetFogEnd = config.cloudyFogEnd;
                    _targetFogColor = Color.Lerp(config.clearFogColor, config.rainFogColor, 0.55f);
                    break;
                case WeatherType.MonsoonRain:
                    GlobalTyreGripMultiplier = config.rainTyreGripMultiplier;
                    SunDimMultiplier = config.rainSunDimFactor;
                    _targetFogStart = config.rainFogStart;
                    _targetFogEnd = config.rainFogEnd;
                    _targetFogColor = config.rainFogColor;
                    break;
                case WeatherType.Fog:
                    GlobalTyreGripMultiplier = config.fogTyreGripMultiplier;
                    SunDimMultiplier = 0.70f;
                    _targetFogStart = config.heavyFogStart;
                    _targetFogEnd = config.heavyFogEnd;
                    _targetFogColor = config.heavyFogColor;
                    break;
                case WeatherType.HeatHaze:
                    GlobalTyreGripMultiplier = 1.0f;
                    SunDimMultiplier = 1.08f;
                    _targetFogStart = config.heatHazeFogStart;
                    _targetFogEnd = config.heatHazeFogEnd;
                    _targetFogColor = config.heatHazeColor;
                    break;
            }

            if (rainParticles != null)
            {
                if (IsRaining) { if (!rainParticles.isPlaying) rainParticles.Play(); }
                else { if (rainParticles.isPlaying) rainParticles.Stop(); }
            }

            if (_rainAudio != null)
            {
                if (IsRaining) { if (!_rainAudio.isPlaying) _rainAudio.Play(); }
                else { if (_rainAudio.isPlaying) _rainAudio.Stop(); }
            }

            EventBus.Publish(new WeatherChangedEvent(GetLabel(weather), GlobalTyreGripMultiplier, IsRaining));
        }

        public static string GetLabel(WeatherType w)
        {
            switch (w)
            {
                case WeatherType.MonsoonRain: return "RAIN";
                case WeatherType.Cloudy:      return "CLOUDY";
                case WeatherType.Fog:         return "FOG";
                case WeatherType.HeatHaze:    return "HAZE";
                default:                      return "CLEAR";
            }
        }

        private static AudioClip BuildProceduralRainClip()
        {
            int sr = 16000;
            int len = sr * 2;
            var data = new float[len];
            var rng = new System.Random(1987);
            float prev = 0f;
            for (int i = 0; i < len; i++)
            {
                float white = (float)(rng.NextDouble() * 2.0 - 1.0);
                prev = prev * 0.82f + white * 0.18f;
                data[i] = prev * 0.45f;
            }
            var clip = AudioClip.Create("ProceduralRain", len, 1, sr, false);
            clip.SetData(data, 0);
            return clip;
        }

        private void OnDestroy()
        {
            GlobalTyreGripMultiplier = 1.0f;
            if (Instance == this) Instance = null;
        }
    }
}
