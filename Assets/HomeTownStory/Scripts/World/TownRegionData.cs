using System;
using System.Collections.Generic;
using UnityEngine;
using HomeTownStory.Vehicles;

namespace HomeTownStory.World
{
    public enum RoadTier
    {
        Highway = 0,
        MainBazaar = 1,
        LocalLane = 2,
        DirtTrack = 3
    }

    public enum BuildingCategory
    {
        House = 0,
        Shop = 1,
        Safehouse = 2,
        Landmark = 3,
        PoliceStation = 4,
        Hospital = 5,
        Court = 6,
        School = 7,
        PetrolPump = 8,
        FortArea = 9,
        PlaceOfWorship = 10,
        BusStand = 11,
        HaatGround = 12
    }

    [Serializable]
    public struct TownRoadSegment
    {
        public string id;
        public string roadName;
        public RoadTier tier;
        public SurfaceType surfaceType;
        [Min(3f)] public float widthMeters;
        public Vector2[] points;
    }

    [Serializable]
    public struct TownBuildingData
    {
        public string id;
        public string label;
        public BuildingCategory category;
        public Vector2 centerXZ;
        public Vector3 sizeMeters;
        public float yawDegrees;
        public Color wallColor;
        public Color roofColor;
        public bool enterable;
        public bool isProtectedNoWeapon;
    }

    [Serializable]
    public struct TownLandmarkIcon
    {
        public string id;
        public string label;
        public BuildingCategory category;
        public Vector2 positionXZ;
        public Color iconColor;
        public bool isProtectedZone;
    }

    [Serializable]
    public struct TownWaterPatch
    {
        public string id;
        public string label;
        public Vector2 centerXZ;
        public Vector2 sizeXZ;
        public float surfaceY;
        [Min(0.5f)] public float depthMeters;
    }

    /// <summary>
    /// Completely data-driven region pack (no town names or coordinates hard-coded in scripts).
    /// Assign one asset per town/region; future towns load via Addressables using addressableKey.
    /// </summary>
    [CreateAssetMenu(menuName = "HomeTown Story/World/Town Region Data", fileName = "Region_NewTown")]
    public class TownRegionData : ScriptableObject
    {
        [Header("Region Identity")]
        public string regionId = "region_01";
        public string displayName = "Town";
        public string addressableKey = "region/region_01";
        public double centerLatitude = 23.17;
        public double centerLongitude = 74.45;
        [TextArea(2, 4)]
        public string attributionCredit = "Map layout derived from OpenStreetMap data (© OpenStreetMap contributors) and SRTM elevation.";

        [Header("Dimensions")]
        [Min(400f)] public float worldSizeMeters = 2000f;
        [Min(100f)] public float chunkSizeMeters = 200f;
        public Vector3 defaultSpawnPosition = new Vector3(0f, 0.25f, 0f);
        public float defaultSpawnYaw = 0f;

        [Header("Elevation (Optional Imported SRTM Grid)")]
        public bool useImportedHeightGrid = false;
        public int heightGridResolution = 0;
        public float minElevationMeters = 0f;
        public float maxElevationMeters = 35f;
        public float[] heightSamples;

        [Header("Procedural Hill Profile (When No SRTM Grid)")]
        public float flatTownCoreRadiusMeters = 420f;
        public float outerHillHeightMeters = 24f;
        public float outerHillFrequency = 0.0042f;

        [Header("Region Layout Data")]
        public List<TownRoadSegment> roads = new List<TownRoadSegment>();
        public List<TownBuildingData> buildings = new List<TownBuildingData>();
        public List<TownLandmarkIcon> landmarks = new List<TownLandmarkIcon>();
        public List<TownWaterPatch> waterPatches = new List<TownWaterPatch>();

        public float HalfWorldSize => worldSizeMeters * 0.5f;
        public int ChunkCountPerAxis => Mathf.Max(1, Mathf.RoundToInt(worldSizeMeters / Mathf.Max(50f, chunkSizeMeters)));

        public bool IsInsideBounds(float x, float z, float margin = 0f)
        {
            float limit = HalfWorldSize - margin;
            return x >= -limit && x <= limit && z >= -limit && z <= limit;
        }

        public Vector2 ClampToBounds(float x, float z, float margin = 8f)
        {
            float limit = Mathf.Max(10f, HalfWorldSize - margin);
            return new Vector2(Mathf.Clamp(x, -limit, limit), Mathf.Clamp(z, -limit, limit));
        }

        public Vector2Int WorldToChunkCoord(float x, float z)
        {
            float half = HalfWorldSize;
            int maxIdx = ChunkCountPerAxis - 1;
            int cx = Mathf.Clamp(Mathf.FloorToInt((x + half) / chunkSizeMeters), 0, maxIdx);
            int cz = Mathf.Clamp(Mathf.FloorToInt((z + half) / chunkSizeMeters), 0, maxIdx);
            return new Vector2Int(cx, cz);
        }

        public Vector3 ChunkCoordToCenter(int cx, int cz)
        {
            float half = HalfWorldSize;
            float x = -half + (cx + 0.5f) * chunkSizeMeters;
            float z = -half + (cz + 0.5f) * chunkSizeMeters;
            return new Vector3(x, SampleHeight(x, z), z);
        }

        public float SampleHeight(float x, float z)
        {
            if (useImportedHeightGrid && heightGridResolution >= 2 && heightSamples != null && heightSamples.Length == heightGridResolution * heightGridResolution)
            {
                float half = HalfWorldSize;
                float u = Mathf.Clamp01((x + half) / worldSizeMeters) * (heightGridResolution - 1);
                float v = Mathf.Clamp01((z + half) / worldSizeMeters) * (heightGridResolution - 1);
                int x0 = Mathf.FloorToInt(u);
                int z0 = Mathf.FloorToInt(v);
                int x1 = Mathf.Min(x0 + 1, heightGridResolution - 1);
                int z1 = Mathf.Min(z0 + 1, heightGridResolution - 1);
                float tx = u - x0;
                float tz = v - z0;
                float h00 = heightSamples[z0 * heightGridResolution + x0];
                float h10 = heightSamples[z0 * heightGridResolution + x1];
                float h01 = heightSamples[z1 * heightGridResolution + x0];
                float h11 = heightSamples[z1 * heightGridResolution + x1];
                return Mathf.Lerp(Mathf.Lerp(h00, h10, tx), Mathf.Lerp(h01, h11, tx), tz);
            }

            // Carve basins cleanly under water patches first
            float waterCarve = 0f;
            for (int i = 0; i < waterPatches.Count; i++)
            {
                var wp = waterPatches[i];
                float dx = Mathf.Abs(x - wp.centerXZ.x) / Mathf.Max(4f, wp.sizeXZ.x * 0.5f);
                float dz = Mathf.Abs(z - wp.centerXZ.y) / Mathf.Max(4f, wp.sizeXZ.y * 0.5f);
                float edge = Mathf.Max(dx, dz);
                if (edge < 1.25f)
                {
                    float t = Mathf.Clamp01((1.25f - edge) / 0.35f);
                    float targetDepth = wp.surfaceY - wp.depthMeters;
                    waterCarve = Mathf.Min(waterCarve, targetDepth * t);
                }
            }

            float dist = Mathf.Sqrt(x * x + z * z);
            if (dist <= flatTownCoreRadiusMeters)
                return waterCarve;

            float blend = Mathf.Clamp01((dist - flatTownCoreRadiusMeters) / Mathf.Max(120f, HalfWorldSize * 0.45f));
            blend = blend * blend * (3f - 2f * blend);
            float ridge = Mathf.Sin(x * outerHillFrequency + 0.6f) * Mathf.Cos(z * outerHillFrequency - 0.3f) * 0.5f + 0.5f;
            float secondary = Mathf.Sin((x + z) * outerHillFrequency * 1.9f) * 0.25f + 0.25f;
            float hill = (ridge * 0.72f + secondary * 0.28f) * outerHillHeightMeters * blend;
            return hill + waterCarve;
        }

        public Vector2 WorldToMapUV(float x, float z)
        {
            float half = HalfWorldSize;
            return new Vector2(
                Mathf.Clamp01((x + half) / worldSizeMeters),
                Mathf.Clamp01((z + half) / worldSizeMeters));
        }

        public Vector2 MapUVToWorldXZ(Vector2 uv)
        {
            float half = HalfWorldSize;
            return new Vector2(
                Mathf.Clamp01(uv.x) * worldSizeMeters - half,
                Mathf.Clamp01(uv.y) * worldSizeMeters - half);
        }

        public bool IsPointInProtectedZone(float x, float z, float padding = 4f)
        {
            for (int i = 0; i < buildings.Count; i++)
            {
                var b = buildings[i];
                if (!b.isProtectedNoWeapon) continue;
                float hx = b.sizeMeters.x * 0.5f + padding;
                float hz = b.sizeMeters.z * 0.5f + padding;
                if (Mathf.Abs(x - b.centerXZ.x) <= hx && Mathf.Abs(z - b.centerXZ.y) <= hz)
                    return true;
            }
            return false;
        }
    }
}
