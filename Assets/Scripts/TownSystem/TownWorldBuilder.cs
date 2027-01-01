using System;
using System.Collections.Generic;
using HomeTownStory.Core;
using HomeTownStory.World;
using UnityEngine;

namespace HomeTownStory.TownSystem
{
    [Serializable] class OsmPointJson { public float x; public float y; }
    [Serializable] class OsmRoadJson { public string roadName; public float width; public bool isMainRoad; public List<OsmPointJson> points; }
    [Serializable] class OsmPlaceJson { public string name; public string kind; public float x; public float z; }
    [Serializable] class OsmWaterJson { public string name; public float cx; public float cz; public float sx; public float sz; }
    [Serializable] class OsmTown5KmJson
    {
        public string townName;
        public float radiusMeters;
        public List<OsmRoadJson> roads;
        public List<OsmPlaceJson> places;
        public List<OsmWaterJson> water;
    }

    /// <summary>
    /// Constructs a gorgeous golden-hour voxel/low-poly town up to 5 km radius (10 km x 10 km).
    /// - Loads real OpenStreetMap 5 km road/water/village data if present in Resources/TownData
    /// - GUARANTEES zero buildings overlap ANY road (segment clearance check!)
    /// - Smooth flat road overlays (NO blocking curb lip colliders) so bikes/cars never snag off-road!
    /// - Tileable procedural textures + streetlights, canopies, rooftop water tanks, distant hills
    /// </summary>
    public class TownWorldBuilder : MonoBehaviour
    {
        public List<TownRoadSegment> AllRenderedRoads { get; private set; } = new List<TownRoadSegment>();
        public List<TownBuildingSpec> AllPlacedBuildings { get; private set; } = new List<TownBuildingSpec>();
        public List<Bounds> AllWaterBounds { get; private set; } = new List<Bounds>();
        public float WorldRadiusMeters { get; private set; } = 5000f;

        private Transform _worldRoot;
        private readonly Dictionary<string, Material> _matCache = new Dictionary<string, Material>();

        public Transform BuildWorld(TownPackData pack)
        {
            if (_worldRoot != null)
                Destroy(_worldRoot.gameObject);

            _worldRoot = new GameObject($"TownWorld_{pack.townId}").transform;
            _worldRoot.SetParent(transform, false);

            AllRenderedRoads.Clear();
            AllPlacedBuildings.Clear();
            AllWaterBounds.Clear();

            // Merge base pack roads with real 5km OSM dataset when available
            AllRenderedRoads.AddRange(pack.roads);
            var extraWater = new List<TownWaterBodySpec>();
            var places = new List<OsmPlaceJson>();
            TryLoad5KmOsmData(pack.townId, AllRenderedRoads, extraWater, places);

            WorldRadiusMeters = 5000f;

            SetupGoldenHourLighting();
            BuildContinuousGround(WorldRadiusMeters);
            BuildRoadsFlat(AllRenderedRoads);
            BuildWaterBodies(pack.waterBodies, extraWater);
            BuildClearedBuildings(pack.buildings, AllRenderedRoads);
            BuildOsmRealFootprints(pack.townId, AllRenderedRoads);
            BuildDenseStreetBlocks(AllRenderedRoads);
            BuildCityLandmarksAndProps();
            BuildAirSeaHubs();
            BuildVillageMarkers(places);
            BuildElevationTerrain(pack.townId, WorldRadiusMeters);
            BuildTreesCleared(pack.trees, AllRenderedRoads, AllPlacedBuildings);

            return _worldRoot;
        }

        private void TryLoad5KmOsmData(string townId, List<TownRoadSegment> roadsOut, List<TownWaterBodySpec> waterOut, List<OsmPlaceJson> placesOut)
        {
            // Load real Kushalgarh 4km exact OSM vectors FIRST (23.1915 N, 74.4535 E), fallback to 5km dataset
            var ta = Resources.Load<TextAsset>($"TownData/{townId}_4km_unity") ?? Resources.Load<TextAsset>($"TownData/{townId}_5km_unity");
            if (ta == null || string.IsNullOrWhiteSpace(ta.text)) return;

            try
            {
                var data = JsonUtility.FromJson<OsmTown5KmJson>(ta.text);
                if (data == null) return;

                if (data.roads != null)
                {
                    foreach (var r in data.roads)
                    {
                        if (r.points == null || r.points.Count < 2) continue;
                        var seg = new TownRoadSegment
                        {
                            roadName = string.IsNullOrEmpty(r.roadName) ? "Road" : r.roadName,
                            width = Mathf.Clamp(r.width, 5.5f, 13f),
                            isMainRoad = r.isMainRoad,
                            pointsXZ = new List<Vector2>()
                        };
                        foreach (var p in r.points)
                            seg.pointsXZ.Add(new Vector2(p.x, p.y));
                        roadsOut.Add(seg);
                    }
                }

                if (data.water != null)
                {
                    foreach (var w in data.water)
                    {
                        waterOut.Add(new TownWaterBodySpec
                        {
                            name = w.name,
                            centerXZ = new Vector2(w.cx, w.cz),
                            fallbackSizeXZ = new Vector2(Mathf.Clamp(w.sx, 16f, 260f), Mathf.Clamp(w.sz, 16f, 260f))
                        });
                    }
                }

                if (data.places != null)
                    placesOut.AddRange(data.places);
            }
            catch (Exception ex)
            {
                Debug.LogWarning($"[TownWorldBuilder] Could not parse 5km OSM data: {ex.Message}");
            }
        }

        private Material GetSolidMat(string key, Color color, float smoothness = 0.14f, bool emissive = false)
        {
            if (_matCache.TryGetValue(key, out var existing)) return existing;
            var mat = Palette.CreateMaterial(color, smoothness, 0f, emissive);
            _matCache[key] = mat;
            return mat;
        }

        private Material GetTexturedMat(string key, Color tint, Texture2D tex, Vector2 tiling, float smoothness = 0.12f)
        {
            if (_matCache.TryGetValue(key, out var existing)) return existing;
            var mat = Palette.CreateTexturedMaterial(tint, tex, tiling, smoothness);
            _matCache[key] = mat;
            return mat;
        }

        private void SetupGoldenHourLighting()
        {
            RenderSettings.skybox = Palette.CreateSkyMaterial();
            RenderSettings.ambientMode = UnityEngine.Rendering.AmbientMode.Trilight;
            RenderSettings.ambientSkyColor = Palette.SkyTop * 0.72f;
            RenderSettings.ambientEquatorColor = Palette.SkyHorizon * 0.90f;
            RenderSettings.ambientGroundColor = Palette.ShadowSlate * 0.58f;
            RenderSettings.fog = true;
            RenderSettings.fogMode = FogMode.Linear;
            RenderSettings.fogColor = Palette.SkyHorizon;
            RenderSettings.fogStartDistance = 140f;
            RenderSettings.fogEndDistance = 950f;

            var sunGo = GameObject.Find("SunLight_Directional");
            if (sunGo == null)
            {
                sunGo = new GameObject("SunLight_Directional");
                var light = sunGo.AddComponent<Light>();
                light.type = LightType.Directional;
            }
            var sun = sunGo.GetComponent<Light>();
            sun.color = Palette.SunWarm;
            sun.intensity = 1.48f;
            sun.shadows = LightShadows.Soft;
            sunGo.transform.rotation = Quaternion.Euler(28f, -42f, 0f);
        }

        private void BuildContinuousGround(float radiusMeters)
        {
            float size = radiusMeters * 2f; // 10,000m x 10,000m (5 km radius)
            var ground = GameObject.CreatePrimitive(PrimitiveType.Cube);
            ground.name = "Ground_Base";
            ground.transform.SetParent(_worldRoot, false);
            ground.transform.position = new Vector3(0f, -0.5f, 0f);
            ground.transform.localScale = new Vector3(size, 1f, size);
            ground.GetComponent<Renderer>().sharedMaterial = GetTexturedMat(
                "ground", Palette.GroundDust, ProceduralVisuals.GetGroundTexture(), new Vector2(850f, 850f), 0.06f);
            ground.isStatic = true;

            // Central park / grass courtyard pads (no colliders so completely flat & smooth)
            Material grassMat = GetTexturedMat("grass", Palette.GrassPatch, ProceduralVisuals.GetGrassTexture(), new Vector2(8f, 8f), 0.05f);
            Vector2[] parkSpots = { new Vector2(-62, -62), new Vector2(64, -64), new Vector2(66, 62), new Vector2(-68, 66) };
            for (int i = 0; i < parkSpots.Length; i++)
            {
                var p = GameObject.CreatePrimitive(PrimitiveType.Cube);
                p.name = $"ParkGrass_{i}";
                p.transform.SetParent(_worldRoot, false);
                p.transform.position = new Vector3(parkSpots[i].x, 0.005f, parkSpots[i].y);
                p.transform.localScale = new Vector3(30f, 0.01f, 24f);
                p.GetComponent<Renderer>().sharedMaterial = grassMat;
                Destroy(p.GetComponent<Collider>());
                p.isStatic = true;
            }
        }

        private void BuildRoadsFlat(List<TownRoadSegment> roads)
        {
            var roadsParent = new GameObject("Roads").transform;
            roadsParent.SetParent(_worldRoot, false);

            Material asphaltMat = GetTexturedMat("asphalt", Palette.RoadAsphalt, ProceduralVisuals.GetAsphaltTexture(), new Vector2(1.5f, 5f), 0.14f);
            Material stripeMat = GetSolidMat("stripe", Palette.RoadStripe, 0.25f);
            Material curbMat = GetSolidMat("curb", Palette.SidewalkStone, 0.08f);
            Material poleMat = GetSolidMat("pole", Palette.TireDark, 0.35f);
            Material lampGlowMat = GetSolidMat("lampGlow", Palette.HeadlightGlow, 0.6f, true);

            int rIdx = 0;
            int lampCount = 0;
            foreach (var road in roads)
            {
                if (road.pointsXZ == null || road.pointsXZ.Count < 2) continue;
                bool nearCenter = false;

                for (int i = 0; i < road.pointsXZ.Count - 1; i++)
                {
                    Vector2 a = road.pointsXZ[i];
                    Vector2 b = road.pointsXZ[i + 1];
                    Vector2 diff = b - a;
                    float len = diff.magnitude;
                    if (len < 1.2f) continue;

                    if (a.magnitude < 220f || b.magnitude < 220f) nearCenter = true;

                    // Layer main roads slightly above local streets to eliminate intersection Z-fighting flicker!
                    float roadY = road.isMainRoad ? 0.022f : 0.013f;
                    Vector3 mid = new Vector3((a.x + b.x) * 0.5f, roadY, (a.y + b.y) * 0.5f);
                    float angleY = Mathf.Atan2(diff.x, diff.y) * Mathf.Rad2Deg;

                    // VISUAL ONLY (no blocking BoxCollider lip -> bikes never get stuck off-road!)
                    var seg = GameObject.CreatePrimitive(PrimitiveType.Cube);
                    seg.name = $"Road_{rIdx}_{i}";
                    seg.transform.SetParent(roadsParent, false);
                    seg.transform.position = mid;
                    seg.transform.rotation = Quaternion.Euler(0f, angleY, 0f);
                    seg.transform.localScale = new Vector3(road.width, 0.016f, len + road.width * 0.55f);
                    seg.GetComponent<Renderer>().sharedMaterial = asphaltMat;
                    Destroy(seg.GetComponent<Collider>());
                    seg.isStatic = true;

                    // Seamless circular junction cap at road endpoints so ALL roads connect with zero corner gaps!
                    if (i == 0 || i == road.pointsXZ.Count - 2 || len >= 8f)
                    {
                        var capA = GameObject.CreatePrimitive(PrimitiveType.Cylinder);
                        capA.name = "RoadCap";
                        capA.transform.SetParent(roadsParent, false);
                        capA.transform.position = new Vector3(a.x, roadY - 0.001f, a.y);
                        capA.transform.localScale = new Vector3(road.width * 1.02f, 0.008f, road.width * 1.02f);
                        capA.GetComponent<Renderer>().sharedMaterial = asphaltMat;
                        Destroy(capA.GetComponent<Collider>());
                        capA.isStatic = true;
                    }
                    if (i == road.pointsXZ.Count - 2)
                    {
                        var capB = GameObject.CreatePrimitive(PrimitiveType.Cylinder);
                        capB.name = "RoadCap";
                        capB.transform.SetParent(roadsParent, false);
                        capB.transform.position = new Vector3(b.x, roadY - 0.001f, b.y);
                        capB.transform.localScale = new Vector3(road.width * 1.02f, 0.008f, road.width * 1.02f);
                        capB.GetComponent<Renderer>().sharedMaterial = asphaltMat;
                        Destroy(capB.GetComponent<Collider>());
                        capB.isStatic = true;
                    }

                    // Soft edge trim (flush with ground)
                    var shoulder = GameObject.CreatePrimitive(PrimitiveType.Cube);
                    shoulder.name = "Shoulder";
                    shoulder.transform.SetParent(roadsParent, false);
                    shoulder.transform.position = new Vector3(mid.x, road.isMainRoad ? 0.008f : 0.004f, mid.z);
                    shoulder.transform.rotation = seg.transform.rotation;
                    shoulder.transform.localScale = new Vector3(road.width + 1.8f, 0.010f, len + road.width * 0.45f);
                    shoulder.GetComponent<Renderer>().sharedMaterial = curbMat;
                    Destroy(shoulder.GetComponent<Collider>());
                    shoulder.isStatic = true;

                    // Center yellow dashed stripes on main roads near town (keep outer 5km lightweight)
                    if (road.isMainRoad && len >= 6f && mid.magnitude < 1600f)
                    {
                        int dashes = Mathf.Clamp(Mathf.FloorToInt(len / 9f), 1, 16);
                        for (int d = 0; d < dashes; d++)
                        {
                            float t = (d + 0.5f) / dashes;
                            Vector2 p = Vector2.Lerp(a, b, t);
                            var dash = GameObject.CreatePrimitive(PrimitiveType.Cube);
                            dash.name = "Stripe";
                            dash.transform.SetParent(roadsParent, false);
                            dash.transform.position = new Vector3(p.x, 0.025f, p.y);
                            dash.transform.rotation = seg.transform.rotation;
                            dash.transform.localScale = new Vector3(0.28f, 0.008f, 3.0f);
                            dash.GetComponent<Renderer>().sharedMaterial = stripeMat;
                            Destroy(dash.GetComponent<Collider>());
                            dash.isStatic = true;
                        }
                    }

                    // Streetlights along central roads
                    if (nearCenter && road.isMainRoad && len >= 18f && lampCount < 28)
                    {
                        Vector2 right = new Vector2(diff.y, -diff.x).normalized;
                        Vector2 lp = Vector2.Lerp(a, b, 0.5f) + right * (road.width * 0.5f + 1.4f);
                        CreateStreetlight(roadsParent, new Vector3(lp.x, 0f, lp.y), poleMat, lampGlowMat);
                        lampCount++;
                    }
                }
                rIdx++;
            }
        }

        private void CreateStreetlight(Transform parent, Vector3 pos, Material poleMat, Material glowMat)
        {
            var root = new GameObject("Streetlight").transform;
            root.SetParent(parent, false);
            root.position = pos;

            var pole = GameObject.CreatePrimitive(PrimitiveType.Cube);
            pole.transform.SetParent(root, false);
            pole.transform.localPosition = new Vector3(0f, 3.1f, 0f);
            pole.transform.localScale = new Vector3(0.18f, 6.2f, 0.18f);
            pole.GetComponent<Renderer>().sharedMaterial = poleMat;
            pole.isStatic = true;

            var arm = GameObject.CreatePrimitive(PrimitiveType.Cube);
            arm.transform.SetParent(root, false);
            arm.transform.localPosition = new Vector3(0f, 6.1f, 0.65f);
            arm.transform.localScale = new Vector3(0.14f, 0.14f, 1.3f);
            arm.GetComponent<Renderer>().sharedMaterial = poleMat;
            Destroy(arm.GetComponent<Collider>());

            var bulb = GameObject.CreatePrimitive(PrimitiveType.Cube);
            bulb.transform.SetParent(root, false);
            bulb.transform.localPosition = new Vector3(0f, 5.95f, 1.15f);
            bulb.transform.localScale = new Vector3(0.36f, 0.14f, 0.36f);
            bulb.GetComponent<Renderer>().sharedMaterial = glowMat;
            Destroy(bulb.GetComponent<Collider>());
        }

        private void BuildWaterBodies(List<TownWaterBodySpec> packWater, List<TownWaterBodySpec> osmWater)
        {
            var waterParent = new GameObject("WaterBodies").transform;
            waterParent.SetParent(_worldRoot, false);
            Material waterMat = GetSolidMat("water", Palette.WaterPond, 0.78f);
            Material ghatMat = GetSolidMat("ghat", Palette.SidewalkStone, 0.1f);

            var combined = new List<TownWaterBodySpec>();
            if (packWater != null) combined.AddRange(packWater);
            if (osmWater != null) combined.AddRange(osmWater);

            foreach (var wb in combined)
            {
                Vector2 center = wb.centerXZ;
                Vector2 size = wb.fallbackSizeXZ;

                var pond = GameObject.CreatePrimitive(PrimitiveType.Cube);
                pond.name = $"Water_{wb.name}";
                pond.transform.SetParent(waterParent, false);
                pond.transform.position = new Vector3(center.x, 0.02f, center.y);
                pond.transform.localScale = new Vector3(size.x, 0.04f, size.y);
                pond.GetComponent<Renderer>().sharedMaterial = waterMat;
                pond.GetComponent<BoxCollider>().isTrigger = true;
                AllWaterBounds.Add(new Bounds(new Vector3(center.x, 0.02f, center.y), new Vector3(size.x, 1.2f, size.y)));

                var rim = GameObject.CreatePrimitive(PrimitiveType.Cube);
                rim.name = $"WaterRim_{wb.name}";
                rim.transform.SetParent(waterParent, false);
                rim.transform.position = new Vector3(center.x, 0.008f, center.y);
                rim.transform.localScale = new Vector3(size.x + 2.6f, 0.015f, size.y + 2.6f);
                rim.GetComponent<Renderer>().sharedMaterial = ghatMat;
                Destroy(rim.GetComponent<Collider>());
                rim.isStatic = true;
            }
        }

        private bool OverlapsAnyRoad(Vector2 center, Vector2 sizeXZ, List<TownRoadSegment> roads, float margin = 2.0f)
        {
            float radius = Mathf.Sqrt(sizeXZ.x * sizeXZ.x + sizeXZ.y * sizeXZ.y) * 0.42f + margin;
            foreach (var r in roads)
            {
                if (r.pointsXZ == null || r.pointsXZ.Count < 2) continue;
                float halfW = r.width * 0.5f;
                for (int i = 0; i < r.pointsXZ.Count - 1; i++)
                {
                    float d = DistancePointToSegment(center, r.pointsXZ[i], r.pointsXZ[i + 1]);
                    if (d < halfW + radius) return true;
                }
            }
            return false;
        }

        private static float DistancePointToSegment(Vector2 p, Vector2 a, Vector2 b)
        {
            Vector2 ab = b - a;
            float sq = ab.sqrMagnitude;
            if (sq < 0.001f) return Vector2.Distance(p, a);
            float t = Mathf.Clamp01(Vector2.Dot(p - a, ab) / sq);
            Vector2 proj = a + ab * t;
            return Vector2.Distance(p, proj);
        }

        private void BuildClearedBuildings(List<TownBuildingSpec> buildings, List<TownRoadSegment> roads)
        {
            var bldParent = new GameObject("Buildings").transform;
            bldParent.SetParent(_worldRoot, false);

            Material roofMat = GetSolidMat("roof", Palette.RoofSlate, 0.14f);
            Material doorMat = GetSolidMat("door", Palette.DoorWood, 0.2f);
            Material winMat = GetSolidMat("window", Palette.WindowGlass, 0.72f);
            Material signMat = GetSolidMat("sign", Palette.AccentMarigold, 0.25f);
            Material safeSignMat = GetSolidMat("safeSign", Palette.SafehouseGreen, 0.30f);
            Material tankMat = GetSolidMat("tank", Palette.TireDark, 0.35f);
            Material awningRed = GetSolidMat("awnRed", Palette.CarRed, 0.15f);
            Material awningGold = GetSolidMat("awnGold", Palette.AccentMarigold, 0.15f);
            Material redCrossMat = GetSolidMat("redCross", Palette.HealthRed, 0.35f);
            Material grassMat = GetTexturedMat("parkGrass", Palette.GrassPatch, ProceduralVisuals.GetGrassTexture(), new Vector2(6f, 6f), 0.08f);
            Material whiteLineMat = GetSolidMat("whiteLine", Palette.TextPrimary, 0.18f);
            Material waterMat = GetSolidMat("fountainWater", Palette.WaterPond, 0.8f);
            Material saffronMat = GetSolidMat("saffron", Palette.AccentMarigold, 0.25f, true);

            // Add zebra crossings & festive bazaar bunting on main intersection
            BuildIntersectionDetails(roads);

            foreach (var raw in buildings)
            {
                Vector2 pos = raw.centerXZ;

                // Automatically push any building away from roads until guaranteed clear!
                if (OverlapsAnyRoad(pos, raw.sizeXZ, roads, 2.2f))
                {
                    bool foundClear = false;
                    for (int ring = 1; ring <= 8 && !foundClear; ring++)
                    {
                        float step = ring * 7f;
                        for (int a = 0; a < 12; a++)
                        {
                            float ang = (a / 12f) * Mathf.PI * 2f;
                            Vector2 cand = raw.centerXZ + new Vector2(Mathf.Cos(ang) * step, Mathf.Sin(ang) * step);
                            if (!OverlapsAnyRoad(cand, raw.sizeXZ, roads, 2.2f) && !OverlapsExistingBuilding(cand, raw.sizeXZ))
                            {
                                pos = cand;
                                foundClear = true;
                                break;
                            }
                        }
                    }
                    if (!foundClear) continue;
                }

                var spec = new TownBuildingSpec
                {
                    id = raw.id, displayName = raw.displayName, category = raw.category,
                    centerXZ = pos, sizeXZ = raw.sizeXZ, height = raw.height,
                    rotationY = raw.rotationY, colorIndex = raw.colorIndex,
                    isEnterable = raw.isEnterable, isProtected = raw.isProtected
                };
                AllPlacedBuildings.Add(spec);

                var root = new GameObject($"Bld_{spec.id}_{spec.displayName}").transform;
                root.SetParent(bldParent, false);
                root.position = new Vector3(spec.centerXZ.x, 0f, spec.centerXZ.y);
                root.rotation = Quaternion.Euler(0f, spec.rotationY, 0f);

                // --- SPECIAL LANDMARK ARCHITECTURES ---
                if (spec.category == BuildingCategory.Stadium)
                {
                    BuildStadium(root, spec, grassMat, whiteLineMat, roofMat, saffronMat);
                    continue;
                }
                if (spec.category == BuildingCategory.Park)
                {
                    BuildPublicPark(root, spec, grassMat, waterMat, doorMat, saffronMat);
                    continue;
                }
                if (spec.category == BuildingCategory.Temple)
                {
                    BuildTemple(root, spec, saffronMat);
                    continue;
                }
                if (spec.category == BuildingCategory.PetrolPump)
                {
                    BuildPetrolPump(root, spec, awningRed, awningGold, whiteLineMat);
                    continue;
                }

                Color wallColor = Palette.GetBuildingWallColor(spec.colorIndex);
                if (spec.category == BuildingCategory.Safehouse) wallColor = Palette.WallCream;
                else if (spec.category == BuildingCategory.Fort) wallColor = Palette.WallSandstone;
                else if (spec.category == BuildingCategory.Hospital) wallColor = Palette.WallCream;
                else if (spec.category == BuildingCategory.PoliceStation) wallColor = Palette.WallIndigo;

                Material wallMat = GetTexturedMat(
                    $"wall_{ColorUtility.ToHtmlStringRGB(wallColor)}_{spec.colorIndex}",
                    wallColor,
                    ProceduralVisuals.GetWallTexture(wallColor, spec.colorIndex),
                    new Vector2(Mathf.Max(1f, spec.sizeXZ.x * 0.25f), Mathf.Max(1f, spec.height * 0.35f)),
                    0.12f);

                var body = GameObject.CreatePrimitive(PrimitiveType.Cube);
                body.name = "Body";
                body.transform.SetParent(root, false);
                body.transform.localPosition = new Vector3(0f, spec.height * 0.5f, 0f);
                body.transform.localScale = new Vector3(spec.sizeXZ.x, spec.height, spec.sizeXZ.y);
                body.GetComponent<Renderer>().sharedMaterial = wallMat;
                body.isStatic = true;

                // Parapet terrace roof rim
                var roof = GameObject.CreatePrimitive(PrimitiveType.Cube);
                roof.name = "RoofTrim";
                roof.transform.SetParent(root, false);
                roof.transform.localPosition = new Vector3(0f, spec.height + 0.28f, 0f);
                roof.transform.localScale = new Vector3(spec.sizeXZ.x + 0.55f, 0.56f, spec.sizeXZ.y + 0.55f);
                roof.GetComponent<Renderer>().sharedMaterial = spec.category == BuildingCategory.Safehouse ? safeSignMat : roofMat;
                Destroy(roof.GetComponent<Collider>());
                roof.isStatic = true;

                // Rooftop water tank detail (iconic Indian town silhouette!)
                if (spec.category != BuildingCategory.Fort)
                {
                    var tank = GameObject.CreatePrimitive(PrimitiveType.Cylinder);
                    tank.transform.SetParent(root, false);
                    tank.transform.localPosition = new Vector3(spec.sizeXZ.x * 0.25f, spec.height + 1.05f, spec.sizeXZ.y * 0.2f);
                    tank.transform.localScale = new Vector3(1.1f, 0.6f, 1.1f);
                    tank.GetComponent<Renderer>().sharedMaterial = tankMat;
                    Destroy(tank.GetComponent<Collider>());
                }

                // Door + shop canopy awning
                var door = GameObject.CreatePrimitive(PrimitiveType.Cube);
                door.transform.SetParent(root, false);
                door.transform.localPosition = new Vector3(0f, 1.3f, -spec.sizeXZ.y * 0.5f - 0.06f);
                door.transform.localScale = new Vector3(1.9f, 2.6f, 0.14f);
                door.GetComponent<Renderer>().sharedMaterial = doorMat;
                Destroy(door.GetComponent<Collider>());

                if (spec.isEnterable || spec.category == BuildingCategory.Market || spec.category == BuildingCategory.Safehouse)
                {
                    var awning = GameObject.CreatePrimitive(PrimitiveType.Cube);
                    awning.transform.SetParent(root, false);
                    awning.transform.localPosition = new Vector3(0f, 2.95f, -spec.sizeXZ.y * 0.5f - 0.85f);
                    awning.transform.localRotation = Quaternion.Euler(16f, 0f, 0f);
                    awning.transform.localScale = new Vector3(Mathf.Min(spec.sizeXZ.x * 0.78f, 7.2f), 0.16f, 1.75f);
                    awning.GetComponent<Renderer>().sharedMaterial = (spec.colorIndex % 2 == 0) ? awningGold : awningRed;
                    Destroy(awning.GetComponent<Collider>());
                }

                // Windows
                int winCount = Mathf.Clamp(Mathf.FloorToInt(spec.sizeXZ.x / 3.8f), 1, 4);
                for (int w = 0; w < winCount; w++)
                {
                    float frac = winCount == 1 ? 0f : Mathf.Lerp(-0.35f, 0.35f, (float)w / (winCount - 1));
                    float wx = frac * spec.sizeXZ.x;
                    if (Mathf.Abs(wx) < 1.4f && spec.height < 6f) continue;

                    var win = GameObject.CreatePrimitive(PrimitiveType.Cube);
                    win.transform.SetParent(root, false);
                    win.transform.localPosition = new Vector3(wx, spec.height >= 6f ? 4.1f : 2.7f, -spec.sizeXZ.y * 0.5f - 0.05f);
                    win.transform.localScale = new Vector3(1.25f, 1.15f, 0.12f);
                    win.GetComponent<Renderer>().sharedMaterial = winMat;
                    Destroy(win.GetComponent<Collider>());
                }

                // Clean sign board + floating label
                var board = GameObject.CreatePrimitive(PrimitiveType.Cube);
                board.transform.SetParent(root, false);
                board.transform.localPosition = new Vector3(0f, Mathf.Min(3.4f, spec.height - 0.25f), -spec.sizeXZ.y * 0.5f - 0.16f);
                board.transform.localScale = new Vector3(Mathf.Min(spec.sizeXZ.x * 0.72f, 6.8f), 0.8f, 0.14f);
                board.GetComponent<Renderer>().sharedMaterial = spec.category == BuildingCategory.Safehouse ? safeSignMat : signMat;
                Destroy(board.GetComponent<Collider>());

                var labelGo = BillboardLabel.Attach(root, spec.displayName, spec.height + 1.8f,
                    spec.category == BuildingCategory.Safehouse ? Palette.SafehouseGreen : Palette.TextPrimary, 78f);

                // Fort corner turrets
                if (spec.category == BuildingCategory.Fort)
                {
                    for (int cx = -1; cx <= 1; cx += 2)
                    {
                        for (int cz = -1; cz <= 1; cz += 2)
                        {
                            var turret = GameObject.CreatePrimitive(PrimitiveType.Cube);
                            turret.transform.SetParent(root, false);
                            turret.transform.localPosition = new Vector3(
                                cx * (spec.sizeXZ.x * 0.48f), spec.height * 0.65f, cz * (spec.sizeXZ.y * 0.48f));
                            turret.transform.localScale = new Vector3(3.6f, spec.height * 1.4f, 3.6f);
                            turret.GetComponent<Renderer>().sharedMaterial = GetSolidMat("fortTurret", Palette.WallTerracotta, 0.12f);
                            turret.isStatic = true;
                        }
                    }
                }
                else if (spec.category == BuildingCategory.Hospital)
                {
                    // Bold Red Cross hospital emblem on facade
                    MakeChildBlock(root, "CrossV", new Vector3(0f, spec.height - 1.5f, -spec.sizeXZ.y * 0.5f - 0.18f), new Vector3(0.65f, 2.2f, 0.14f), redCrossMat);
                    MakeChildBlock(root, "CrossH", new Vector3(0f, spec.height - 1.5f, -spec.sizeXZ.y * 0.5f - 0.18f), new Vector3(2.2f, 0.65f, 0.14f), redCrossMat);
                }
                else if (spec.category == BuildingCategory.BusStand)
                {
                    // Parked colorful Rajasthan town bus right in the bay!
                    Material busBody = GetSolidMat("busBody", Palette.CarRed, 0.35f);
                    Material busTop = GetSolidMat("busTop", Palette.WallCream, 0.25f);
                    MakeChildBlock(root, "ParkedBus", new Vector3(-4f, 1.55f, -spec.sizeXZ.y * 0.5f - 4.2f), new Vector3(8.5f, 2.6f, 2.6f), busBody);
                    MakeChildBlock(root, "ParkedBusTop", new Vector3(-4f, 3.0f, -spec.sizeXZ.y * 0.5f - 4.2f), new Vector3(8.6f, 0.4f, 2.65f), busTop);
                }
            }
        }

        private void BuildIntersectionDetails(List<TownRoadSegment> roads)
        {
            var detailRoot = new GameObject("StreetDetails").transform;
            detailRoot.SetParent(_worldRoot, false);
            Material whiteMat = GetSolidMat("zebra", Palette.TextPrimary, 0.15f);
            Material flagGold = GetSolidMat("flagGold", Palette.AccentMarigold, 0.25f, true);
            Material flagRed = GetSolidMat("flagRed", Palette.CarRed, 0.25f);

            // Zebra crosswalk stripes around central Kushalgarh junction
            for (int i = -3; i <= 3; i++)
            {
                MakeChildBlock(detailRoot, "ZebraN", new Vector3(i * 1.9f, 0.025f, 9.5f), new Vector3(0.9f, 0.008f, 3.0f), whiteMat);
                MakeChildBlock(detailRoot, "ZebraS", new Vector3(i * 1.9f, 0.025f, -9.5f), new Vector3(0.9f, 0.008f, 3.0f), whiteMat);
                MakeChildBlock(detailRoot, "ZebraE", new Vector3(9.5f, 0.025f, i * 1.9f), new Vector3(3.0f, 0.008f, 0.9f), whiteMat);
                MakeChildBlock(detailRoot, "ZebraW", new Vector3(-9.5f, 0.025f, i * 1.9f), new Vector3(3.0f, 0.008f, 0.9f), whiteMat);
            }

            // Festive Main Bazaar marigold bunting flag strings + iconic Chai Tapri & Samosa stalls!
            for (int row = 0; row < 3; row++)
            {
                float x = 18f + row * 16f;
                for (int f = -4; f <= 4; f++)
                {
                    MakeChildBlock(detailRoot, "Bunting", new Vector3(x, 6.2f, f * 1.6f), new Vector3(0.2f, 0.65f, 0.65f), (f % 2 == 0) ? flagGold : flagRed);
                }
            }
            Material woodStall = GetSolidMat("stallWood", Palette.DoorWood, 0.16f);
            Vector3[] stallSpots = { new Vector3(13f, 0f, 8f), new Vector3(-13f, 0f, -6f), new Vector3(28f, 0f, -12f), new Vector3(-22f, 0f, 18f) };
            for (int s = 0; s < stallSpots.Length; s++)
            {
                var st = new GameObject($"ChaiStall_{s}").transform;
                st.SetParent(detailRoot, false);
                st.position = stallSpots[s];
                MakeChildBlock(st, "Counter", new Vector3(0f, 0.55f, 0f), new Vector3(3.2f, 1.1f, 1.4f), woodStall, true);
                MakeChildBlock(st, "PostL", new Vector3(-1.45f, 1.65f, 0f), new Vector3(0.12f, 2.2f, 0.12f), woodStall, false);
                MakeChildBlock(st, "PostR", new Vector3(1.45f, 1.65f, 0f), new Vector3(0.12f, 2.2f, 0.12f), woodStall, false);
                MakeChildBlock(st, "Tarp", new Vector3(0f, 2.75f, 0f), new Vector3(3.6f, 0.14f, 2.0f), (s % 2 == 0) ? flagGold : flagRed, false);
                BillboardLabel.Attach(st, s % 2 == 0 ? "CHAI TAPRI" : "SAMOSA CART", 3.3f, Palette.AccentMarigold, 28f);
            }
        }

        private void BuildStadium(Transform root, TownBuildingSpec spec, Material turf, Material lineMat, Material standMat, Material glowMat)
        {
            // Big lush cricket / football ground (flat, drivable, walkable!)
            MakeChildBlock(root, "Turf", new Vector3(0f, 0.015f, 0f), new Vector3(spec.sizeXZ.x, 0.03f, spec.sizeXZ.y), turf, false);
            MakeChildBlock(root, "CricketPitch", new Vector3(0f, 0.035f, 0f), new Vector3(14f, 0.02f, 4.2f), GetSolidMat("pitch", Palette.WallSandstone, 0.08f), false);
            MakeChildBlock(root, "MidLine", new Vector3(0f, 0.036f, 0f), new Vector3(0.4f, 0.02f, spec.sizeXZ.y * 0.85f), lineMat, false);

            // Spectator stands on North & South sides
            MakeChildBlock(root, "StandN", new Vector3(0f, 2.8f, spec.sizeXZ.y * 0.5f + 2.6f), new Vector3(spec.sizeXZ.x * 0.88f, 5.6f, 5.5f), standMat, true);
            MakeChildBlock(root, "StandS", new Vector3(0f, 2.8f, -spec.sizeXZ.y * 0.5f - 2.6f), new Vector3(spec.sizeXZ.x * 0.88f, 5.6f, 5.5f), standMat, true);

            // 4 tall stadium floodlight towers
            for (int cx = -1; cx <= 1; cx += 2)
            {
                for (int cz = -1; cz <= 1; cz += 2)
                {
                    Vector3 basePos = new Vector3(cx * (spec.sizeXZ.x * 0.48f), 0f, cz * (spec.sizeXZ.y * 0.48f));
                    MakeChildBlock(root, "Tower", basePos + new Vector3(0f, 9f, 0f), new Vector3(0.8f, 18f, 0.8f), standMat, true);
                    MakeChildBlock(root, "FloodLamp", basePos + new Vector3(0f, 18.2f, 0f), new Vector3(3.2f, 1.4f, 1.2f), glowMat, false);
                }
            }
            AddSignText(root, spec.displayName, 14f, Palette.SafehouseGreen);
        }

        private void BuildPublicPark(Transform root, TownBuildingSpec spec, Material turf, Material waterMat, Material woodMat, Material goldMat)
        {
            MakeChildBlock(root, "ParkTurf", new Vector3(0f, 0.015f, 0f), new Vector3(spec.sizeXZ.x, 0.03f, spec.sizeXZ.y), turf, false);
            Material pathMat = GetSolidMat("parkPath", Palette.SidewalkStone, 0.1f);
            MakeChildBlock(root, "WalkEW", new Vector3(0f, 0.025f, 0f), new Vector3(spec.sizeXZ.x * 0.95f, 0.02f, 3.2f), pathMat, false);
            MakeChildBlock(root, "WalkNS", new Vector3(0f, 0.025f, 0f), new Vector3(3.2f, 0.02f, spec.sizeXZ.y * 0.95f), pathMat, false);

            // Central water fountain
            MakeChildBlock(root, "FountainRim", new Vector3(0f, 0.45f, 0f), new Vector3(6.2f, 0.9f, 6.2f), pathMat, true);
            MakeChildBlock(root, "FountainWater", new Vector3(0f, 0.92f, 0f), new Vector3(5.2f, 0.15f, 5.2f), waterMat, false);
            MakeChildBlock(root, "FountainSpire", new Vector3(0f, 1.9f, 0f), new Vector3(0.9f, 2.2f, 0.9f), goldMat, false);

            // Benches
            MakeChildBlock(root, "Bench1", new Vector3(-7f, 0.45f, 5f), new Vector3(3.2f, 0.6f, 0.9f), woodMat, true);
            MakeChildBlock(root, "Bench2", new Vector3(7f, 0.45f, -5f), new Vector3(3.2f, 0.6f, 0.9f), woodMat, true);
            AddSignText(root, spec.displayName, 6.5f, Palette.SafehouseGreen);
        }

        private void BuildTemple(Transform root, TownBuildingSpec spec, Material saffronMat)
        {
            Material stoneMat = GetSolidMat("templeStone", Palette.WallCream, 0.18f);
            Material baseMat = GetSolidMat("templeBase", Palette.WallSandstone, 0.14f);
            // Raised stepped platform (isProtected = true)
            MakeChildBlock(root, "Plinth", new Vector3(0f, 1.0f, 0f), new Vector3(spec.sizeXZ.x, 2.0f, spec.sizeXZ.y), baseMat, true);
            MakeChildBlock(root, "Sanctum", new Vector3(0f, 4.4f, 0f), new Vector3(spec.sizeXZ.x * 0.68f, 4.8f, spec.sizeXZ.y * 0.68f), stoneMat, true);
            // Stepped Shikhara spire
            MakeChildBlock(root, "Spire1", new Vector3(0f, 7.6f, 0f), new Vector3(spec.sizeXZ.x * 0.50f, 2.2f, spec.sizeXZ.y * 0.50f), stoneMat, false);
            MakeChildBlock(root, "Spire2", new Vector3(0f, 9.6f, 0f), new Vector3(spec.sizeXZ.x * 0.34f, 2.0f, spec.sizeXZ.y * 0.34f), baseMat, false);
            MakeChildBlock(root, "Spire3", new Vector3(0f, 11.4f, 0f), new Vector3(spec.sizeXZ.x * 0.18f, 1.8f, spec.sizeXZ.y * 0.18f), saffronMat, false);
            MakeChildBlock(root, "FlagPole", new Vector3(0f, 13.6f, 0f), new Vector3(0.20f, 3.0f, 0.20f), saffronMat, false);
            MakeChildBlock(root, "Dhwaj", new Vector3(0.95f, 14.5f, 0f), new Vector3(1.8f, 0.9f, 0.12f), saffronMat, false);
            AddSignText(root, spec.displayName, 16.5f, Palette.AccentMarigold);
        }

        private void BuildPetrolPump(Transform root, TownBuildingSpec spec, Material redMat, Material goldMat, Material whiteMat)
        {
            MakeChildBlock(root, "Canopy", new Vector3(0f, 4.6f, 0f), new Vector3(spec.sizeXZ.x, 0.7f, spec.sizeXZ.y), whiteMat, false);
            MakeChildBlock(root, "CanopyBand", new Vector3(0f, 4.95f, 0f), new Vector3(spec.sizeXZ.x + 0.2f, 0.35f, spec.sizeXZ.y + 0.2f), redMat, false);
            MakeChildBlock(root, "PillarL", new Vector3(-spec.sizeXZ.x * 0.38f, 2.3f, 0f), new Vector3(0.7f, 4.6f, 0.7f), whiteMat, true);
            MakeChildBlock(root, "PillarR", new Vector3(spec.sizeXZ.x * 0.38f, 2.3f, 0f), new Vector3(0.7f, 4.6f, 0.7f), whiteMat, true);
            MakeChildBlock(root, "Pump1", new Vector3(-2.5f, 1.1f, 0f), new Vector3(0.9f, 2.2f, 0.8f), goldMat, true);
            MakeChildBlock(root, "Pump2", new Vector3(2.5f, 1.1f, 0f), new Vector3(0.9f, 2.2f, 0.8f), redMat, true);
            AddSignText(root, spec.displayName, 6.8f, Palette.AccentMarigold);
        }

        private void MakeChildBlock(Transform parent, string name, Vector3 localPos, Vector3 localScale, Material mat, bool solid = false)
        {
            var c = GameObject.CreatePrimitive(PrimitiveType.Cube);
            c.name = name;
            c.transform.SetParent(parent, false);
            c.transform.localPosition = localPos;
            c.transform.localScale = localScale;
            c.GetComponent<Renderer>().sharedMaterial = mat;
            if (!solid) Destroy(c.GetComponent<Collider>());
            else c.isStatic = true;
        }

        private void AddSignText(Transform parent, string text, float y, Color color)
        {
            BillboardLabel.Attach(parent, text, y, color, 88f);
        }

        [Serializable] class OsmBldItem { public float cx; public float cz; public float sx; public float sz; public float h; public string name; }
        [Serializable] class OsmBldList { public List<OsmBldItem> buildings; }

        private void BuildOsmRealFootprints(string townId, List<TownRoadSegment> roads)
        {
            // Merge exact 4km OSM footprints (true GPS positions) first, fallback to legacy list
            var ta = Resources.Load<TextAsset>($"TownData/{townId}_4km_unity") ?? Resources.Load<TextAsset>($"TownData/{townId}_osm_buildings");
            if (ta == null || string.IsNullOrWhiteSpace(ta.text)) return;
            try
            {
                var data = JsonUtility.FromJson<OsmBldList>(ta.text);
                if (data == null || data.buildings == null) return;
                var root = new GameObject("OSMRealBuildings").transform;
                root.SetParent(_worldRoot, false);
                Material roofMat = GetSolidMat("roof", Palette.RoofSlate, 0.12f);

                int idx = 0;
                foreach (var b in data.buildings)
                {
                    Vector2 c = new Vector2(b.cx, b.cz);
                    Vector2 sz = new Vector2(Mathf.Clamp(b.sx, 6f, 26f), Mathf.Clamp(b.sz, 6f, 26f));
                    if (OverlapsAnyRoad(c, sz, roads, 2.0f) || OverlapsExistingBuilding(c, sz)) continue;

                    Color wc = Palette.GetBuildingWallColor(idx++);
                    var go = GameObject.CreatePrimitive(PrimitiveType.Cube);
                    go.name = "Body";
                    go.transform.SetParent(root, false);
                    go.transform.position = new Vector3(c.x, b.h * 0.5f, c.y);
                    go.transform.localScale = new Vector3(sz.x, b.h, sz.y);
                    go.GetComponent<Renderer>().sharedMaterial = GetTexturedMat($"osmWall_{idx % 4}", wc, ProceduralVisuals.GetWallTexture(wc, idx), new Vector2(2f, 2f), 0.12f);
                    go.isStatic = true;

                    var rf = GameObject.CreatePrimitive(PrimitiveType.Cube);
                    rf.transform.SetParent(root, false);
                    rf.transform.position = new Vector3(c.x, b.h + 0.25f, c.y);
                    rf.transform.localScale = new Vector3(sz.x + 0.4f, 0.5f, sz.y + 0.4f);
                    rf.GetComponent<Renderer>().sharedMaterial = roofMat;
                    Destroy(rf.GetComponent<Collider>());
                }
            }
            catch (Exception ex)
            {
                Debug.LogWarning($"[TownWorldBuilder] OSM footprints skip: {ex.Message}");
            }
        }

        private void BuildAirSeaHubs()
        {
            var root = new GameObject("AirSeaHubs").transform;
            root.SetParent(_worldRoot, false);
            Material asphalt = GetSolidMat("runway", Palette.RoadAsphalt, 0.12f);
            Material white = GetSolidMat("rwLine", Palette.TextPrimary, 0.15f);
            Material wood = GetSolidMat("dockWood", Palette.DoorWood, 0.15f);
            Material yellow = GetSolidMat("heliY", Palette.AccentMarigold, 0.3f);

            // Mini Airstrip (South-East edge)
            MakeChildBlock(root, "Airstrip", new Vector3(165f, 0.015f, -120f), new Vector3(24f, 0.03f, 110f), asphalt, false);
            MakeChildBlock(root, "AirstripLine", new Vector3(165f, 0.035f, -120f), new Vector3(0.8f, 0.02f, 92f), white, false);
            BillboardLabel.Attach(root, "AIRSTRIP", 5f, Palette.AccentMarigold, 140f).transform.position = new Vector3(165f, 5f, -120f);

            // Helipad (Near Stadium)
            MakeChildBlock(root, "Helipad", new Vector3(134f, 0.02f, 92f), new Vector3(18f, 0.04f, 18f), asphalt, false);
            MakeChildBlock(root, "HeliH", new Vector3(134f, 0.042f, 92f), new Vector3(8f, 0.02f, 1.5f), yellow, false);
            BillboardLabel.Attach(root, "HELIPAD", 5f, Palette.AccentMarigold, 120f).transform.position = new Vector3(134f, 5f, 92f);

            // Pond Boat Dock
            MakeChildBlock(root, "BoatDock", new Vector3(-12f, 0.12f, 46f), new Vector3(5f, 0.2f, 12f), wood, false);
        }

        private bool OverlapsExistingBuilding(Vector2 center, Vector2 size)
        {
            foreach (var b in AllPlacedBuildings)
            {
                float minDist = (Mathf.Max(size.x, size.y) + Mathf.Max(b.sizeXZ.x, b.sizeXZ.y)) * 0.52f + 2f;
                if (Vector2.Distance(center, b.centerXZ) < minDist) return true;
            }
            return false;
        }

        private void BuildVillageMarkers(List<OsmPlaceJson> places)
        {
            if (places == null || places.Count == 0) return;
            var parent = new GameObject("Villages_5km").transform;
            parent.SetParent(_worldRoot, false);
            Material hutMat = GetSolidMat("hut", Palette.WallSandstone, 0.1f);
            Material roofMat = GetSolidMat("hutRoof", Palette.WallTerracotta, 0.1f);

            foreach (var p in places)
            {
                if (Vector2.Distance(new Vector2(p.x, p.z), Vector2.zero) < 120f) continue;
                var vRoot = new GameObject($"Village_{p.name}").transform;
                vRoot.SetParent(parent, false);
                vRoot.position = new Vector3(p.x, 0f, p.z);

                // Small cluster of 3 blocky huts marking each real village inside the 5 km radius
                for (int i = 0; i < 3; i++)
                {
                    float ox = (i - 1) * 14f;
                    float oz = (i % 2 == 0) ? 4f : -8f;
                    var h = GameObject.CreatePrimitive(PrimitiveType.Cube);
                    h.transform.SetParent(vRoot, false);
                    h.transform.localPosition = new Vector3(ox, 2.5f, oz);
                    h.transform.localScale = new Vector3(8f, 5f, 7f);
                    h.GetComponent<Renderer>().sharedMaterial = hutMat;
                    h.isStatic = true;

                    var r = GameObject.CreatePrimitive(PrimitiveType.Cube);
                    r.transform.SetParent(vRoot, false);
                    r.transform.localPosition = new Vector3(ox, 5.3f, oz);
                    r.transform.localScale = new Vector3(8.6f, 0.6f, 7.6f);
                    r.GetComponent<Renderer>().sharedMaterial = roofMat;
                    Destroy(r.GetComponent<Collider>());
                }

                BillboardLabel.Attach(vRoot, p.name, 12f, Palette.AccentMarigold, 260f);
            }
        }

        [Serializable] class ElevationGridJson { public float radiusMeters; public int gridSize; public float baseElevationMeters; public List<float> heights; }

        private void BuildDenseStreetBlocks(List<TownRoadSegment> roads)
        {
            if (roads == null || roads.Count == 0) return;
            var root = new GameObject("DenseStreetBlocks").transform;
            root.SetParent(_worldRoot, false);

            Material roofMat = GetSolidMat("roof", Palette.RoofSlate, 0.14f);
            Material doorMat = GetSolidMat("door", Palette.DoorWood, 0.2f);
            Material winMat = GetSolidMat("window", Palette.WindowGlass, 0.72f);
            Material tankMat = GetSolidMat("tank", Palette.TireDark, 0.35f);
            Material awningGold = GetSolidMat("awnGold", Palette.AccentMarigold, 0.15f);
            Material awningRed = GetSolidMat("awnRed", Palette.CarRed, 0.15f);

            int placed = 0;
            const int maxStreetBuildings = 190;
            var rng = new System.Random(231990);

            foreach (var r in roads)
            {
                if (placed >= maxStreetBuildings) break;
                if (r.pointsXZ == null || r.pointsXZ.Count < 2) continue;

                for (int i = 0; i < r.pointsXZ.Count - 1 && placed < maxStreetBuildings; i++)
                {
                    Vector2 a = r.pointsXZ[i];
                    Vector2 b = r.pointsXZ[i + 1];
                    Vector2 diff = b - a;
                    float len = diff.magnitude;
                    if (len < 16f) continue;

                    Vector2 mid = (a + b) * 0.5f;
                    if (mid.magnitude > 760f) continue;

                    Vector2 dir = diff / len;
                    Vector2 right = new Vector2(dir.y, -dir.x);
                    float angleY = Mathf.Atan2(dir.x, dir.y) * Mathf.Rad2Deg;

                    int slots = Mathf.Clamp(Mathf.FloorToInt(len / 20f), 1, 5);
                    for (int s = 0; s < slots && placed < maxStreetBuildings; s++)
                    {
                        float t = (s + 0.5f) / slots;
                        Vector2 onRoad = Vector2.Lerp(a, b, t);

                        for (int side = -1; side <= 1 && placed < maxStreetBuildings; side += 2)
                        {
                            float bw = 9f + (float)rng.NextDouble() * 6f;
                            float bd = 8f + (float)rng.NextDouble() * 5f;
                            int floors = rng.Next(1, 4); // 1–3 story Rajasthani haveli/shop-house feel
                            float bh = floors * 3.8f + 0.4f;
                            float offsetDist = r.width * 0.5f + bw * 0.5f + 4.8f;
                            Vector2 center = onRoad + right * (side * offsetDist);
                            Vector2 sz = new Vector2(bw, bd);

                            if (OverlapsAnyRoad(center, sz, roads, 2.1f) || OverlapsExistingBuilding(center, sz))
                                continue;

                            int cIdx = rng.Next(0, 8);
                            var spec = new TownBuildingSpec
                            {
                                id = $"sb_{placed}", displayName = "", category = BuildingCategory.House,
                                centerXZ = center, sizeXZ = sz, height = bh,
                                rotationY = angleY, colorIndex = cIdx, isEnterable = false, isProtected = false
                            };
                            AllPlacedBuildings.Add(spec);

                            Color wc = Palette.GetBuildingWallColor(cIdx);
                            Material wallMat = GetTexturedMat($"sbWall_{cIdx}", wc, ProceduralVisuals.GetWallTexture(wc, cIdx), new Vector2(2f, floors), 0.12f);

                            var bRoot = new GameObject($"StreetBld_{placed}").transform;
                            bRoot.SetParent(root, false);
                            bRoot.position = new Vector3(center.x, 0f, center.y);
                            bRoot.rotation = Quaternion.Euler(0f, angleY, 0f);

                            var body = GameObject.CreatePrimitive(PrimitiveType.Cube);
                            body.transform.SetParent(bRoot, false);
                            body.transform.localPosition = new Vector3(0f, bh * 0.5f, 0f);
                            body.transform.localScale = new Vector3(bw, bh, bd);
                            body.GetComponent<Renderer>().sharedMaterial = wallMat;
                            body.isStatic = true;

                            // Parapet roof
                            MakeChildBlock(bRoot, "RoofRim", new Vector3(0f, bh + 0.22f, 0f), new Vector3(bw + 0.45f, 0.44f, bd + 0.45f), roofMat, false);

                            // Road-facing side faces inward toward road (-side along local X)
                            float faceX = -side * (bw * 0.5f + 0.08f);
                            // Shop shutter / doorway
                            MakeChildBlock(bRoot, "Door", new Vector3(faceX, 1.3f, 0f), new Vector3(0.14f, 2.5f, 2.2f), doorMat, false);
                            if (placed % 2 == 0)
                            {
                                MakeChildBlock(bRoot, "Awning", new Vector3(faceX - side * 0.72f, 2.8f, 0f), new Vector3(1.5f, 0.14f, bd * 0.68f), (placed % 4 == 0) ? awningGold : awningRed, false);
                            }

                            // Upper floor balcony / jharokha + windows
                            if (floors >= 2)
                            {
                                MakeChildBlock(bRoot, "Balcony", new Vector3(faceX - side * 0.45f, 4.1f, 0f), new Vector3(0.9f, 0.35f, bd * 0.65f), roofMat, false);
                                MakeChildBlock(bRoot, "WinTop", new Vector3(faceX, 5.4f, 0f), new Vector3(0.12f, 1.2f, 1.8f), winMat, false);
                            }
                            if (placed % 3 == 0)
                            {
                                var tank = GameObject.CreatePrimitive(PrimitiveType.Cylinder);
                                tank.transform.SetParent(bRoot, false);
                                tank.transform.localPosition = new Vector3(0f, bh + 0.85f, bd * 0.2f);
                                tank.transform.localScale = new Vector3(0.9f, 0.5f, 0.9f);
                                tank.GetComponent<Renderer>().sharedMaterial = tankMat;
                                Destroy(tank.GetComponent<Collider>());
                            }

                            placed++;
                        }
                    }
                }
            }
        }

        private void BuildCityLandmarksAndProps()
        {
            var root = new GameObject("CityExtraLandmarks").transform;
            root.SetParent(_worldRoot, false);

            Material stone = GetSolidMat("gateStone", Palette.WallSandstone, 0.14f);
            Material cream = GetSolidMat("gateCream", Palette.WallCream, 0.16f);
            Material gold = GetSolidMat("gateGold", Palette.AccentMarigold, 0.35f, true);
            Material red = GetSolidMat("mandiRed", Palette.CarRed, 0.18f);
            Material green = GetSolidMat("mandiGreen", Palette.SafehouseGreen, 0.18f);
            Material roof = GetSolidMat("standRoof", Palette.RoofSlate, 0.16f);
            Material trunk = GetSolidMat("palmTrunk", Palette.TrunkBrown, 0.1f);
            Material leaf = GetSolidMat("palmLeaf", Palette.FoliageNeem, 0.12f);

            // 1. Iconic Kushalgarh Archway Gate spanning the south main entry road!
            var gate = new GameObject("KushalgarhGate").transform;
            gate.SetParent(root, false);
            gate.position = new Vector3(0f, 0f, -88f);
            MakeChildBlock(gate, "PillarL", new Vector3(-9.5f, 5.5f, 0f), new Vector3(2.8f, 11f, 2.8f), stone, true);
            MakeChildBlock(gate, "PillarR", new Vector3(9.5f, 5.5f, 0f), new Vector3(2.8f, 11f, 2.8f), stone, true);
            MakeChildBlock(gate, "ArchBeam", new Vector3(0f, 10.6f, 0f), new Vector3(22.2f, 2.4f, 3.0f), cream, false);
            MakeChildBlock(gate, "DomeL", new Vector3(-9.5f, 12.2f, 0f), new Vector3(3.2f, 2.4f, 3.2f), gold, false);
            MakeChildBlock(gate, "DomeR", new Vector3(9.5f, 12.2f, 0f), new Vector3(3.2f, 2.4f, 3.2f), gold, false);
            BillboardLabel.Attach(gate, "KUSHALGARH GATE", 14.5f, Palette.AccentMarigold, 140f);

            // 2. Central Clock Tower Chowk Landmark
            var tower = new GameObject("ClockTower").transform;
            tower.SetParent(root, false);
            tower.position = new Vector3(22f, 0f, 22f);
            MakeChildBlock(tower, "Base", new Vector3(0f, 1.0f, 0f), new Vector3(6.2f, 2.0f, 6.2f), stone, true);
            MakeChildBlock(tower, "Shaft", new Vector3(0f, 7.5f, 0f), new Vector3(3.4f, 11.5f, 3.4f), cream, true);
            MakeChildBlock(tower, "DialN", new Vector3(0f, 11.5f, 1.78f), new Vector3(1.8f, 1.8f, 0.14f), gold, false);
            MakeChildBlock(tower, "DialS", new Vector3(0f, 11.5f, -1.78f), new Vector3(1.8f, 1.8f, 0.14f), gold, false);
            MakeChildBlock(tower, "Cap", new Vector3(0f, 14.2f, 0f), new Vector3(4.0f, 1.8f, 4.0f), roof, false);
            BillboardLabel.Attach(tower, "CLOCK TOWER", 16.5f, Palette.AccentMarigold, 95f);

            // 3. Colorful Sabzi Mandi (Vegetable & Fruit Market)
            var mandi = new GameObject("SabziMandi").transform;
            mandi.SetParent(root, false);
            mandi.position = new Vector3(48f, 0f, -28f);
            for (int m = 0; m < 4; m++)
            {
                float ox = (m - 1.5f) * 5.2f;
                MakeChildBlock(mandi, "Crate", new Vector3(ox, 0.65f, 0f), new Vector3(3.6f, 1.3f, 2.2f), cream, true);
                MakeChildBlock(mandi, "Canopy", new Vector3(ox, 2.9f, 0f), new Vector3(4.2f, 0.18f, 3.0f), (m % 2 == 0) ? green : red, false);
            }
            BillboardLabel.Attach(mandi, "SABZI MANDI", 4.6f, Palette.SafehouseGreen, 64f);

            // 4. Auto-Rickshaw Stand Shelter
            var autoStand = new GameObject("AutoStand").transform;
            autoStand.SetParent(root, false);
            autoStand.position = new Vector3(-34f, 0f, -38f);
            MakeChildBlock(autoStand, "Roof", new Vector3(0f, 3.4f, 0f), new Vector3(12f, 0.35f, 5.2f), gold, false);
            MakeChildBlock(autoStand, "PostL", new Vector3(-5.2f, 1.7f, 0f), new Vector3(0.35f, 3.4f, 0.35f), roof, true);
            MakeChildBlock(autoStand, "PostR", new Vector3(5.2f, 1.7f, 0f), new Vector3(0.35f, 3.4f, 0.35f), roof, true);
            BillboardLabel.Attach(autoStand, "AUTO STAND", 4.8f, Palette.AccentMarigold, 58f);

            // 4b. Voiced Street Food & Produce Vendors (Panipuri Store, Sabziwala, Falwala, Samosewala!)
            BuildStreetVendorStall(root, "PanipuriStore", new Vector3(14f, 0f, -18f), "PANIPURI STORE", red, gold, new[] { cream, gold, green });
            BuildStreetVendorStall(root, "Sabziwala", new Vector3(36f, 0f, 10f), "SABZIWALA", green, gold, new[] { green, red, GetSolidMat("vOrange", Palette.AccentMarigold, 0.25f) });
            BuildStreetVendorStall(root, "Falwala", new Vector3(-16f, 0f, 12f), "FALWALA", gold, red, new[] { red, GetSolidMat("vYellow", Palette.StaminaYellow, 0.25f), green });
            BuildStreetVendorStall(root, "Samosewala", new Vector3(24f, 0f, -10f), "SAMOSEWALA", GetSolidMat("vTerra", Palette.WallTerracotta, 0.2f), gold, new[] { GetSolidMat("vGold", Palette.AccentMarigold, 0.25f), stone, red });

            // 5. Tall Palm Trees along main boulevard & ponds
            Vector3[] palms = {
                new Vector3(-12f, 0f, -72f), new Vector3(12f, 0f, -72f),
                new Vector3(-12f, 0f, -44f), new Vector3(12f, 0f, -44f),
                new Vector3(40f, 0f, 52f), new Vector3(-40f, 0f, 52f),
                new Vector3(95f, 0f, 36f), new Vector3(-95f, 0f, 24f)
            };
            foreach (var p in palms)
            {
                var pt = new GameObject("PalmTree").transform;
                pt.SetParent(root, false);
                pt.position = p;
                MakeChildBlock(pt, "Trunk", new Vector3(0f, 4.4f, 0f), new Vector3(0.45f, 8.8f, 0.45f), trunk, true);
                MakeChildBlock(pt, "Frond1", new Vector3(0f, 8.9f, 0f), new Vector3(4.6f, 0.25f, 1.1f), leaf, false);
                MakeChildBlock(pt, "Frond2", new Vector3(0f, 8.9f, 0f), new Vector3(1.1f, 0.25f, 4.6f), leaf, false);
                MakeChildBlock(pt, "Crown", new Vector3(0f, 9.5f, 0f), new Vector3(2.2f, 0.6f, 2.2f), leaf, false);
            }
        }

        private void BuildStreetVendorStall(Transform parent, string name, Vector3 pos, string label, Material canopyMat, Material trimMat, Material[] produceMats)
        {
            var st = new GameObject(name).transform;
            st.SetParent(parent, false);
            st.position = pos;
            Material wood = GetSolidMat("vendorWood", Palette.DoorWood, 0.16f);
            Material wheel = GetSolidMat("vendorWheel", Palette.TireDark, 0.15f);
            Material silver = GetSolidMat("vendorSteel", Palette.ChromeSilver, 0.72f);

            MakeChildBlock(st, "CartBase", new Vector3(0f, 0.72f, 0f), new Vector3(3.8f, 0.9f, 1.8f), wood, true);
            MakeChildBlock(st, "Trim", new Vector3(0f, 1.22f, 0f), new Vector3(3.9f, 0.14f, 1.9f), trimMat, false);
            MakeChildBlock(st, "WheelL", new Vector3(-1.55f, 0.30f, 0.95f), new Vector3(0.58f, 0.58f, 0.16f), wheel, false);
            MakeChildBlock(st, "WheelR", new Vector3(1.55f, 0.30f, 0.95f), new Vector3(0.58f, 0.58f, 0.16f), wheel, false);
            MakeChildBlock(st, "PoleL", new Vector3(-1.75f, 1.95f, -0.75f), new Vector3(0.14f, 2.5f, 0.14f), silver, false);
            MakeChildBlock(st, "PoleR", new Vector3(1.75f, 1.95f, -0.75f), new Vector3(0.14f, 2.5f, 0.14f), silver, false);
            MakeChildBlock(st, "Canopy", new Vector3(0f, 3.15f, 0f), new Vector3(4.3f, 0.22f, 2.4f), canopyMat, false);

            // Colorful produce/jars/kadai trays on counter!
            for (int i = 0; i < 3; i++)
            {
                Material tm = (produceMats != null && i < produceMats.Length) ? produceMats[i] : trimMat;
                MakeChildBlock(st, $"Tray_{i}", new Vector3((i - 1) * 1.15f, 1.44f, 0f), new Vector3(0.86f, 0.38f, 0.92f), tm, false);
            }
            BillboardLabel.Attach(st, label, 4.0f, Palette.AccentMarigold, 42f);
        }

        private void BuildElevationTerrain(string townId, float radiusMeters)
        {
            var ta = Resources.Load<TextAsset>($"TownData/{townId}_4km_dem") ?? Resources.Load<TextAsset>($"TownData/{townId}_elevation");
            if (ta == null || string.IsNullOrWhiteSpace(ta.text))
            {
                BuildDistantHills(radiusMeters);
                return;
            }

            try
            {
                var eg = JsonUtility.FromJson<ElevationGridJson>(ta.text);
                if (eg == null || eg.gridSize < 2 || eg.heights == null || eg.heights.Count < eg.gridSize * eg.gridSize)
                {
                    BuildDistantHills(radiusMeters);
                    return;
                }

                // Sample real SRTM 90m grid into a crisp lightweight 44x44 mesh (~3,872 tris)
                int res = 44;
                float size = radiusMeters * 2f;
                float half = radiusMeters;
                float centerElev = SampleBilinear(eg, 0.5f, 0.5f);

                var verts = new Vector3[(res + 1) * (res + 1)];
                var uvs = new Vector2[verts.Length];
                var tris = new int[res * res * 6];

                for (int z = 0; z <= res; z++)
                {
                    float vz = (float)z / res;
                    float wz = Mathf.Lerp(-half, half, vz);
                    for (int x = 0; x <= res; x++)
                    {
                        float vx = (float)x / res;
                        float wx = Mathf.Lerp(-half, half, vx);
                        float dist = Mathf.Sqrt(wx * wx + wz * wz);

                        // Keep central town basin flat so roads/buildings stay completely flush!
                        float blend = Mathf.SmoothStep(0f, 1f, Mathf.InverseLerp(420f, 1900f, dist));
                        float realH = SampleBilinear(eg, vx, vz) - centerElev;
                        // Keep outer Aravalli hills rising naturally above the basin
                        float hillH = Mathf.Max(0f, realH + 28f * blend) * blend * 0.92f;
                        float y = blend <= 0.001f ? -0.14f : Mathf.Lerp(-0.14f, hillH, blend);

                        int idx = z * (res + 1) + x;
                        verts[idx] = new Vector3(wx, y, wz);
                        uvs[idx] = new Vector2(vx * 18f, vz * 18f);
                    }
                }

                int ti = 0;
                for (int z = 0; z < res; z++)
                {
                    for (int x = 0; x < res; x++)
                    {
                        int i0 = z * (res + 1) + x;
                        int i1 = i0 + 1;
                        int i2 = i0 + (res + 1);
                        int i3 = i2 + 1;
                        tris[ti++] = i0; tris[ti++] = i2; tris[ti++] = i1;
                        tris[ti++] = i1; tris[ti++] = i2; tris[ti++] = i3;
                    }
                }

                var mesh = new Mesh { name = "KushalgarhSRTM_Terrain" };
                mesh.vertices = verts;
                mesh.uv = uvs;
                mesh.triangles = tris;
                mesh.RecalculateNormals();
                mesh.RecalculateBounds();

                var go = new GameObject("RealSRTM_Terrain");
                go.transform.SetParent(_worldRoot, false);
                var mf = go.AddComponent<MeshFilter>();
                mf.sharedMesh = mesh;
                var mr = go.AddComponent<MeshRenderer>();
                mr.sharedMaterial = GetTexturedMat("srtmHill", Palette.Hex("#8B846B"), ProceduralVisuals.GetGroundTexture(), new Vector2(24f, 24f), 0.04f);
                go.isStatic = true;
            }
            catch (Exception ex)
            {
                Debug.LogWarning($"[TownWorldBuilder] SRTM elevation fallback: {ex.Message}");
                BuildDistantHills(radiusMeters);
            }
        }

        private static float SampleBilinear(ElevationGridJson eg, float u, float v)
        {
            int n = eg.gridSize;
            float gx = Mathf.Clamp01(u) * (n - 1);
            float gz = Mathf.Clamp01(v) * (n - 1);
            int x0 = Mathf.FloorToInt(gx), z0 = Mathf.FloorToInt(gz);
            int x1 = Mathf.Min(x0 + 1, n - 1), z1 = Mathf.Min(z0 + 1, n - 1);
            float fx = gx - x0, fz = gz - z0;

            float h00 = eg.heights[z0 * n + x0];
            float h10 = eg.heights[z0 * n + x1];
            float h01 = eg.heights[z1 * n + x0];
            float h11 = eg.heights[z1 * n + x1];
            return Mathf.Lerp(Mathf.Lerp(h00, h10, fx), Mathf.Lerp(h01, h11, fx), fz);
        }

        private void BuildDistantHills(float radiusMeters)
        {
            var hills = new GameObject("HorizonHills").transform;
            hills.SetParent(_worldRoot, false);
            Material hillMat = GetSolidMat("hill", Palette.ShadowSlate, 0.04f);

            int count = 20;
            for (int i = 0; i < count; i++)
            {
                float ang = (i / (float)count) * Mathf.PI * 2f;
                float dist = radiusMeters * 0.88f;
                float w = UnityEngine.Random.Range(420f, 760f);
                float h = UnityEngine.Random.Range(90f, 220f);
                var ridge = GameObject.CreatePrimitive(PrimitiveType.Cube);
                ridge.transform.SetParent(hills, false);
                ridge.transform.position = new Vector3(Mathf.Cos(ang) * dist, h * 0.42f, Mathf.Sin(ang) * dist);
                ridge.transform.rotation = Quaternion.Euler(0f, -ang * Mathf.Rad2Deg, 0f);
                ridge.transform.localScale = new Vector3(220f, h, w);
                ridge.GetComponent<Renderer>().sharedMaterial = hillMat;
                Destroy(ridge.GetComponent<Collider>());
                ridge.isStatic = true;
            }
        }

        private void BuildTreesCleared(List<TownTreeSpec> trees, List<TownRoadSegment> roads, List<TownBuildingSpec> blds)
        {
            if (trees == null || trees.Count == 0) return;
            var treeParent = new GameObject("Trees").transform;
            treeParent.SetParent(_worldRoot, false);

            Material trunkMat = GetSolidMat("trunk", Palette.TrunkBrown, 0.08f);
            Material leafMat = GetSolidMat("leaf", Palette.FoliageNeem, 0.12f);

            int i = 0;
            foreach (var t in trees)
            {
                if (OverlapsAnyRoad(t.positionXZ, new Vector2(2f, 2f), roads, 1.8f)) continue;
                bool hitsBld = false;
                foreach (var b in blds)
                {
                    if (Vector2.Distance(t.positionXZ, b.centerXZ) < Mathf.Max(b.sizeXZ.x, b.sizeXZ.y) * 0.6f + 2f)
                    {
                        hitsBld = true; break;
                    }
                }
                if (hitsBld) continue;

                var root = new GameObject($"NeemTree_{i++}").transform;
                root.SetParent(treeParent, false);
                root.position = new Vector3(t.positionXZ.x, 0f, t.positionXZ.y);
                root.localScale = Vector3.one * Mathf.Max(0.7f, t.scale);

                var trunk = GameObject.CreatePrimitive(PrimitiveType.Cube);
                trunk.transform.SetParent(root, false);
                trunk.transform.localPosition = new Vector3(0f, 1.5f, 0f);
                trunk.transform.localScale = new Vector3(0.55f, 3.0f, 0.55f);
                trunk.GetComponent<Renderer>().sharedMaterial = trunkMat;
                trunk.isStatic = true;

                var c1 = GameObject.CreatePrimitive(PrimitiveType.Cube);
                c1.transform.SetParent(root, false);
                c1.transform.localPosition = new Vector3(0f, 3.5f, 0f);
                c1.transform.localScale = new Vector3(3.2f, 1.8f, 3.2f);
                c1.GetComponent<Renderer>().sharedMaterial = leafMat;
                Destroy(c1.GetComponent<Collider>());
                c1.isStatic = true;

                var c2 = GameObject.CreatePrimitive(PrimitiveType.Cube);
                c2.transform.SetParent(root, false);
                c2.transform.localPosition = new Vector3(0f, 4.7f, 0f);
                c2.transform.localScale = new Vector3(2.0f, 1.2f, 2.0f);
                c2.GetComponent<Renderer>().sharedMaterial = leafMat;
                Destroy(c2.GetComponent<Collider>());
                c2.isStatic = true;
            }
        }
    }
}
