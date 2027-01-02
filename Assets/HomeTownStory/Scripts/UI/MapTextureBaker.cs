using UnityEngine;
using HomeTownStory.World;

namespace HomeTownStory.UI
{
    /// <summary>
    /// Bakes a crisp top-down map texture directly from TownRegionData once per region load.
    /// Eliminates a second rendering Camera, saving huge GPU/draw-call budget on 4 GB RAM phones.
    /// </summary>
    public static class MapTextureBaker
    {
        public static Texture2D BakeRegionTexture(TownRegionData region, int resolution)
        {
            int res = Mathf.Clamp(resolution, 256, 1024);
            var tex = new Texture2D(res, res, TextureFormat.RGBA32, false)
            {
                name = $"BakedMap_{region.regionId}",
                wrapMode = TextureWrapMode.Clamp,
                filterMode = FilterMode.Bilinear
            };

            var pixels = new Color32[res * res];
            float inv = 1f / (res - 1);
            float worldSize = Mathf.Max(100f, region.worldSizeMeters);
            float half = region.HalfWorldSize;

            // 1. Base terrain + subtle hill elevation shading
            Color32 gridCol = new Color32(52, 62, 74, 255);
            for (int y = 0; y < res; y++)
            {
                float wz = (y * inv) * worldSize - half;
                bool isGridZ = (Mathf.Abs(wz) % 200f) < (worldSize * inv * 1.4f);
                for (int x = 0; x < res; x++)
                {
                    float wx = (x * inv) * worldSize - half;
                    float h = region.SampleHeight(wx, wz);
                    float dist = Mathf.Sqrt(wx * wx + wz * wz);
                    bool inCore = dist < region.flatTownCoreRadiusMeters;

                    byte r, g, b;
                    if (inCore)
                    {
                        r = 46; g = 52; b = 60;
                    }
                    else
                    {
                        float t = Mathf.Clamp01(h / Mathf.Max(1f, region.outerHillHeightMeters));
                        r = (byte)Mathf.Lerp(40, 88, t);
                        g = (byte)Mathf.Lerp(56, 76, t);
                        b = (byte)Mathf.Lerp(44, 58, t);
                    }

                    bool isGridX = (Mathf.Abs(wx) % 200f) < (worldSize * inv * 1.4f);
                    int idx = y * res + x;
                    pixels[idx] = (isGridX || isGridZ) ? Color32.Lerp(new Color32(r, g, b, 255), gridCol, 0.35f) : new Color32(r, g, b, 255);
                }
            }

            // 2. Water patches
            Color32 waterCol = new Color32(34, 132, 186, 255);
            for (int i = 0; i < region.waterPatches.Count; i++)
            {
                var wp = region.waterPatches[i];
                FillRectWorld(pixels, res, region, wp.centerXZ, wp.sizeXZ, 0f, waterCol);
            }

            // 3. Roads (drawn in tier order so highways and bazaar streets stand out cleanly)
            for (int tier = 3; tier >= 0; tier--)
            {
                for (int r = 0; r < region.roads.Count; r++)
                {
                    var road = region.roads[r];
                    if ((int)road.tier != tier || road.points == null || road.points.Length < 2) continue;
                    Color32 rc = road.tier == RoadTier.Highway
                        ? new Color32(236, 186, 92, 255)
                        : road.tier == RoadTier.MainBazaar
                            ? new Color32(204, 210, 220, 255)
                            : road.tier == RoadTier.DirtTrack
                                ? new Color32(154, 122, 86, 255)
                                : new Color32(156, 166, 182, 255);
                    float pxWidth = Mathf.Max(2f, (road.widthMeters / worldSize) * res * 1.25f);
                    for (int i = 0; i < road.points.Length - 1; i++)
                    {
                        Vector2 p0 = region.WorldToMapUV(road.points[i].x, road.points[i].y) * (res - 1);
                        Vector2 p1 = region.WorldToMapUV(road.points[i + 1].x, road.points[i + 1].y) * (res - 1);
                        DrawThickLine(pixels, res, p0, p1, pxWidth * 0.5f, rc);
                    }
                }
            }

            // 4. Buildings (with subtle category tinting)
            for (int i = 0; i < region.buildings.Count; i++)
            {
                var b = region.buildings[i];
                Color32 bc = b.isProtectedNoWeapon
                    ? new Color32(246, 162, 62, 255)
                    : b.category == BuildingCategory.PoliceStation
                        ? new Color32(59, 130, 246, 255)
                        : b.category == BuildingCategory.Hospital
                            ? new Color32(239, 68, 68, 255)
                            : b.category == BuildingCategory.Safehouse
                                ? new Color32(34, 197, 94, 255)
                                : new Color32(102, 114, 132, 255);
                FillRectWorld(pixels, res, region, b.centerXZ, new Vector2(b.sizeMeters.x, b.sizeMeters.z), b.yawDegrees, bc);
            }

            tex.SetPixels32(pixels);
            tex.Apply(false, true);
            return tex;
        }

        private static void DrawThickLine(Color32[] pixels, int res, Vector2 a, Vector2 b, float radius, Color32 col)
        {
            float dist = Vector2.Distance(a, b);
            int steps = Mathf.Max(1, Mathf.CeilToInt(dist));
            int ir = Mathf.CeilToInt(radius);
            float rSq = radius * radius;
            for (int s = 0; s <= steps; s++)
            {
                float t = s / (float)steps;
                int cx = Mathf.RoundToInt(Mathf.Lerp(a.x, b.x, t));
                int cy = Mathf.RoundToInt(Mathf.Lerp(a.y, b.y, t));
                for (int dy = -ir; dy <= ir; dy++)
                {
                    int py = cy + dy;
                    if (py < 0 || py >= res) continue;
                    for (int dx = -ir; dx <= ir; dx++)
                    {
                        int px = cx + dx;
                        if (px < 0 || px >= res) continue;
                        if (dx * dx + dy * dy <= rSq)
                            pixels[py * res + px] = col;
                    }
                }
            }
        }

        private static void FillRectWorld(Color32[] pixels, int res, TownRegionData region, Vector2 centerXZ, Vector2 sizeXZ, float yawDeg, Color32 col)
        {
            float rad = yawDeg * Mathf.Deg2Rad;
            float cos = Mathf.Cos(rad);
            float sin = Mathf.Sin(rad);
            float hx = sizeXZ.x * 0.5f;
            float hz = sizeXZ.y * 0.5f;
            float extent = Mathf.Max(hx, hz) * 1.45f;

            Vector2 uvMin = region.WorldToMapUV(centerXZ.x - extent, centerXZ.y - extent);
            Vector2 uvMax = region.WorldToMapUV(centerXZ.x + extent, centerXZ.y + extent);
            int x0 = Mathf.Clamp(Mathf.FloorToInt(uvMin.x * (res - 1)), 0, res - 1);
            int x1 = Mathf.Clamp(Mathf.CeilToInt(uvMax.x * (res - 1)), 0, res - 1);
            int y0 = Mathf.Clamp(Mathf.FloorToInt(uvMin.y * (res - 1)), 0, res - 1);
            int y1 = Mathf.Clamp(Mathf.CeilToInt(uvMax.y * (res - 1)), 0, res - 1);

            float worldSize = region.worldSizeMeters;
            float half = region.HalfWorldSize;
            float inv = 1f / (res - 1);

            for (int py = y0; py <= y1; py++)
            {
                float wz = py * inv * worldSize - half - centerXZ.y;
                for (int px = x0; px <= x1; px++)
                {
                    float wx = px * inv * worldSize - half - centerXZ.x;
                    float lx = wx * cos - wz * sin;
                    float lz = wx * sin + wz * cos;
                    if (Mathf.Abs(lx) <= hx && Mathf.Abs(lz) <= hz)
                        pixels[py * res + px] = col;
                }
            }
        }
    }
}
