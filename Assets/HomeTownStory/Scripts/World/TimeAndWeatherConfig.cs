using UnityEngine;

namespace HomeTownStory.World
{
    public enum WeatherType
    {
        Clear = 0,
        Cloudy = 1,
        MonsoonRain = 2,
        Fog = 3,
        HeatHaze = 4
    }

    [CreateAssetMenu(menuName = "HomeTown Story/Config/Time And Weather", fileName = "TimeAndWeatherConfig")]
    public class TimeAndWeatherConfig : ScriptableObject
    {
        [Header("Day / Night Cycle (Section 2)")]
        [Min(1f)] public float dayDurationRealMinutes = 48f;
        [Range(0f, 23.99f)] public float startHour = 9.0f;
        [Range(4f, 8f)] public float sunriseHour = 6.0f;
        [Range(17f, 21f)] public float sunsetHour = 18.75f;

        [Header("Sun & Ambient Palette")]
        public Color dawnSunColor = new Color(1.00f, 0.72f, 0.48f);
        public Color noonSunColor = new Color(1.00f, 0.96f, 0.88f);
        public Color sunsetSunColor = new Color(1.00f, 0.56f, 0.30f);
        public Color nightSunColor = new Color(0.32f, 0.42f, 0.68f);

        public Color dayAmbientColor = new Color(0.56f, 0.60f, 0.66f);
        public Color sunsetAmbientColor = new Color(0.48f, 0.36f, 0.32f);
        public Color nightAmbientColor = new Color(0.14f, 0.17f, 0.25f);

        public float daySunIntensity = 1.65f;
        public float nightSunIntensity = 0.28f;

        [Header("Weather & Monsoon Physics")]
        public WeatherType startWeather = WeatherType.Clear;
        public bool autoCycleWeather = true;
        [Min(0.5f)] public float minWeatherHours = 3.0f;
        [Min(1.0f)] public float maxWeatherHours = 7.0f;
        [Range(0.5f, 1.0f)] public float rainTyreGripMultiplier = 0.75f;
        [Range(0.6f, 1.0f)] public float fogTyreGripMultiplier = 0.92f;
        [Range(0.2f, 1.0f)] public float rainSunDimFactor = 0.55f;

        [Header("Fog Ranges (m)")]
        public float clearFogStart = 210f;
        public float clearFogEnd = 560f;
        public float cloudyFogStart = 170f;
        public float cloudyFogEnd = 460f;
        public float rainFogStart = 95f;
        public float rainFogEnd = 310f;
        public float heavyFogStart = 55f;
        public float heavyFogEnd = 205f;
        public float heatHazeFogStart = 150f;
        public float heatHazeFogEnd = 420f;

        public Color clearFogColor = new Color(0.86f, 0.82f, 0.74f);
        public Color rainFogColor = new Color(0.48f, 0.54f, 0.60f);
        public Color heavyFogColor = new Color(0.72f, 0.75f, 0.78f);
        public Color heatHazeColor = new Color(0.92f, 0.80f, 0.62f);
        public Color nightFogColor = new Color(0.08f, 0.11f, 0.18f);
    }
}
