using UnityEngine;
using HomeTownStory.Core;

namespace HomeTownStory.Traffic
{
    [CreateAssetMenu(menuName = "HomeTown Story/Config/Traffic", fileName = "TrafficConfig")]
    public class TrafficConfig : ScriptableObject
    {
        [Header("Active Vehicle Caps (Section 7)")]
        [Range(2, 12)] public int lowMaxVehicles = 6;
        [Range(4, 16)] public int mediumMaxVehicles = 10;
        [Range(6, 20)] public int highMaxVehicles = 16;

        [Header("Lane Driving (Keep Left - India)")]
        public float laneOffsetMeters = 2.4f;
        public float cruiseSpeedMps = 8.5f;
        public float highwaySpeedMps = 13.5f;
        public float rainSpeedMultiplier = 0.72f;
        public float brakeDistanceMeters = 9.0f;
        public float stopDistanceMeters = 4.2f;
        public float hornCooldownSeconds = 5.0f;

        [Header("Spawn & Anti-Glitch")]
        public float spawnMinDistance = 58f;
        public float spawnMaxDistance = 165f;
        public float despawnDistance = 210f;
        public float stuckRepathSeconds = 5.0f;
        public float stuckDespawnSeconds = 15.0f;

        public int GetMaxVehicles(GraphicsPreset preset)
        {
            switch (preset)
            {
                case GraphicsPreset.Low:    return lowMaxVehicles;
                case GraphicsPreset.Medium: return mediumMaxVehicles;
                default:                    return highMaxVehicles;
            }
        }
    }
}
