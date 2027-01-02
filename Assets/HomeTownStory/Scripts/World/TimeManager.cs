using UnityEngine;
using HomeTownStory.Core;

namespace HomeTownStory.World
{
    /// <summary>
    /// Drives the 48-minute-per-game-day Rajasthan day/night cycle, sun angle,
    /// ambient color, and night lighting state. Publishes TimeOfDayChangedEvent at ~4 Hz.
    /// </summary>
    public class TimeManager : MonoBehaviour
    {
        public static TimeManager Instance { get; private set; }

        [SerializeField] private TimeAndWeatherConfig config;
        [SerializeField] private Light sunLight;

        public float Hour24 { get; private set; } = 9f;
        public int DayIndex { get; private set; } = 1;
        public bool IsNight { get; private set; }
        public float SunBrightnessFactor { get; private set; } = 1f;
        public TimeAndWeatherConfig Config => config;

        private float _publishTimer;
        private int _lastPublishedMinute = -1;

        public void Configure(TimeAndWeatherConfig cfg, Light sun)
        {
            config = cfg;
            sunLight = sun;
        }

        private void Awake()
        {
            if (Instance != null && Instance != this) { Destroy(gameObject); return; }
            Instance = this;
            if (config == null) config = ScriptableObject.CreateInstance<TimeAndWeatherConfig>();
            if (sunLight == null) sunLight = RenderSettings.sun;
            Hour24 = config.startHour;
            ApplyLighting();
        }

        private void Update()
        {
            if (QualityAndPerformanceManager.Instance != null && QualityAndPerformanceManager.Instance.IsPaused)
                return;

            float hoursPerRealSec = 24f / Mathf.Max(60f, config.dayDurationRealMinutes * 60f);
            AdvanceHours(Time.deltaTime * hoursPerRealSec);
        }

        public void AdvanceHours(float deltaHours)
        {
            Hour24 += deltaHours;
            while (Hour24 >= 24f) { Hour24 -= 24f; DayIndex++; }
            while (Hour24 < 0f) { Hour24 += 24f; DayIndex = Mathf.Max(1, DayIndex - 1); }
            ApplyLighting();

            _publishTimer += Time.deltaTime;
            int totalMin = Mathf.FloorToInt(Hour24 * 60f);
            if (_publishTimer >= 0.25f || totalMin != _lastPublishedMinute)
            {
                _publishTimer = 0f;
                _lastPublishedMinute = totalMin;
                PublishNow();
            }
        }

        public void SetHour(float hour)
        {
            Hour24 = Mathf.Repeat(hour, 24f);
            ApplyLighting();
            PublishNow();
        }

        public void PublishNow()
        {
            int hh = Mathf.FloorToInt(Hour24) % 24;
            int mm = Mathf.FloorToInt((Hour24 - Mathf.Floor(Hour24)) * 60f) % 60;
            EventBus.Publish(new TimeOfDayChangedEvent(Hour24, DayIndex, $"{hh:00}:{mm:00}", IsNight));
        }

        private void ApplyLighting()
        {
            IsNight = Hour24 < config.sunriseHour || Hour24 > config.sunsetHour;

            float sunPitch;
            Color sunCol;
            Color ambCol;
            float baseIntensity;

            if (!IsNight)
            {
                float t = Mathf.InverseLerp(config.sunriseHour, config.sunsetHour, Hour24);
                sunPitch = Mathf.Lerp(12f, 168f, t);
                if (t < 0.22f)
                {
                    float u = t / 0.22f;
                    sunCol = Color.Lerp(config.dawnSunColor, config.noonSunColor, u);
                    ambCol = Color.Lerp(config.sunsetAmbientColor, config.dayAmbientColor, u);
                }
                else if (t > 0.78f)
                {
                    float u = (t - 0.78f) / 0.22f;
                    sunCol = Color.Lerp(config.noonSunColor, config.sunsetSunColor, u);
                    ambCol = Color.Lerp(config.dayAmbientColor, config.sunsetAmbientColor, u);
                }
                else
                {
                    sunCol = config.noonSunColor;
                    ambCol = config.dayAmbientColor;
                }
                float arc = Mathf.Sin(t * Mathf.PI);
                baseIntensity = Mathf.Lerp(config.daySunIntensity * 0.55f, config.daySunIntensity, arc);
            }
            else
            {
                sunPitch = 36f;
                sunCol = config.nightSunColor;
                ambCol = config.nightAmbientColor;
                baseIntensity = config.nightSunIntensity;
            }

            if (WeatherManager.Instance != null)
                baseIntensity *= WeatherManager.Instance.SunDimMultiplier;

            SunBrightnessFactor = IsNight ? 0f : 1f;
            RenderSettings.ambientLight = ambCol;

            if (sunLight != null)
            {
                sunLight.transform.rotation = Quaternion.Euler(sunPitch, -38f, 0f);
                sunLight.color = sunCol;
                sunLight.intensity = baseIntensity;
            }
        }

        private void OnDestroy()
        {
            if (Instance == this) Instance = null;
        }
    }
}
