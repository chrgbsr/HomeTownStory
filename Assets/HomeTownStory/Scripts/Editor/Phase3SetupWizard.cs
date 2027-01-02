#if UNITY_EDITOR
using System.Collections.Generic;
using System.IO;
using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;
using UnityEngine.UI;
using HomeTownStory.UI;
using HomeTownStory.Vehicles;
using HomeTownStory.World;

namespace HomeTownStory.Editor
{
    public static class Phase3SetupWizard
    {
        private const string RootDir = "Assets/HomeTownStory";
        private const string ConfigDir = RootDir + "/Config";
        private const string MatDir = RootDir + "/Materials";
        private const string BaseScenePath = RootDir + "/Scenes/Phase1_TestGround.unity";
        private const string Phase3ScenePath = RootDir + "/Scenes/Phase3_KushalgarhGreybox.unity";

        [MenuItem("HomeTown Story/Phase 3/Build Kushalgarh Greybox Map")]
        public static void BuildPhase3Kushalgarh()
        {
            if (!File.Exists(BaseScenePath))
            {
                if (!Application.isBatchMode) EditorUtility.DisplayDialog(
                    "Phase 1 & 2 Required",
                    "Run Phase 1 ('Build Complete Test Ground Scene') and Phase 2 ('Add Car, Bike & Surface Strips') first.",
                    "OK");
                return;
            }

            Directory.CreateDirectory(ConfigDir);
            Directory.CreateDirectory(MatDir);

            // 1. Create Streaming Config & Kushalgarh Region Data (ScriptableObjects — zero hard-coded names in core!)
            var streamCfg = LoadOrCreate<WorldStreamingConfig>(ConfigDir + "/WorldStreamingConfig.asset");
            var region = LoadOrCreate<TownRegionData>(ConfigDir + "/Region_Kushalgarh.asset");
            PopulateKushalgarhGreyboxData(region);
            EditorUtility.SetDirty(streamCfg);
            EditorUtility.SetDirty(region);

            // 2. Copy Phase 1+2 scene to preserve Phase 1/2 intact as a separate test bench
            if (File.Exists(Phase3ScenePath)) AssetDatabase.DeleteAsset(Phase3ScenePath); AssetDatabase.CopyAsset(BaseScenePath, Phase3ScenePath);
            EditorSceneManager.OpenScene(Phase3ScenePath, OpenSceneMode.Single);

            // 3. Remove Phase 1 flat test floor & test blocks so streamed 200m chunks own the terrain cleanly
            DestroyIfFound("Ground_100x100");
            DestroyIfFound("Block_1m");
            DestroyIfFound("Block_1_5m");
            DestroyIfFound("Block_2m");
            DestroyIfFound("FallPlatform_5m");
            DestroyIfFound("FallPlatform_8m");
            DestroyIfFound("Corridor_WallL");
            DestroyIfFound("Corridor_WallR");
            DestroyIfFound("WaterPool_2_6m");
            DestroyIfFound("Strip_Asphalt");
            DestroyIfFound("Strip_Dirt");
            DestroyIfFound("Strip_Mud");
            DestroyIfFound("Strip_Wet");
            DestroyIfFound("CrashTestWall");

            // Position Player, NPC, Car & Bike cleanly on the Main Bazaar apron right next to Safehouse
            var player = GameObject.Find("Player_Veer");
            if (player != null) player.transform.position = region.defaultSpawnPosition;
            var npc = GameObject.Find("NPC_Ramesh_Guide");
            if (npc != null) npc.transform.position = new Vector3(4.5f, 0.08f, 3.0f);
            var car = GameObject.Find("Car_VayuHatch");
            if (car != null) car.transform.position = new Vector3(-8f, 0.9f, 2f);
            var bike = GameObject.Find("Bike_Shoor125");
            if (bike != null) bike.transform.position = new Vector3(-12f, 0.9f, -2f);

            // 4. Create Persistent Shared URP Materials (single material + MaterialPropertyBlock for low draw calls!)
            var terrainMat = MakeMat("WorldTerrainMat", new Color(0.54f, 0.50f, 0.36f), 0.92f);
            var asphaltMat = MakeMat("WorldAsphaltMat", new Color(0.21f, 0.23f, 0.26f), 0.84f);
            var dirtMat = MakeMat("WorldDirtMat", new Color(0.56f, 0.42f, 0.27f), 0.94f);
            var buildingMat = MakeMat("WorldBuildingMat", Color.white, 0.72f);
            var roofTrimMat = MakeMat("WorldRoofTrimMat", new Color(0.82f, 0.76f, 0.66f), 0.78f);
            var waterMat = MakeWaterMat("WorldWaterMat");

            // 5. Wire WorldChunkStreamer + WorldFogOfWar
            DestroyIfFound("_WorldStreamer");
            var streamerGo = new GameObject("_WorldStreamer");
            var fog = streamerGo.AddComponent<WorldFogOfWar>();
            var streamer = streamerGo.AddComponent<WorldChunkStreamer>();
            Transform playerTf = player != null ? player.transform : null;
            streamer.Configure(region, streamCfg, playerTf, fog, terrainMat, asphaltMat, dirtMat, buildingMat, roofTrimMat, waterMat);

            // 6. Add Warm Atmospheric Distance Fog so LOD transitions blend into Rajasthan horizon
            RenderSettings.fog = true;
            RenderSettings.fogMode = FogMode.Linear;
            RenderSettings.fogColor = new Color(0.86f, 0.82f, 0.74f);
            RenderSettings.fogStartDistance = 190f;
            RenderSettings.fogEndDistance = 540f;

            // 7. Wire Rotating Minimap & Interactive Full Map inside HUD_Canvas
            WireMapUI(streamer, playerTf, Camera.main != null ? Camera.main.transform : null);

            AssetDatabase.SaveAssets();
            EditorSceneManager.SaveScene(EditorSceneManager.GetActiveScene(), Phase3ScenePath);
            if (!Application.isBatchMode) EditorUtility.DisplayDialog(
                "HomeTown Story — Phase 3 Ready",
                $"Kushalgarh Greybox Map built!\n\n• Scene: {Phase3ScenePath}\n• Region Data: {ConfigDir}/Region_Kushalgarh.asset\n• World: 2000×2000 m (100 chunks × 200 m, 3 LOD levels)\n• Roads: {region.roads.Count} | Buildings: {region.buildings.Count} | Landmarks: {region.landmarks.Count}\n\nTo swap in real downloaded OSM/SRTM data later:\nSelect Region_Kushalgarh.asset → HomeTown Story → Phase 3 → Import Real OSM (.osm).",
                "OK");
        }

        private static void PopulateKushalgarhGreyboxData(TownRegionData r)
        {
            r.regionId = "kushalgarh_v1";
            r.displayName = "Kushalgarh";
            r.addressableKey = "region/kushalgarh";
            r.centerLatitude = 23.1700;
            r.centerLongitude = 74.4500;
            r.attributionCredit = "Greybox layout based on Kushalgarh geography (23.17° N, 74.45° E). Supports OpenStreetMap (© OpenStreetMap contributors) & SRTM import.";
            r.worldSizeMeters = 2000f;
            r.chunkSizeMeters = 200f;
            r.defaultSpawnPosition = new Vector3(0f, 0.3f, -2f);
            r.flatTownCoreRadiusMeters = 460f;
            r.outerHillHeightMeters = 26f;
            r.outerHillFrequency = 0.0044f;

            r.roads = new List<TownRoadSegment>
            {
                // North-South Banswara Highway Spine
                Road("hwy_ns", "Banswara Highway", RoadTier.Highway, SurfaceType.Asphalt, 13f,
                    new Vector2(0, -820), new Vector2(-10, -400), new Vector2(0, -140), new Vector2(0, 0), new Vector2(8, 220), new Vector2(18, 520), new Vector2(0, 900)),
                // East-West Main Bazaar Road
                Road("bazaar_ew", "Main Bazaar Road", RoadTier.MainBazaar, SurfaceType.Asphalt, 10.5f,
                    new Vector2(-580, 20), new Vector2(-280, 12), new Vector2(0, 0), new Vector2(220, -8), new Vector2(520, -18)),
                // Hospital - School - Court Loop (North)
                Road("north_loop", "Civil Lines Road", RoadTier.LocalLane, SurfaceType.Asphalt, 8f,
                    new Vector2(-280, 12), new Vector2(-260, 210), new Vector2(8, 220), new Vector2(240, 215), new Vector2(220, -8)),
                // Bus Stand - Fort - Haat Loop (South)
                Road("south_loop", "Purana Kot Ring", RoadTier.LocalLane, SurfaceType.Asphalt, 8f,
                    new Vector2(-280, 12), new Vector2(-240, -195), new Vector2(0, -140), new Vector2(220, -210), new Vector2(220, -8)),
                // Dirt Track to Pond / Talab & Aravalli Foothills
                Road("talab_track", "Talab Dirt Track", RoadTier.DirtTrack, SurfaceType.Dirt, 6.5f,
                    new Vector2(220, -210), new Vector2(360, -290), new Vector2(500, -350), new Vector2(650, -320)),
                // West Farm Track
                Road("west_track", "Haat Farm Track", RoadTier.DirtTrack, SurfaceType.Dirt, 6f,
                    new Vector2(-240, -195), new Vector2(-430, -310), new Vector2(-620, -260))
            };

            r.waterPatches = new List<TownWaterPatch>
            {
                new TownWaterPatch
                {
                    id = "kushalgarh_talab",
                    label = "Kushalgarh Talab",
                    centerXZ = new Vector2(460f, -430f),
                    sizeXZ = new Vector2(150f, 110f),
                    surfaceY = -0.15f,
                    depthMeters = 3.2f
                }
            };

            r.buildings = new List<TownBuildingData>
            {
                // Player Safehouse Base (fictional e-Mitra & Computer Shop)
                Bld("safehouse", "Shreenath Tech Hub", BuildingCategory.Safehouse, new Vector2(18, -18), new Vector3(16, 7.5f, 14), 0, new Color(0.85f, 0.90f, 0.84f), new Color(0.14f, 0.62f, 0.34f), true, false),
                // Main Bazaar Shops
                Bld("bazaar_1", "Bazaar Row West", BuildingCategory.Shop, new Vector2(-38, 22), new Vector3(24, 7f, 12), 0, new Color(0.92f, 0.82f, 0.64f), new Color(0.76f, 0.34f, 0.22f), false, false),
                Bld("bazaar_2", "Bazaar Row East", BuildingCategory.Shop, new Vector2(46, 20), new Vector3(26, 7.5f, 12), 0, new Color(0.90f, 0.78f, 0.68f), new Color(0.24f, 0.48f, 0.68f), false, false),
                Bld("bazaar_3", "Grain Mandi", BuildingCategory.Shop, new Vector2(-46, -24), new Vector3(22, 6.2f, 14), 0, new Color(0.88f, 0.80f, 0.66f), new Color(0.68f, 0.46f, 0.22f), false, false),
                // Key Landmarks
                Bld("bus_stand", "Bus Stand", BuildingCategory.BusStand, new Vector2(-95, -135), new Vector3(36, 7f, 18), 0, new Color(0.88f, 0.84f, 0.76f), new Color(0.20f, 0.45f, 0.74f), true, false),
                Bld("police", "Kushalgarh Thana", BuildingCategory.PoliceStation, new Vector2(115, 225), new Vector3(24, 8.5f, 18), 0, new Color(0.86f, 0.88f, 0.92f), new Color(0.18f, 0.38f, 0.82f), true, false),
                Bld("court", "Nyay Parishar", BuildingCategory.Court, new Vector2(205, 195), new Vector3(28, 10f, 20), 0, new Color(0.92f, 0.88f, 0.80f), new Color(0.66f, 0.28f, 0.24f), true, false),
                Bld("hospital", "Jeevan Hospital", BuildingCategory.Hospital, new Vector2(-125, 218), new Vector3(30, 10.5f, 20), 0, new Color(0.95f, 0.96f, 0.97f), new Color(0.82f, 0.22f, 0.24f), true, false),
                Bld("school", "Vidya Bhawan", BuildingCategory.School, new Vector2(-240, 118), new Vector3(34, 8f, 18), 0, new Color(0.94f, 0.86f, 0.64f), new Color(0.45f, 0.54f, 0.28f), false, false),
                Bld("petrol", "Aravalli Fuel", BuildingCategory.PetrolPump, new Vector2(-26, -245), new Vector3(18, 5.5f, 12), 0, new Color(0.92f, 0.92f, 0.94f), new Color(0.94f, 0.54f, 0.14f), false, false),
                // Fort-Area Lanes (Purana Kot)
                Bld("fort_1", "Purana Kot Hall", BuildingCategory.FortArea, new Vector2(180, -185), new Vector3(26, 12f, 22), 12, new Color(0.82f, 0.68f, 0.50f), new Color(0.62f, 0.38f, 0.24f), false, false),
                Bld("fort_2", "Kot Watchtower", BuildingCategory.FortArea, new Vector2(215, -162), new Vector3(12, 16f, 12), 0, new Color(0.78f, 0.64f, 0.46f), new Color(0.56f, 0.34f, 0.20f), false, false),
                // Weekly Haat Ground Pavilion
                Bld("haat", "Weekly Haat Shed", BuildingCategory.HaatGround, new Vector2(-255, -155), new Vector3(34, 5.2f, 22), 0, new Color(0.88f, 0.82f, 0.70f), new Color(0.28f, 0.60f, 0.56f), false, false),
                // Protected Places of Worship (INDESTRUCTIBLE & WEAPONS DISABLED)
                Bld("mandir", "Shanti Mandir", BuildingCategory.PlaceOfWorship, new Vector2(130, -32), new Vector3(18, 12f, 16), 0, new Color(0.96f, 0.88f, 0.72f), new Color(0.94f, 0.52f, 0.14f), false, true),
                Bld("masjid", "Aman Masjid", BuildingCategory.PlaceOfWorship, new Vector2(-142, 48), new Vector3(18, 11f, 16), 0, new Color(0.92f, 0.96f, 0.92f), new Color(0.18f, 0.58f, 0.36f), false, true)
            };

            // Add surrounding neighbourhood low-poly houses across town grid
            var rng = new System.Random(23177445);
            for (int i = 0; i < 42; i++)
            {
                float x = Mathf.Lerp(-360f, 360f, (float)rng.NextDouble());
                float z = Mathf.Lerp(-320f, 300f, (float)rng.NextDouble());
                // Skip road corridors & landmark cores
                if (Mathf.Abs(x) < 28f || Mathf.Abs(z) < 28f) continue;
                if (Mathf.Abs(z - 215f) < 32f && Mathf.Abs(x) < 280f) continue;
                if (Mathf.Abs(z + 195f) < 32f && Mathf.Abs(x) < 260f) continue;
                if ((new Vector2(x, z) - new Vector2(460f, -430f)).magnitude < 110f) continue;

                float w = Mathf.Lerp(9f, 18f, (float)rng.NextDouble());
                float d = Mathf.Lerp(9f, 16f, (float)rng.NextDouble());
                float h = Mathf.Lerp(4.2f, 9.5f, (float)rng.NextDouble());
                var wall = Color.Lerp(new Color(0.88f, 0.78f, 0.64f), new Color(0.74f, 0.80f, 0.86f), (float)rng.NextDouble());
                var roof = Color.Lerp(new Color(0.62f, 0.42f, 0.30f), new Color(0.45f, 0.50f, 0.56f), (float)rng.NextDouble());
                r.buildings.Add(Bld($"house_{i}", "House", BuildingCategory.House, new Vector2(x, z), new Vector3(w, h, d), 0f, wall, roof, false, false));
            }

            r.landmarks = new List<TownLandmarkIcon>
            {
                Lm("safehouse", "Shreenath Tech", BuildingCategory.Safehouse, new Vector2(18, -18), new Color(0.16f, 0.78f, 0.42f), false),
                Lm("bazaar", "Main Bazaar", BuildingCategory.Shop, new Vector2(0, 0), new Color(0.96f, 0.76f, 0.24f), false),
                Lm("bus_stand", "Bus Stand", BuildingCategory.BusStand, new Vector2(-95, -135), new Color(0.32f, 0.62f, 0.96f), false),
                Lm("police", "Police Thana", BuildingCategory.PoliceStation, new Vector2(115, 225), new Color(0.24f, 0.48f, 0.98f), false),
                Lm("court", "Court", BuildingCategory.Court, new Vector2(205, 195), new Color(0.88f, 0.44f, 0.34f), false),
                Lm("hospital", "Hospital", BuildingCategory.Hospital, new Vector2(-125, 218), new Color(0.96f, 0.26f, 0.26f), false),
                Lm("school", "School", BuildingCategory.School, new Vector2(-240, 118), new Color(0.58f, 0.78f, 0.32f), false),
                Lm("petrol", "Fuel Pump", BuildingCategory.PetrolPump, new Vector2(-26, -245), new Color(0.98f, 0.58f, 0.16f), false),
                Lm("fort", "Purana Kot", BuildingCategory.FortArea, new Vector2(180, -185), new Color(0.80f, 0.58f, 0.36f), false),
                Lm("haat", "Haat Ground", BuildingCategory.HaatGround, new Vector2(-255, -155), new Color(0.28f, 0.76f, 0.72f), false),
                Lm("mandir", "Shanti Mandir", BuildingCategory.PlaceOfWorship, new Vector2(130, -32), new Color(0.98f, 0.62f, 0.18f), true),
                Lm("masjid", "Aman Masjid", BuildingCategory.PlaceOfWorship, new Vector2(-142, 48), new Color(0.22f, 0.74f, 0.44f), true),
                Lm("talab", "Talab Pond", BuildingCategory.Landmark, new Vector2(460, -430), new Color(0.20f, 0.68f, 0.94f), false)
            };
        }

        private static TownRoadSegment Road(string id, string name, RoadTier tier, SurfaceType surf, float width, params Vector2[] pts)
        {
            return new TownRoadSegment { id = id, roadName = name, tier = tier, surfaceType = surf, widthMeters = width, points = pts };
        }

        private static TownBuildingData Bld(string id, string label, BuildingCategory cat, Vector2 xz, Vector3 size, float yaw, Color wall, Color roof, bool enterable, bool protectedNoWeapon)
        {
            return new TownBuildingData
            {
                id = id, label = label, category = cat, centerXZ = xz, sizeMeters = size,
                yawDegrees = yaw, wallColor = wall, roofColor = roof,
                enterable = enterable, isProtectedNoWeapon = protectedNoWeapon
            };
        }

        private static TownLandmarkIcon Lm(string id, string label, BuildingCategory cat, Vector2 xz, Color col, bool prot)
        {
            return new TownLandmarkIcon { id = id, label = label, category = cat, positionXZ = xz, iconColor = col, isProtectedZone = prot };
        }

        private static void WireMapUI(WorldChunkStreamer streamer, Transform playerTf, Transform camTf)
        {
            var hud = Object.FindFirstObjectByType<MobileHUDController>();
            if (hud == null) return;
            var safe = hud.transform.Find("SafeArea") as RectTransform;
            if (safe == null) return;

            var oldMini = safe.Find("MinimapCard");
            if (oldMini != null) Object.DestroyImmediate(oldMini.gameObject);
            var oldFull = safe.Find("FullMapPanel");
            if (oldFull != null) Object.DestroyImmediate(oldFull.gameObject);

            Font font = Resources.GetBuiltinResource<Font>("LegacyRuntime.ttf");

            // --- ROTATING MINIMAP (Top-Right below CAM / PAUSE) ---
            var card = MakePanel("MinimapCard", safe, new Vector2(1, 1), new Vector2(1, 1), new Vector2(-94, -156), new Vector2(156, 174), new Color(0.05f, 0.08f, 0.13f, 0.90f));
            var viewport = MakePanel("Viewport", card, new Vector2(0.5f, 1), new Vector2(0.5f, 1), new Vector2(0, -76), new Vector2(144, 144), new Color(0.08f, 0.11f, 0.16f, 1f));
            viewport.gameObject.AddComponent<RectMask2D>();

            var miniMapImg = MakeRawImage("BakedMap", viewport, new Vector2(210, 210));
            var miniFogImg = MakeRawImage("FogOverlay", viewport, new Vector2(210, 210));
            var routeGo = new GameObject("GPSRoute", typeof(RectTransform), typeof(MapRouteGraphic));
            routeGo.transform.SetParent(viewport, false);
            var routeRt = routeGo.GetComponent<RectTransform>();
            routeRt.sizeDelta = new Vector2(144, 144);
            var miniRoute = routeGo.GetComponent<MapRouteGraphic>();
            miniRoute.color = new Color(0.98f, 0.78f, 0.24f, 0.95f);
            miniRoute.SetThickness(3.5f);
            miniRoute.raycastTarget = false;

            var iconLayer = new GameObject("Icons", typeof(RectTransform)).GetComponent<RectTransform>();
            iconLayer.SetParent(viewport, false);
            iconLayer.sizeDelta = new Vector2(144, 144);

            var wpDot = MakePanel("WaypointDot", viewport, new Vector2(0.5f, 0.5f), new Vector2(0.5f, 0.5f), Vector2.zero, new Vector2(11, 11), new Color(0.98f, 0.78f, 0.24f, 1f));
            wpDot.localRotation = Quaternion.Euler(0, 0, 45f);
            wpDot.gameObject.SetActive(false);
            wpDot.GetComponent<Image>().raycastTarget = false;

            var arrow = MakePanel("PlayerArrow", viewport, new Vector2(0.5f, 0.5f), new Vector2(0.5f, 0.5f), Vector2.zero, new Vector2(10, 14), new Color(0.98f, 0.98f, 1f, 1f));
            arrow.GetComponent<Image>().raycastTarget = false;

            var north = MakePanel("NorthBadge", viewport, new Vector2(0.5f, 0.5f), new Vector2(0.5f, 0.5f), new Vector2(0, 62), new Vector2(18, 18), new Color(0.92f, 0.26f, 0.24f, 0.95f));
            MakeText("N", north, Vector2.zero, 11, Color.white, "N", font);
            north.GetComponent<Image>().raycastTarget = false;

            var miniFooter = MakeText("Footer", card, new Vector2(0, -76), 11, new Color(0.96f, 0.73f, 0.26f), "KUSHALGARH", font);
            miniFooter.rectTransform.anchorMin = new Vector2(0.5f, 0.5f);
            miniFooter.rectTransform.anchorMax = new Vector2(0.5f, 0.5f);
            miniFooter.rectTransform.anchoredPosition = new Vector2(0, -74);
            miniFooter.rectTransform.sizeDelta = new Vector2(148, 22);

            var miniCtrl = card.gameObject.AddComponent<MinimapController>();
            var miniBtn = card.gameObject.AddComponent<Button>();
            miniBtn.onClick.AddListener(miniCtrl.OnMinimapTap);

            // --- INTERACTIVE FULL MAP OVERLAY ---
            var fullPanel = MakePanel("FullMapPanel", safe, Vector2.zero, Vector2.one, Vector2.zero, Vector2.zero, new Color(0.03f, 0.05f, 0.09f, 0.96f));
            var fullRect = fullPanel.GetComponent<RectTransform>();
            fullRect.offsetMin = Vector2.zero; fullRect.offsetMax = Vector2.zero;

            var title = MakeText("Title", fullPanel, Vector2.zero, 20, new Color(0.96f, 0.73f, 0.26f), "KUSHALGARH MAP", font);
            SetAnchorPos(title.rectTransform, new Vector2(0.5f, 1f), new Vector2(0, -28), new Vector2(460, 32));
            var status = MakeText("Status", fullPanel, Vector2.zero, 13, new Color(0.84f, 0.88f, 0.94f), "Tap map to set GPS waypoint", font);
            SetAnchorPos(status.rectTransform, new Vector2(0.5f, 1f), new Vector2(0, -52), new Vector2(680, 22));

            var mapFrame = MakePanel("MapFrame", fullPanel, new Vector2(0.5f, 0.5f), new Vector2(0.5f, 0.5f), new Vector2(0, -10), new Vector2(540, 540), new Color(0.08f, 0.11f, 0.16f, 1f));
            mapFrame.gameObject.AddComponent<RectMask2D>();
            var content = new GameObject("Content", typeof(RectTransform)).GetComponent<RectTransform>();
            content.SetParent(mapFrame, false);
            content.sizeDelta = new Vector2(540, 540);

            var fullMapImg = MakeRawImage("BakedMap", content, new Vector2(540, 540));
            var fullFogImg = MakeRawImage("FogOverlay", content, new Vector2(540, 540));
            var fullRouteGo = new GameObject("GPSRoute", typeof(RectTransform), typeof(MapRouteGraphic));
            fullRouteGo.transform.SetParent(content, false);
            fullRouteGo.GetComponent<RectTransform>().sizeDelta = new Vector2(540, 540);
            var fullRoute = fullRouteGo.GetComponent<MapRouteGraphic>();
            fullRoute.color = new Color(0.98f, 0.78f, 0.24f, 0.95f);
            fullRoute.SetThickness(4.5f);
            fullRoute.raycastTarget = false;

            var fullIcons = new GameObject("Icons", typeof(RectTransform)).GetComponent<RectTransform>();
            fullIcons.SetParent(content, false);
            fullIcons.sizeDelta = new Vector2(540, 540);

            var fullWp = MakePanel("WaypointMarker", content, new Vector2(0.5f, 0.5f), new Vector2(0.5f, 0.5f), Vector2.zero, new Vector2(16, 16), new Color(0.98f, 0.78f, 0.24f, 1f));
            fullWp.localRotation = Quaternion.Euler(0, 0, 45f);
            fullWp.gameObject.SetActive(false);
            fullWp.GetComponent<Image>().raycastTarget = false;

            var fullPlayer = MakePanel("PlayerMarker", content, new Vector2(0.5f, 0.5f), new Vector2(0.5f, 0.5f), Vector2.zero, new Vector2(14, 18), Color.white);
            fullPlayer.GetComponent<Image>().raycastTarget = false;

            var attribution = MakeText("Attribution", fullPanel, Vector2.zero, 11, new Color(0.65f, 0.72f, 0.80f), "© OpenStreetMap contributors", font);
            SetAnchorPos(attribution.rectTransform, new Vector2(0.5f, 0f), new Vector2(0, 18), new Vector2(780, 22));

            var fullCtrl = mapFrame.gameObject.AddComponent<FullMapController>();
            var rotBtn = MakeButton("ROTATE", fullPanel, new Vector2(1, 0.5f), new Vector2(-92, 48), new Vector2(126, 40), new Color(0.16f, 0.24f, 0.34f), fullCtrl.ToggleMinimapRotate, font);
            var rotTxt = rotBtn.GetComponentInChildren<Text>();
            MakeButton("ZOOM +", fullPanel, new Vector2(1, 0.5f), new Vector2(-92, 102), new Vector2(126, 40), new Color(0.16f, 0.24f, 0.34f), fullCtrl.ZoomIn, font);
            MakeButton("ZOOM -", fullPanel, new Vector2(1, 0.5f), new Vector2(-92, 0), new Vector2(126, 40), new Color(0.16f, 0.24f, 0.34f), fullCtrl.ZoomOut, font);
            MakeButton("CLEAR WP", fullPanel, new Vector2(1, 0.5f), new Vector2(-92, -56), new Vector2(126, 40), new Color(0.68f, 0.28f, 0.22f), fullCtrl.ClearWaypoint, font);
            MakeButton("CLOSE", fullPanel, new Vector2(1, 1), new Vector2(-72, -32), new Vector2(104, 42), new Color(0.86f, 0.24f, 0.24f), fullCtrl.Close, font);

            miniCtrl.Bind(streamer, playerTf, camTf, fullCtrl, miniMapImg, miniFogImg, viewport, arrow, north, wpDot, miniRoute, iconLayer, miniFooter);
            fullCtrl.Bind(fullPanel.gameObject, streamer, miniCtrl, playerTf, content, fullMapImg, fullFogImg, fullPlayer, fullWp, fullRoute, fullIcons, title, status, attribution, rotTxt);
        }

        private static RawImage MakeRawImage(string name, Transform parent, Vector2 size)
        {
            var go = new GameObject(name, typeof(RectTransform), typeof(RawImage));
            go.transform.SetParent(parent, false);
            go.GetComponent<RectTransform>().sizeDelta = size;
            var ri = go.GetComponent<RawImage>();
            ri.raycastTarget = false;
            return ri;
        }

        private static RectTransform MakePanel(string name, Transform parent, Vector2 anchorMin, Vector2 anchorMax, Vector2 pos, Vector2 size, Color col)
        {
            var go = new GameObject(name, typeof(RectTransform), typeof(Image));
            go.transform.SetParent(parent, false);
            var rt = go.GetComponent<RectTransform>();
            rt.anchorMin = anchorMin; rt.anchorMax = anchorMax;
            rt.anchoredPosition = pos; rt.sizeDelta = size;
            go.GetComponent<Image>().color = col;
            return rt;
        }

        private static Text MakeText(string name, Transform parent, Vector2 pos, int size, Color col, string value, Font font)
        {
            var go = new GameObject(name, typeof(RectTransform), typeof(Text));
            go.transform.SetParent(parent, false);
            var rt = go.GetComponent<RectTransform>();
            rt.anchoredPosition = pos; rt.sizeDelta = new Vector2(140, 24);
            var t = go.GetComponent<Text>();
            t.font = font; t.fontSize = size; t.color = col; t.alignment = TextAnchor.MiddleCenter; t.fontStyle = FontStyle.Bold;
            t.text = value; t.raycastTarget = false;
            return t;
        }

        private static GameObject MakeButton(string label, Transform parent, Vector2 anchor, Vector2 pos, Vector2 size, Color col, UnityEngine.Events.UnityAction onClick, Font font)
        {
            var go = new GameObject("Btn_" + label, typeof(RectTransform), typeof(Image), typeof(Button));
            go.transform.SetParent(parent, false);
            SetAnchorPos(go.GetComponent<RectTransform>(), anchor, pos, size);
            go.GetComponent<Image>().color = col;
            go.GetComponent<Button>().onClick.AddListener(onClick);
            var txt = MakeText("Label", go.transform, Vector2.zero, 14, Color.white, label, font);
            txt.rectTransform.anchorMin = Vector2.zero; txt.rectTransform.anchorMax = Vector2.one;
            txt.rectTransform.offsetMin = Vector2.zero; txt.rectTransform.offsetMax = Vector2.zero;
            return go;
        }

        private static void SetAnchorPos(RectTransform rt, Vector2 anchor, Vector2 pos, Vector2 size)
        {
            rt.anchorMin = anchor; rt.anchorMax = anchor; rt.anchoredPosition = pos; rt.sizeDelta = size;
        }

        private static void DestroyIfFound(string name)
        {
            var go = GameObject.Find(name);
            if (go != null) Object.DestroyImmediate(go);
        }

        private static T LoadOrCreate<T>(string path) where T : ScriptableObject
        {
            var existing = AssetDatabase.LoadAssetAtPath<T>(path);
            if (existing != null) return existing;
            var asset = ScriptableObject.CreateInstance<T>();
            AssetDatabase.CreateAsset(asset, path);
            return asset;
        }

        private static Material MakeMat(string name, Color col, float rough)
        {
            string path = $"{MatDir}/{name}.mat";
            var existing = AssetDatabase.LoadAssetAtPath<Material>(path);
            if (existing != null) return existing;
            var shader = Shader.Find("Universal Render Pipeline/Lit") ?? Shader.Find("Standard");
            var m = new Material(shader) { name = name, color = col };
            if (m.HasProperty("_BaseColor")) m.SetColor("_BaseColor", col);
            if (m.HasProperty("_Smoothness")) m.SetFloat("_Smoothness", 1f - rough);
            AssetDatabase.CreateAsset(m, path);
            return m;
        }

        private static Material MakeWaterMat(string name)
        {
            string path = $"{MatDir}/{name}.mat";
            var existing = AssetDatabase.LoadAssetAtPath<Material>(path);
            if (existing != null) return existing;
            var shader = Shader.Find("Universal Render Pipeline/Lit") ?? Shader.Find("Standard");
            var m = new Material(shader) { name = name };
            var col = new Color(0.10f, 0.56f, 0.78f, 0.76f);
            if (m.HasProperty("_BaseColor")) m.SetColor("_BaseColor", col);
            if (m.HasProperty("_Smoothness")) m.SetFloat("_Smoothness", 0.90f);
            if (m.HasProperty("_Surface")) m.SetFloat("_Surface", 1f);
            m.renderQueue = (int)UnityEngine.Rendering.RenderQueue.Transparent;
            AssetDatabase.CreateAsset(m, path);
            return m;
        }
    }
}
#endif
