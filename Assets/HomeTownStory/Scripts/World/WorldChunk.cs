using System.Collections.Generic;
using UnityEngine;
using UnityEngine.Rendering;
using HomeTownStory.Vehicles;

namespace HomeTownStory.World
{
    public struct WorldSharedMaterials
    {
        public Material Terrain;
        public Material Asphalt;
        public Material Dirt;
        public Material Building;
        public Material RoofTrim;
        public Material Water;
    }

    /// <summary>
    /// One 200m x 200m streamed world tile containing:
    /// - Terrain mesh sampled from TownRegionData
    /// - Surface-tagged road strips (so vehicles feel Asphalt vs Dirt vs Mud grip)
    /// - 3-level LOD buildings (LOD0 detail, LOD1 mass, LOD2 proxy) using MaterialPropertyBlock
    /// - WaterVolume patches and ProtectedZoneMarker on places of worship
    /// </summary>
    public class WorldChunk : MonoBehaviour
    {
        private const int TerrainSubdivisions = 12;
        private static readonly int BaseColorId = Shader.PropertyToID("_BaseColor");
        private static readonly int ColorId = Shader.PropertyToID("_Color");
        private static readonly MaterialPropertyBlock PropBlock = new MaterialPropertyBlock();

        public Vector2Int Coord { get; private set; }
        public Bounds ChunkBounds { get; private set; }

        private Mesh _terrainMesh;
        private readonly List<Mesh> _ownedMeshes = new List<Mesh>(8);

        public void Build(
            Vector2Int coord,
            TownRegionData region,
            WorldStreamingConfig config,
            in WorldSharedMaterials mats)
        {
            Coord = coord;
            float size = region.chunkSizeMeters;
            float halfWorld = region.HalfWorldSize;
            float minX = -halfWorld + coord.x * size;
            float minZ = -halfWorld + coord.y * size;
            float centerX = minX + size * 0.5f;
            float centerZ = minZ + size * 0.5f;

            transform.position = new Vector3(centerX, 0f, centerZ);
            ChunkBounds = new Bounds(new Vector3(centerX, 8f, centerZ), new Vector3(size, 64f, size));

            BuildTerrainTile(minX, minZ, size, region, config, mats.Terrain);
            BuildRoadsInChunk(minX, minZ, size, region, mats);
            BuildBuildingsInChunk(minX, minZ, size, region, config, mats);
            BuildWaterInChunk(minX, minZ, size, region, mats.Water);
        }

        private void BuildTerrainTile(
            float minX,
            float minZ,
            float size,
            TownRegionData region,
            WorldStreamingConfig config,
            Material terrainMat)
        {
            int res = TerrainSubdivisions + 1;
            var verts = new Vector3[res * res];
            var uvs = new Vector2[res * res];
            var tris = new int[TerrainSubdivisions * TerrainSubdivisions * 6];
            float halfChunk = size * 0.5f;

            for (int iz = 0; iz < res; iz++)
            {
                float tz = iz / (float)TerrainSubdivisions;
                float wz = minZ + tz * size;
                for (int ix = 0; ix < res; ix++)
                {
                    float tx = ix / (float)TerrainSubdivisions;
                    float wx = minX + tx * size;
                    float wy = region.SampleHeight(wx, wz);
                    int idx = iz * res + ix;
                    verts[idx] = new Vector3(tx * size - halfChunk, wy, tz * size - halfChunk);
                    uvs[idx] = new Vector2(wx * 0.04f, wz * 0.04f);
                }
            }

            int ti = 0;
            for (int iz = 0; iz < TerrainSubdivisions; iz++)
            {
                for (int ix = 0; ix < TerrainSubdivisions; ix++)
                {
                    int bl = iz * res + ix;
                    int br = bl + 1;
                    int tl = bl + res;
                    int tr = tl + 1;
                    tris[ti++] = bl; tris[ti++] = tl; tris[ti++] = tr;
                    tris[ti++] = bl; tris[ti++] = tr; tris[ti++] = br;
                }
            }

            _terrainMesh = new Mesh { name = $"ChunkTerrain_{Coord.x}_{Coord.y}" };
            _terrainMesh.vertices = verts;
            _terrainMesh.uv = uvs;
            _terrainMesh.triangles = tris;
            _terrainMesh.RecalculateNormals();
            _terrainMesh.RecalculateBounds();
            _ownedMeshes.Add(_terrainMesh);

            var tGo = new GameObject("Terrain");
            tGo.transform.SetParent(transform, false);
            tGo.AddComponent<MeshFilter>().sharedMesh = _terrainMesh;
            var mr = tGo.AddComponent<MeshRenderer>();
            mr.sharedMaterial = terrainMat;
            mr.shadowCastingMode = ShadowCastingMode.Off;
            mr.receiveShadows = true;
            var mc = tGo.AddComponent<MeshCollider>();
            mc.sharedMesh = _terrainMesh;
            tGo.AddComponent<SurfaceTag>().SetSurface(SurfaceType.Dirt);
#if UNITY_EDITOR
            if (config.useOcclusionFlags) tGo.isStatic = true;
#endif
        }

        private void BuildRoadsInChunk(float minX, float minZ, float size, TownRegionData region, in WorldSharedMaterials mats)
        {
            float maxX = minX + size;
            float maxZ = minZ + size;
            float centerX = minX + size * 0.5f;
            float centerZ = minZ + size * 0.5f;

            for (int r = 0; r < region.roads.Count; r++)
            {
                var road = region.roads[r];
                if (road.points == null || road.points.Length < 2) continue;

                for (int i = 0; i < road.points.Length - 1; i++)
                {
                    Vector2 a = road.points[i];
                    Vector2 b = road.points[i + 1];
                    Vector2 mid = (a + b) * 0.5f;
                    // Assign each road sub-segment to the chunk containing its midpoint (zero duplicate geometry)
                    if (mid.x < minX || mid.x >= maxX || mid.y < minZ || mid.y >= maxZ)
                        continue;

                    Vector2 delta = b - a;
                    float len = delta.magnitude;
                    if (len < 1f) continue;

                    float yaw = Mathf.Atan2(delta.x, delta.y) * Mathf.Rad2Deg;
                    float y = Mathf.Max(region.SampleHeight(a.x, a.y), region.SampleHeight(b.x, b.y)) + 0.04f;
                    float avgH = (region.SampleHeight(a.x, a.y) + region.SampleHeight(b.x, b.y)) * 0.5f;
                    float slopePitch = Mathf.Atan2(region.SampleHeight(b.x, b.y) - region.SampleHeight(a.x, a.y), len) * Mathf.Rad2Deg;

                    var segGo = GameObject.CreatePrimitive(PrimitiveType.Cube);
                    segGo.name = $"Road_{road.id}_{i}";
                    segGo.transform.SetParent(transform, false);
                    segGo.transform.localPosition = new Vector3(mid.x - centerX, Mathf.Max(y, avgH + 0.04f), mid.y - centerZ);
                    segGo.transform.localRotation = Quaternion.Euler(-slopePitch, yaw, 0f);
                    segGo.transform.localScale = new Vector3(road.widthMeters, 0.08f, len + road.widthMeters * 0.35f);

                    var mr = segGo.GetComponent<Renderer>();
                    mr.sharedMaterial = road.surfaceType == SurfaceType.Dirt || road.surfaceType == SurfaceType.Mud
                        ? mats.Dirt
                        : mats.Asphalt;
                    mr.shadowCastingMode = ShadowCastingMode.Off;
                    mr.receiveShadows = true;
                    segGo.AddComponent<SurfaceTag>().SetSurface(road.surfaceType);
                }
            }
        }

        private void BuildBuildingsInChunk(
            float minX,
            float minZ,
            float size,
            TownRegionData region,
            WorldStreamingConfig config,
            in WorldSharedMaterials mats)
        {
            float maxX = minX + size;
            float maxZ = minZ + size;
            float centerX = minX + size * 0.5f;
            float centerZ = minZ + size * 0.5f;

            for (int i = 0; i < region.buildings.Count; i++)
            {
                var b = region.buildings[i];
                if (b.centerXZ.x < minX || b.centerXZ.x >= maxX || b.centerXZ.y < minZ || b.centerXZ.y >= maxZ)
                    continue;

                float groundY = region.SampleHeight(b.centerXZ.x, b.centerXZ.y);
                var root = new GameObject($"Bld_{b.id}");
                root.transform.SetParent(transform, false);
                root.transform.localPosition = new Vector3(b.centerXZ.x - centerX, groundY, b.centerXZ.y - centerZ);
                root.transform.localRotation = Quaternion.Euler(0f, b.yawDegrees, 0f);

                // Solid building collision (never inside LOD children so collision stays consistent at all distances)
                var boxCol = root.AddComponent<BoxCollider>();
                boxCol.center = new Vector3(0f, b.sizeMeters.y * 0.5f, 0f);
                boxCol.size = b.sizeMeters;

                // Protect places of worship (non-destructible & weapons disabled)
                if (b.isProtectedNoWeapon)
                {
                    var zoneGo = new GameObject("ProtectedZone");
                    zoneGo.transform.SetParent(root.transform, false);
                    var trigger = zoneGo.AddComponent<BoxCollider>();
                    trigger.isTrigger = true;
                    trigger.center = new Vector3(0f, b.sizeMeters.y * 0.5f, 0f);
                    trigger.size = b.sizeMeters + new Vector3(12f, 6f, 12f);
                    zoneGo.AddComponent<ProtectedZoneMarker>().Configure(b.label, true, true);
                }

                // LOD0: detailed greybox mass + roof parapet/trim + awning/stripe band
                var lod0Root = new GameObject("LOD0");
                lod0Root.transform.SetParent(root.transform, false);
                var r0Body = MakeTintBox("Body", lod0Root.transform, new Vector3(0f, b.sizeMeters.y * 0.5f, 0f), b.sizeMeters, mats.Building, b.wallColor, config.enableShadowOnBuildings);
                var r0Roof = MakeTintBox("RoofTrim", lod0Root.transform, new Vector3(0f, b.sizeMeters.y + 0.25f, 0f), new Vector3(b.sizeMeters.x + 0.45f, 0.5f, b.sizeMeters.z + 0.45f), mats.RoofTrim, b.roofColor, false);

                Renderer r0Detail = null;
                if (b.enterable || b.category == BuildingCategory.Shop || b.category == BuildingCategory.Safehouse || b.category == BuildingCategory.PlaceOfWorship)
                {
                    float stripeY = b.category == BuildingCategory.PlaceOfWorship ? b.sizeMeters.y * 0.85f : Mathf.Min(3.4f, b.sizeMeters.y * 0.65f);
                    r0Detail = MakeTintBox("FacadeBand", lod0Root.transform, new Vector3(0f, stripeY, b.sizeMeters.z * 0.5f + 0.14f), new Vector3(b.sizeMeters.x * 0.82f, 0.65f, 0.28f), mats.RoofTrim, b.roofColor, false);
                }

                // LOD1: single clean massing box (drops trim & facade band)
                var lod1Root = new GameObject("LOD1");
                lod1Root.transform.SetParent(root.transform, false);
                var r1Body = MakeTintBox("Body_LOD1", lod1Root.transform, new Vector3(0f, b.sizeMeters.y * 0.5f, 0f), b.sizeMeters, mats.Building, b.wallColor, false);

                // LOD2: compact distant silhouette proxy
                var lod2Root = new GameObject("LOD2");
                lod2Root.transform.SetParent(root.transform, false);
                var r2Body = MakeTintBox("Proxy_LOD2", lod2Root.transform, new Vector3(0f, b.sizeMeters.y * 0.5f, 0f), b.sizeMeters, mats.Building, Color.Lerp(b.wallColor, b.roofColor, 0.35f), false);

                var lodGroup = root.AddComponent<LODGroup>();
                var r0List = r0Detail != null ? new[] { r0Body, r0Roof, r0Detail } : new[] { r0Body, r0Roof };
                lodGroup.SetLODs(new[]
                {
                    new LOD(0.32f, r0List),
                    new LOD(0.12f, new[] { r1Body }),
                    new LOD(0.025f, new[] { r2Body })
                });
                lodGroup.RecalculateBounds();
            }
        }

        private void BuildWaterInChunk(float minX, float minZ, float size, TownRegionData region, Material waterMat)
        {
            float maxX = minX + size;
            float maxZ = minZ + size;
            float centerX = minX + size * 0.5f;
            float centerZ = minZ + size * 0.5f;

            for (int i = 0; i < region.waterPatches.Count; i++)
            {
                var wp = region.waterPatches[i];
                if (wp.centerXZ.x < minX || wp.centerXZ.x >= maxX || wp.centerXZ.y < minZ || wp.centerXZ.y >= maxZ)
                    continue;

                var go = GameObject.CreatePrimitive(PrimitiveType.Cube);
                go.name = $"Water_{wp.id}";
                go.transform.SetParent(transform, false);
                go.transform.localPosition = new Vector3(
                    wp.centerXZ.x - centerX,
                    wp.surfaceY - wp.depthMeters * 0.5f,
                    wp.centerXZ.y - centerZ);
                go.transform.localScale = new Vector3(wp.sizeXZ.x, wp.depthMeters, wp.sizeXZ.y);
                var mr = go.GetComponent<Renderer>();
                mr.sharedMaterial = waterMat;
                mr.shadowCastingMode = ShadowCastingMode.Off;
                var col = go.GetComponent<BoxCollider>();
                col.isTrigger = true;
                go.AddComponent<WaterVolume>();
            }
        }

        private static Renderer MakeTintBox(string name, Transform parent, Vector3 localPos, Vector3 scale, Material sharedMat, Color tint, bool castShadow)
        {
            var go = GameObject.CreatePrimitive(PrimitiveType.Cube);
            go.name = name;
            Destroy(go.GetComponent<Collider>());
            go.transform.SetParent(parent, false);
            go.transform.localPosition = localPos;
            go.transform.localScale = scale;
            var mr = go.GetComponent<MeshRenderer>();
            mr.sharedMaterial = sharedMat;
            mr.shadowCastingMode = castShadow ? ShadowCastingMode.On : ShadowCastingMode.Off;
            PropBlock.Clear();
            PropBlock.SetColor(BaseColorId, tint);
            PropBlock.SetColor(ColorId, tint);
            mr.SetPropertyBlock(PropBlock);
            return mr;
        }

        private void OnDestroy()
        {
            for (int i = 0; i < _ownedMeshes.Count; i++)
            {
                if (_ownedMeshes[i] != null) Destroy(_ownedMeshes[i]);
            }
            _ownedMeshes.Clear();
        }
    }
}
