#if UNITY_EDITOR
using System;
using System.Collections.Generic;
using System.Globalization;
using System.Xml;
using UnityEditor;
using UnityEngine;
using HomeTownStory.Vehicles;
using HomeTownStory.World;

namespace HomeTownStory.Editor
{
    /// <summary>
    /// Imports user-supplied OpenStreetMap (.osm XML) and optional SRTM grayscale heightmap PNG
    /// into any TownRegionData asset (zero hard-coded town names, credits OSM automatically).
    /// NEVER extracts data from Google Maps or Google Earth.
    /// </summary>
    public static class KushalgarhOsmImporter
    {
        private const double EarthRadiusMeters = 6378137.0;

        [MenuItem("HomeTown Story/Phase 3/Import Real OSM (.osm) into Selected Region")]
        public static void ImportOsmIntoSelectedRegion()
        {
            var region = Selection.activeObject as TownRegionData;
            if (region == null)
            {
                if (!Application.isBatchMode) EditorUtility.DisplayDialog(
                    "Select a TownRegionData Asset",
                    "First click a TownRegionData asset (e.g. Assets/HomeTownStory/Config/Region_Kushalgarh.asset) in the Project window, then run this menu item.",
                    "OK");
                return;
            }

            string osmPath = EditorUtility.OpenFilePanel("Select OpenStreetMap (.osm) XML File", "", "osm,xml");
            if (string.IsNullOrEmpty(osmPath)) return;

            var doc = new XmlDocument();
            doc.Load(osmPath);

            var nodes = new Dictionary<long, Vector2>(4096);
            double originLat = region.centerLatitude;
            double originLon = region.centerLongitude;
            double cosLat = Math.Cos(originLat * Math.PI / 180.0);

            foreach (XmlNode n in doc.SelectNodes("//node"))
            {
                if (n.Attributes == null) continue;
                if (!long.TryParse(n.Attributes["id"]?.Value, out long id)) continue;
                if (!double.TryParse(n.Attributes["lat"]?.Value, NumberStyles.Float, CultureInfo.InvariantCulture, out double lat)) continue;
                if (!double.TryParse(n.Attributes["lon"]?.Value, NumberStyles.Float, CultureInfo.InvariantCulture, out double lon)) continue;

                float x = (float)((lon - originLon) * (Math.PI / 180.0) * EarthRadiusMeters * cosLat);
                float z = (float)((lat - originLat) * (Math.PI / 180.0) * EarthRadiusMeters);
                nodes[id] = new Vector2(x, z);
            }

            int roadsAdded = 0;
            int buildingsAdded = 0;
            int watersAdded = 0;
            float half = region.HalfWorldSize;

            region.roads.Clear();
            region.buildings.Clear();
            region.waterPatches.Clear();
            region.landmarks.Clear();

            foreach (XmlNode way in doc.SelectNodes("//way"))
            {
                string wayId = way.Attributes?["id"]?.Value ?? Guid.NewGuid().ToString("N").Substring(0, 6);
                var tags = ReadTags(way);
                var pts = ReadWayPoints(way, nodes);
                if (pts.Count < 2) continue;

                Vector2 avg = ComputeAverage(pts);
                if (Mathf.Abs(avg.x) > half || Mathf.Abs(avg.y) > half) continue;

                if (tags.TryGetValue("highway", out string highway))
                {
                    var tier = ClassifyRoadTier(highway, out float width, out SurfaceType surface);
                    region.roads.Add(new TownRoadSegment
                    {
                        id = $"osm_r_{wayId}",
                        roadName = tags.TryGetValue("name", out string rn) ? rn : highway,
                        tier = tier,
                        surfaceType = surface,
                        widthMeters = width,
                        points = pts.ToArray()
                    });
                    roadsAdded++;
                }
                else if (tags.ContainsKey("building"))
                {
                    bool isWorship = tags.TryGetValue("amenity", out string am) && am == "place_of_worship";
                    Bounds2D b = ComputeBounds(pts);
                    float w = Mathf.Clamp(b.Size.x, 5f, 65f);
                    float d = Mathf.Clamp(b.Size.y, 5f, 65f);
                    float h = EstimateBuildingHeight(tags, isWorship);
                    string label = tags.TryGetValue("name", out string bn) ? bn : (isWorship ? "Place of Worship" : "Building");

                    region.buildings.Add(new TownBuildingData
                    {
                        id = $"osm_b_{wayId}",
                        label = label,
                        category = isWorship ? BuildingCategory.PlaceOfWorship : BuildingCategory.House,
                        centerXZ = b.Center,
                        sizeMeters = new Vector3(w, h, d),
                        yawDegrees = 0f,
                        wallColor = isWorship ? new Color(0.95f, 0.85f, 0.65f) : new Color(0.84f, 0.78f, 0.70f),
                        roofColor = isWorship ? new Color(0.92f, 0.56f, 0.18f) : new Color(0.56f, 0.44f, 0.34f),
                        enterable = false,
                        isProtectedNoWeapon = isWorship
                    });
                    if (isWorship)
                    {
                        region.landmarks.Add(new TownLandmarkIcon
                        {
                            id = $"lm_w_{wayId}",
                            label = label,
                            category = BuildingCategory.PlaceOfWorship,
                            positionXZ = b.Center,
                            iconColor = new Color(0.96f, 0.64f, 0.24f),
                            isProtectedZone = true
                        });
                    }
                    buildingsAdded++;
                }
                else if ((tags.TryGetValue("natural", out string nat) && nat == "water") || tags.ContainsKey("waterway"))
                {
                    Bounds2D b = ComputeBounds(pts);
                    region.waterPatches.Add(new TownWaterPatch
                    {
                        id = $"osm_w_{wayId}",
                        label = tags.TryGetValue("name", out string wn) ? wn : "Water",
                        centerXZ = b.Center,
                        sizeXZ = new Vector2(Mathf.Max(16f, b.Size.x), Mathf.Max(16f, b.Size.y)),
                        surfaceY = 0f,
                        depthMeters = 3.0f
                    });
                    watersAdded++;
                }
            }

            region.attributionCredit = "Map geometry derived from OpenStreetMap (© OpenStreetMap contributors) and SRTM elevation.";
            EditorUtility.SetDirty(region);
            AssetDatabase.SaveAssets();
            if (!Application.isBatchMode) EditorUtility.DisplayDialog(
                "OSM Import Complete",
                $"Imported into {region.displayName}:\n• Roads: {roadsAdded}\n• Buildings: {buildingsAdded}\n• Water patches: {watersAdded}\n\nOpenStreetMap attribution updated automatically.",
                "OK");
        }

        [MenuItem("HomeTown Story/Phase 3/Import SRTM Heightmap PNG into Selected Region")]
        public static void ImportSrtmPngIntoSelectedRegion()
        {
            var region = Selection.activeObject as TownRegionData;
            if (region == null)
            {
                if (!Application.isBatchMode) EditorUtility.DisplayDialog("Select a TownRegionData Asset", "Select a TownRegionData asset first.", "OK");
                return;
            }

            string pngPath = EditorUtility.OpenFilePanel("Select Grayscale SRTM Heightmap PNG", "", "png");
            if (string.IsNullOrEmpty(pngPath)) return;

            byte[] bytes = System.IO.File.ReadAllBytes(pngPath);
            var tex = new Texture2D(2, 2);
            tex.LoadImage(bytes);
            int res = Mathf.Clamp(Mathf.Min(tex.width, tex.height), 32, 256);
            var samples = new float[res * res];
            float span = region.maxElevationMeters - region.minElevationMeters;

            for (int z = 0; z < res; z++)
            {
                for (int x = 0; x < res; x++)
                {
                    float u = x / (float)(res - 1);
                    float v = z / (float)(res - 1);
                    float g = tex.GetPixelBilinear(u, v).grayscale;
                    samples[z * res + x] = region.minElevationMeters + g * span;
                }
            }

            UnityEngine.Object.DestroyImmediate(tex);
            region.useImportedHeightGrid = true;
            region.heightGridResolution = res;
            region.heightSamples = samples;
            EditorUtility.SetDirty(region);
            AssetDatabase.SaveAssets();
            if (!Application.isBatchMode) EditorUtility.DisplayDialog("SRTM Imported", $"Loaded {res}x{res} elevation grid into {region.displayName}.", "OK");
        }

        private static Dictionary<string, string> ReadTags(XmlNode way)
        {
            var d = new Dictionary<string, string>(8);
            foreach (XmlNode tag in way.SelectNodes("tag"))
            {
                string k = tag.Attributes?["k"]?.Value;
                string v = tag.Attributes?["v"]?.Value;
                if (!string.IsNullOrEmpty(k) && v != null) d[k] = v;
            }
            return d;
        }

        private static List<Vector2> ReadWayPoints(XmlNode way, Dictionary<long, Vector2> nodes)
        {
            var pts = new List<Vector2>(12);
            foreach (XmlNode nd in way.SelectNodes("nd"))
            {
                if (long.TryParse(nd.Attributes?["ref"]?.Value, out long nid) && nodes.TryGetValue(nid, out var p))
                    pts.Add(p);
            }
            return pts;
        }

        private static RoadTier ClassifyRoadTier(string hw, out float width, out SurfaceType surf)
        {
            surf = SurfaceType.Asphalt;
            switch (hw)
            {
                case "trunk":
                case "primary":
                    width = 12f; return RoadTier.Highway;
                case "secondary":
                case "tertiary":
                    width = 9f; return RoadTier.MainBazaar;
                case "track":
                case "path":
                    width = 5.5f; surf = SurfaceType.Dirt; return RoadTier.DirtTrack;
                default:
                    width = 6.5f; return RoadTier.LocalLane;
            }
        }

        private static float EstimateBuildingHeight(Dictionary<string, string> tags, bool isWorship)
        {
            if (isWorship) return 10f;
            if (tags.TryGetValue("building:levels", out string lvl) && int.TryParse(lvl, out int levels))
                return Mathf.Clamp(levels * 3.4f, 3.5f, 18f);
            return 6.5f;
        }

        private static Vector2 ComputeAverage(List<Vector2> pts)
        {
            Vector2 sum = Vector2.zero;
            for (int i = 0; i < pts.Count; i++) sum += pts[i];
            return sum / pts.Count;
        }

        private readonly struct Bounds2D
        {
            public readonly Vector2 Center;
            public readonly Vector2 Size;
            public Bounds2D(Vector2 c, Vector2 s) { Center = c; Size = s; }
        }

        private static Bounds2D ComputeBounds(List<Vector2> pts)
        {
            float minX = pts[0].x, maxX = pts[0].x, minZ = pts[0].y, maxZ = pts[0].y;
            for (int i = 1; i < pts.Count; i++)
            {
                if (pts[i].x < minX) minX = pts[i].x;
                if (pts[i].x > maxX) maxX = pts[i].x;
                if (pts[i].y < minZ) minZ = pts[i].y;
                if (pts[i].y > maxZ) maxZ = pts[i].y;
            }
            return new Bounds2D(new Vector2((minX + maxX) * 0.5f, (minZ + maxZ) * 0.5f), new Vector2(maxX - minX, maxZ - minZ));
        }
    }
}
#endif
