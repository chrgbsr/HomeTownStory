using UnityEngine;

namespace HomeTownStory.World
{
    [CreateAssetMenu(menuName = "HomeTown Story/Config/World Streaming", fileName = "WorldStreamingConfig")]
    public class WorldStreamingConfig : ScriptableObject
    {
        [Header("Chunk Grid")]
        [Min(50f)] public float chunkSizeMeters = 200f;
        [Range(1, 3)] public int lowLoadRadiusChunks = 1;
        [Range(1, 4)] public int mediumLoadRadiusChunks = 2;
        [Range(2, 5)] public int highLoadRadiusChunks = 2;
        [Range(0, 2)] public int unloadHysteresisChunks = 1;
        [Min(1)] public int maxChunksBuiltPerFrame = 1;
        [Min(0.1f)] public float streamCheckInterval = 0.25f;

        [Header("LOD Distances (m)")]
        [Min(30f)] public float lod0MaxDistance = 125f;
        [Min(80f)] public float lod1MaxDistance = 260f;
        [Min(160f)] public float lod2MaxDistance = 540f;
        public bool enableShadowOnBuildings = true;
        public bool useOcclusionFlags = true;

        [Header("Ground Safety")]
        public float outOfBoundsMargin = 8f;
        public float killFloorOffsetBelowTerrain = 12f;

        [Header("Minimap & Full Map")]
        [Range(60f, 360f)] public float minimapViewRadiusMeters = 145f;
        public bool minimapRotatesByDefault = true;
        [Range(256, 1024)] public int mapTextureResolution = 512;
        [Range(32, 128)] public int fogGridResolution = 64;
        [Range(60f, 260f)] public float fogRevealRadiusMeters = 145f;
        [Range(0.5f, 6f)] public float fullMapMaxZoom = 4.0f;
        [Range(0.6f, 1.5f)] public float fullMapMinZoom = 1.0f;
        public float waypointClearDistanceMeters = 14f;

        public int GetLoadRadius(HomeTownStory.Core.GraphicsPreset preset)
        {
            switch (preset)
            {
                case HomeTownStory.Core.GraphicsPreset.Low:    return lowLoadRadiusChunks;
                case HomeTownStory.Core.GraphicsPreset.Medium: return mediumLoadRadiusChunks;
                default:                                       return highLoadRadiusChunks;
            }
        }
    }
}
