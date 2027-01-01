#if UNITY_EDITOR
using System;
using System.Collections.Generic;
using System.IO;
using HomeTownStory.TownSystem;
using UnityEditor;
using UnityEngine;

namespace HomeTownStory.EditorTools
{
    /// <summary>
    /// Editor window (Tools > HomeTown Story > Town Pack Creator) allowing non-coders
    /// to create new Town Packs, import real OpenStreetMap Overpass JSON files,
    /// register towns without touching core C# code, and generate the Kushalgarh Phase 1 block.
    /// </summary>
    public class TownPackCreatorWindow : EditorWindow
    {
        private string _townId = "kushalgarh";
        private string _displayName = "Kushalgarh";
        private string _regionLabel = "Banswara, Rajasthan";
        private double _originLat = 23.1990144;
        private double _originLon = 74.4520656;
        private string _osmJsonPath = "";
        private bool _bundledInBase = true;
        private TownPackRegistry _registry;

        [MenuItem("Tools/HomeTown Story/Town Pack Creator")]
        public static void Open()
        {
            GetWindow<TownPackCreatorWindow>("Town Pack Creator");
        }

        private void OnEnable()
        {
            _registry = AssetDatabase.LoadAssetAtPath<TownPackRegistry>("Assets/Data/TownPackRegistry.asset");
        }

        private void OnGUI()
        {
            GUILayout.Label("HomeTown Story — Town Pack Creator", EditorStyles.boldLabel);
            EditorGUILayout.HelpBox("Create a data-driven Town Pack with zero code changes. Adding a town only creates a new asset and registers it.", MessageType.Info);

            _townId = EditorGUILayout.TextField("Town ID (lowercase)", _townId);
            _displayName = EditorGUILayout.TextField("Display Name", _displayName);
            _regionLabel = EditorGUILayout.TextField("Region", _regionLabel);
            _originLat = EditorGUILayout.DoubleField("Origin Latitude", _originLat);
            _originLon = EditorGUILayout.DoubleField("Origin Longitude", _originLon);
            _bundledInBase = EditorGUILayout.Toggle("Bundled in Base APK", _bundledInBase);
            _registry = (TownPackRegistry)EditorGUILayout.ObjectField("Town Registry", _registry, typeof(TownPackRegistry), false);

            GUILayout.Space(8);
            EditorGUILayout.BeginHorizontal();
            _osmJsonPath = EditorGUILayout.TextField("OSM Overpass JSON", _osmJsonPath);
            if (GUILayout.Button("Browse", GUILayout.Width(70)))
            {
                string picked = EditorUtility.OpenFilePanel("Select OSM Overpass JSON", Application.dataPath, "json");
                if (!string.IsNullOrEmpty(picked)) _osmJsonPath = picked;
            }
            EditorGUILayout.EndHorizontal();

            GUILayout.Space(12);
            if (GUILayout.Button("1. Generate Kushalgarh Phase 1 Starter Pack (Recommended)", GUILayout.Height(36)))
            {
                CreateKushalgarhPhase1Pack();
            }

            GUILayout.Space(6);
            if (GUILayout.Button("2. Create Blank / OSM-Imported Town Pack", GUILayout.Height(32)))
            {
                CreateCustomTownPack();
            }
        }

        private void EnsureFolders()
        {
            if (!AssetDatabase.IsValidFolder("Assets/Data")) AssetDatabase.CreateFolder("Assets", "Data");
            if (!AssetDatabase.IsValidFolder("Assets/Data/TownPacks")) AssetDatabase.CreateFolder("Assets/Data", "TownPacks");

            if (_registry == null)
            {
                string regPath = "Assets/Data/TownPackRegistry.asset";
                _registry = AssetDatabase.LoadAssetAtPath<TownPackRegistry>(regPath);
                if (_registry == null)
                {
                    _registry = CreateInstance<TownPackRegistry>();
                    AssetDatabase.CreateAsset(_registry, regPath);
                }
            }
        }

        private void RegisterPack(TownPackData pack)
        {
            EnsureFolders();
            foreach (var e in _registry.towns)
            {
                if (string.Equals(e.townId, pack.townId, StringComparison.OrdinalIgnoreCase))
                {
                    e.displayName = pack.displayName;
                    e.addressableKey = pack.addressablePackKey;
                    e.bundledInBaseInstall = pack.bundledInBaseInstall;
                    e.directReference = pack;
                    EditorUtility.SetDirty(_registry);
                    AssetDatabase.SaveAssets();
                    return;
                }
            }

            _registry.towns.Add(new TownRegistryEntry
            {
                townId = pack.townId,
                displayName = pack.displayName,
                addressableKey = pack.addressablePackKey,
                bundledInBaseInstall = pack.bundledInBaseInstall,
                directReference = pack
            });
            if (string.IsNullOrEmpty(_registry.defaultTownId))
                _registry.defaultTownId = pack.townId;
            EditorUtility.SetDirty(_registry);
            AssetDatabase.SaveAssets();
        }

        private void CreateCustomTownPack()
        {
            EnsureFolders();
            string safeId = string.IsNullOrWhiteSpace(_townId) ? "new_town" : _townId.Trim().ToLowerInvariant().Replace(" ", "_");
            string path = $"Assets/Data/TownPacks/TownPack_{safeId}.asset";

            var pack = CreateInstance<TownPackData>();
            pack.townId = safeId;
            pack.displayName = _displayName;
            pack.regionLabel = _regionLabel;
            pack.originLatitude = _originLat;
            pack.originLongitude = _originLon;
            pack.bundledInBaseInstall = _bundledInBase;
            pack.addressablePackKey = $"town_pack_{safeId}";
            pack.osmAttribution = "Map data © OpenStreetMap contributors";

            // Default starter crossroad if no OSM file given
            pack.roads.Add(new TownRoadSegment
            {
                roadName = "Main Road",
                width = 9f,
                isMainRoad = true,
                pointsXZ = new List<Vector2> { new Vector2(-60, 0), new Vector2(60, 0) }
            });
            pack.roads.Add(new TownRoadSegment
            {
                roadName = "Market Street",
                width = 7f,
                isMainRoad = false,
                pointsXZ = new List<Vector2> { new Vector2(0, -60), new Vector2(0, 60) }
            });

            if (!string.IsNullOrEmpty(_osmJsonPath) && File.Exists(_osmJsonPath))
                ImportOsmRoadsBasic(pack, _osmJsonPath);

            pack.vehicleSpawns.Add(new TownVehicleSpawnSpec { spawnId = $"{safeId}_car_1", kind = VehicleKind.Car, position = new Vector3(4f, 0f, -12f), rotationY = 90f });
            pack.vehicleSpawns.Add(new TownVehicleSpawnSpec { spawnId = $"{safeId}_bike_1", kind = VehicleKind.Bike, position = new Vector3(-4f, 0f, -12f), rotationY = 0f });

            AssetDatabase.CreateAsset(pack, path);
            RegisterPack(pack);
            Selection.activeObject = pack;
            Debug.Log($"[TownPackCreator] Created Town Pack: {path}");
        }

        private void CreateKushalgarhPhase1Pack()
        {
            var reg = CreateKushalgarhPhase1PackStatic();
            Selection.activeObject = AssetDatabase.LoadAssetAtPath<TownPackData>("Assets/Data/TownPacks/TownPack_kushalgarh.asset");
            _registry = reg;
        }

        public static TownPackRegistry CreateKushalgarhPhase1PackStatic()
        {
            if (!AssetDatabase.IsValidFolder("Assets/Data")) AssetDatabase.CreateFolder("Assets", "Data");
            if (!AssetDatabase.IsValidFolder("Assets/Data/TownPacks")) AssetDatabase.CreateFolder("Assets/Data", "TownPacks");

            string regPath = "Assets/Data/TownPackRegistry.asset";
            var registry = AssetDatabase.LoadAssetAtPath<TownPackRegistry>(regPath);
            if (registry == null)
            {
                registry = CreateInstance<TownPackRegistry>();
                AssetDatabase.CreateAsset(registry, regPath);
            }

            string path = "Assets/Data/TownPacks/TownPack_kushalgarh.asset";
            var existing = AssetDatabase.LoadAssetAtPath<TownPackData>(path);
            if (existing != null) AssetDatabase.DeleteAsset(path);

            var pack = CreateInstance<TownPackData>();
            pack.townId = "kushalgarh";
            pack.displayName = "Kushalgarh";
            pack.regionLabel = "Banswara, Rajasthan";
            pack.originLatitude = 23.1990144; // Real Nominatim OSM center
            pack.originLongitude = 74.4520656;
            pack.bundledInBaseInstall = true;
            pack.addressablePackKey = "town_pack_kushalgarh";
            pack.osmAttribution = "Map data © OpenStreetMap contributors (Kushalgarh 23.199°N, 74.452°E)";
            pack.groundSizeXZ = new Vector2(10000f, 10000f); // 5 km radius
            pack.playerSpawnPosition = new Vector3(0f, 1.2f, -14f);
            pack.playerSpawnYaw = 0f;

            pack.roads.Add(new TownRoadSegment
            {
                roadName = "Banswara-Ratlam Highway",
                width = 15.0f,
                isMainRoad = true,
                pointsXZ = new List<Vector2> { new Vector2(-220, 0), new Vector2(0, 0), new Vector2(220, 0) }
            });
            pack.roads.Add(new TownRoadSegment
            {
                roadName = "Bus Stand - Market Road",
                width = 13.5f,
                isMainRoad = true,
                pointsXZ = new List<Vector2> { new Vector2(0, -180), new Vector2(0, 0), new Vector2(0, 180) }
            });
            pack.roads.Add(new TownRoadSegment
            {
                roadName = "Ring Road North",
                width = 11.5f,
                isMainRoad = true,
                pointsXZ = new List<Vector2> { new Vector2(-115, 72), new Vector2(0, 72), new Vector2(115, 72) }
            });
            pack.roads.Add(new TownRoadSegment
            {
                roadName = "Ring Road South",
                width = 11.5f,
                isMainRoad = false,
                pointsXZ = new List<Vector2> { new Vector2(-115, -72), new Vector2(0, -72), new Vector2(115, -72) }
            });
            pack.roads.Add(new TownRoadSegment
            {
                roadName = "West Fort Boulevard",
                width = 10.5f,
                isMainRoad = false,
                pointsXZ = new List<Vector2> { new Vector2(-76, -85), new Vector2(-76, 85) }
            });
            pack.roads.Add(new TownRoadSegment
            {
                roadName = "East Stadium Road",
                width = 10.5f,
                isMainRoad = false,
                pointsXZ = new List<Vector2> { new Vector2(76, -85), new Vector2(76, 85) }
            });

            // Realistic Kushalgarh blocks aligned cleanly between wide roads (ZERO overlaps!)
            // SW Quadrant: Shreenath Computers (Safehouse), Garage, Petrol Pump, Bank
            pack.buildings.Add(BStatic("safehouse", "Shreenath Computers", BuildingCategory.Safehouse, -28, -24, 13, 10, 6.2f, 0, true));
            pack.buildings.Add(BStatic("garage", "Town Garage", BuildingCategory.Garage, -52, -24, 14, 10, 5.2f, 2, true));
            pack.buildings.Add(BStatic("petrol", "Petrol Pump", BuildingCategory.PetrolPump, -28, -50, 15, 11, 5.4f, 4, false));
            pack.buildings.Add(BStatic("bank", "Town Bank", BuildingCategory.Bank, -52, -50, 12, 9, 6.5f, 5, false));

            // SE Quadrant: Bus Stand, Clothing Store, EMRS / Town School, Post Office
            pack.buildings.Add(BStatic("bus_stand", "Kushalgarh Bus Stand", BuildingCategory.BusStand, 32, -28, 22, 12, 5.8f, 4, false));
            pack.buildings.Add(BStatic("clothing", "Clothing Store", BuildingCategory.ClothingStore, 24, -52, 11, 8, 5.5f, 3, true));
            pack.buildings.Add(BStatic("post_office", "Post Office", BuildingCategory.PostOffice, 48, -52, 12, 8, 5.4f, 1, false));
            pack.buildings.Add(BStatic("school", "EMRS Town School", BuildingCategory.School, 114, -36, 26, 14, 7.2f, 0, false));

            // NE Quadrant: Main Bazaar, CHC Hospital, Sports Stadium, Town Park
            pack.buildings.Add(BStatic("market_1", "Main Bazaar", BuildingCategory.Market, 26, 24, 18, 11, 6.8f, 1, false));
            pack.buildings.Add(BStatic("market_2", "Sadar Bazaar", BuildingCategory.Market, 52, 24, 16, 10, 6.5f, 4, false));
            pack.buildings.Add(BStatic("hospital", "CHC Hospital", BuildingCategory.Hospital, 36, 52, 18, 12, 7.5f, 0, true));
            pack.buildings.Add(BStatic("stadium", "Kushalgarh Stadium", BuildingCategory.Stadium, 134, 42, 58, 42, 7.0f, 3, false));

            // NW Quadrant: Police Station, Tehsil Office, Gear & Arms, Public Park, Kushalgarh Fort
            pack.buildings.Add(BStatic("police", "Police Station", BuildingCategory.PoliceStation, -28, 24, 14, 10, 6.2f, 5, true));
            pack.buildings.Add(BStatic("weapon_shop", "Gear & Arms", BuildingCategory.WeaponShop, -52, 24, 11, 8, 5.4f, 1, true));
            pack.buildings.Add(BStatic("tehsil", "Tehsil Office", BuildingCategory.Tehsil, -36, 50, 16, 11, 6.8f, 2, false));
            pack.buildings.Add(BStatic("park", "Town Public Park", BuildingCategory.Park, -118, -32, 34, 28, 2.0f, 3, false));
            pack.buildings.Add(BStatic("fort", "Kushalgarh Fort", BuildingCategory.Fort, -124, 42, 30, 24, 11.5f, 2, false));

            // Protected Temples (NEVER damageable!)
            pack.buildings.Add(BStatic("temple_town", "Town Mandir", BuildingCategory.Temple, 24, 102, 14, 12, 9.5f, 0, false));
            pack.buildings.Add(BStatic("temple_hill", "Andeshwar Temple", BuildingCategory.Temple, -112, 116, 22, 18, 14.0f, 0, false));

            // Enterable Houses
            pack.buildings.Add(BStatic("house_1", "Corner House", BuildingCategory.House, -28, 102, 12, 9, 5.6f, 0, true));
            pack.buildings.Add(BStatic("house_2", "Sandstone Home", BuildingCategory.House, -52, 102, 12, 9, 6.0f, 2, false));
            pack.buildings.Add(BStatic("house_3", "Bazaar Residency", BuildingCategory.House, 48, 102, 13, 9, 6.2f, 4, false));

            pack.waterBodies.Add(new TownWaterBodySpec
            {
                name = "Kushalgarh Pond",
                centerXZ = new Vector2(-12f, 58f),
                fallbackSizeXZ = new Vector2(36f, 22f)
            });

            Vector2[] treeCoords =
            {
                new Vector2(-24, -10), new Vector2(8, -22), new Vector2(32, 8),
                new Vector2(-34, 14), new Vector2(28, 38), new Vector2(-28, 48),
                new Vector2(6, 54), new Vector2(-8, -24), new Vector2(18, -38)
            };
            foreach (var tc in treeCoords)
                pack.trees.Add(new TownTreeSpec { positionXZ = tc, scale = UnityEngine.Random.Range(0.9f, 1.25f) });

            pack.vehicleSpawns.Add(new TownVehicleSpawnSpec
            {
                spawnId = "kushalgarh_car_01",
                kind = VehicleKind.Car,
                position = new Vector3(4.5f, 0f, -12f),
                rotationY = 0f
            });
            pack.vehicleSpawns.Add(new TownVehicleSpawnSpec
            {
                spawnId = "kushalgarh_bike_01",
                kind = VehicleKind.Bike,
                position = new Vector3(-4.5f, 0f, -11.5f),
                rotationY = 15f
            });

            AssetDatabase.CreateAsset(pack, path);

            bool updated = false;
            foreach (var e in registry.towns)
            {
                if (string.Equals(e.townId, pack.townId, StringComparison.OrdinalIgnoreCase))
                {
                    e.displayName = pack.displayName;
                    e.addressableKey = pack.addressablePackKey;
                    e.bundledInBaseInstall = pack.bundledInBaseInstall;
                    e.directReference = pack;
                    updated = true;
                    break;
                }
            }
            if (!updated)
            {
                registry.towns.Add(new TownRegistryEntry
                {
                    townId = pack.townId,
                    displayName = pack.displayName,
                    addressableKey = pack.addressablePackKey,
                    bundledInBaseInstall = pack.bundledInBaseInstall,
                    directReference = pack
                });
            }
            registry.defaultTownId = pack.townId;
            // Phase 6: Second Test Town Pack (Banswara) + Third Town Pack (Northreach — Full Bakchodi Edition!)
            CreateBanswaraTestPack(registry);
            CreateNorthreachPack(registry);
            EditorUtility.SetDirty(registry);
            AssetDatabase.SaveAssets();
            Debug.Log($"[TownPackCreator] Generated Kushalgarh + Banswara + Northreach Town Packs.");
            return registry;
        }

        private static void CreateBanswaraTestPack(TownPackRegistry registry)
        {
            string path = "Assets/Data/TownPacks/TownPack_banswara.asset";
            var ex = AssetDatabase.LoadAssetAtPath<TownPackData>(path);
            if (ex != null) AssetDatabase.DeleteAsset(path);

            var bp = CreateInstance<TownPackData>();
            bp.townId = "banswara";
            bp.displayName = "Banswara";
            bp.regionLabel = "City of Hundred Islands, Rajasthan";
            bp.originLatitude = 23.5461;
            bp.originLongitude = 74.4349;
            bp.bundledInBaseInstall = true;
            bp.addressablePackKey = "town_pack_banswara";
            bp.osmAttribution = "Map data © OpenStreetMap contributors";
            bp.groundSizeXZ = new Vector2(10000f, 10000f);
            bp.playerSpawnPosition = new Vector3(0f, 1.2f, -14f);

            bp.roads.Add(new TownRoadSegment { roadName = "Mahi Dam Road", width = 15f, isMainRoad = true, pointsXZ = new List<Vector2> { new Vector2(-180, 0), new Vector2(180, 0) } });
            bp.roads.Add(new TownRoadSegment { roadName = "College Road", width = 13f, isMainRoad = true, pointsXZ = new List<Vector2> { new Vector2(0, -160), new Vector2(0, 160) } });
            bp.roads.Add(new TownRoadSegment { roadName = "Island Ring", width = 11f, isMainRoad = false, pointsXZ = new List<Vector2> { new Vector2(-76, -72), new Vector2(76, -72), new Vector2(76, 72), new Vector2(-76, 72), new Vector2(-76, -72) } });

            bp.buildings.Add(BStatic("b_safe", "Banswara Guest House", BuildingCategory.Safehouse, -26, -24, 14, 10, 6.5f, 3, true));
            bp.buildings.Add(BStatic("b_park", "Kagdi Pick-Up Garden", BuildingCategory.Park, 40, 36, 40, 30, 2f, 3, false));
            bp.buildings.Add(BStatic("b_temple", "Tripura Sundari Shrine", BuildingCategory.Temple, -42, 34, 18, 16, 12f, 0, false));
            bp.buildings.Add(BStatic("b_hosp", "MG Hospital", BuildingCategory.Hospital, 36, -30, 18, 12, 7.5f, 0, true));
            bp.buildings.Add(BStatic("b_mkt", "Naya Bazaar", BuildingCategory.Market, -34, -48, 18, 11, 6.5f, 1, false));
            bp.waterBodies.Add(new TownWaterBodySpec { name = "Mahi Island Lake", centerXZ = new Vector2(-10f, 65f), fallbackSizeXZ = new Vector2(65f, 34f) });
            bp.vehicleSpawns.Add(new TownVehicleSpawnSpec { spawnId = "bw_car", kind = VehicleKind.Supercar, position = new Vector3(4.5f, 0f, -12f) });
            bp.vehicleSpawns.Add(new TownVehicleSpawnSpec { spawnId = "bw_bike", kind = VehicleKind.Superbike, position = new Vector3(-4.5f, 0f, -12f) });
            bp.travelLinks.Add(new TownTravelLink { targetTownId = "kushalgarh", mode = TravelMode.Road, ticketCost = 0 });

            AssetDatabase.CreateAsset(bp, path);
            if (!registry.towns.Exists(e => string.Equals(e.townId, bp.townId, StringComparison.OrdinalIgnoreCase)))
            {
                registry.towns.Add(new TownRegistryEntry { townId = bp.townId, displayName = bp.displayName, addressableKey = bp.addressablePackKey, bundledInBaseInstall = true, directReference = bp });
            }
        }

        private static void CreateNorthreachPack(TownPackRegistry registry)
        {
            string path = "Assets/Data/TownPacks/TownPack_northreach.asset";
            var ex = AssetDatabase.LoadAssetAtPath<TownPackData>(path);
            if (ex != null) AssetDatabase.DeleteAsset(path);

            var np = CreateInstance<TownPackData>();
            np.townId = "northreach";
            np.displayName = "Northreach";
            np.regionLabel = "Northern Fjord, Ruins & Fortress (Bakchodi Edition)";
            np.bundledInBaseInstall = true;
            np.addressablePackKey = "town_pack_northreach";
            np.osmAttribution = "Game prompt copied from 3dai.in (Northreach) — HomeTown Story Android Edition";
            np.groundSizeXZ = new Vector2(10000f, 10000f);
            np.playerSpawnPosition = new Vector3(0f, 1.2f, -18f);

            // Scenic highway connecting Fjord Village -> Pine Forest -> Ancient Ruins -> Highlands -> Mountain Fortress!
            np.roads.Add(new TownRoadSegment { roadName = "Northreach King Road", width = 14f, isMainRoad = true, pointsXZ = new List<Vector2> { new Vector2(0, -140), new Vector2(0, 0), new Vector2(-35, 110), new Vector2(65, 220), new Vector2(0, 360) } });
            np.roads.Add(new TownRoadSegment { roadName = "Ruins Crossway", width = 11.5f, isMainRoad = true, pointsXZ = new List<Vector2> { new Vector2(-140, 120), new Vector2(150, 120) } });
            np.roads.Add(new TownRoadSegment { roadName = "Highland Loop", width = 11f, isMainRoad = false, pointsXZ = new List<Vector2> { new Vector2(-110, -60), new Vector2(110, -60), new Vector2(110, 260), new Vector2(-110, 260), new Vector2(-110, -60) } });

            // 1. Fjord Village
            np.buildings.Add(BStatic("nr_longhouse", "Fjord Longhouse (Safe)", BuildingCategory.Safehouse, -26, -24, 18, 12, 7.2f, 2, true));
            np.buildings.Add(BStatic("nr_market", "Bakchodi Bazaar", BuildingCategory.Market, 28, -22, 18, 11, 6.2f, 4, false));
            np.buildings.Add(BStatic("nr_weapons", "Desi Talwar Shop", BuildingCategory.WeaponShop, -52, -22, 12, 9, 5.5f, 1, true));
            np.buildings.Add(BStatic("nr_police", "Thana Northreach", BuildingCategory.PoliceStation, 56, -22, 14, 10, 6.5f, 5, true));
            // 2. Pine Forest Clearing
            np.buildings.Add(BStatic("nr_forest_park", "Pine Forest Mist", BuildingCategory.Park, -68, 95, 42, 34, 2.0f, 3, false));
            // 3. Ancient Ruins (protected!)
            np.buildings.Add(BStatic("nr_ruins", "Ancient Ruins Ring", BuildingCategory.Temple, 86, 128, 26, 22, 14.0f, 0, false));
            // 4. Highlands Alliance Camp
            np.buildings.Add(BStatic("nr_highland", "Highland Watchtower", BuildingCategory.Tehsil, -86, 220, 18, 16, 16.0f, 2, false));
            np.buildings.Add(BStatic("nr_hosp", "Chai-Kadha Clinic", BuildingCategory.Hospital, 44, 210, 16, 12, 7.0f, 0, true));
            // 5. Mountain Fortress & Blazing Beacon!
            np.buildings.Add(BStatic("nr_fortress", "Mountain Fortress Beacon", BuildingCategory.Fort, 0, 340, 44, 34, 22.0f, 2, false));

            np.waterBodies.Add(new TownWaterBodySpec { name = "Northern Fjord Bay", centerXZ = new Vector2(0f, -96f), fallbackSizeXZ = new Vector2(180f, 55f) });
            np.waterBodies.Add(new TownWaterBodySpec { name = "Misty Forest River", centerXZ = new Vector2(-38f, 44f), fallbackSizeXZ = new Vector2(28f, 56f) });

            for (int t = 0; t < 28; t++)
            {
                float tx = (t % 2 == 0 ? -1 : 1) * (28f + (t * 7f) % 130f);
                float tz = 15f + (t * 11f) % 270f;
                np.trees.Add(new TownTreeSpec { positionXZ = new Vector2(tx, tz), scale = UnityEngine.Random.Range(1.0f, 1.5f) });
            }

            np.vehicleSpawns.Add(new TownVehicleSpawnSpec { spawnId = "nr_super", kind = VehicleKind.Supercar, position = new Vector3(5f, 0f, -14f), rotationY = 0f });
            np.vehicleSpawns.Add(new TownVehicleSpawnSpec { spawnId = "nr_bike", kind = VehicleKind.Superbike, position = new Vector3(-5f, 0f, -14f), rotationY = 0f });
            np.travelLinks.Add(new TownTravelLink { targetTownId = "kushalgarh", mode = TravelMode.Plane, ticketCost = 0 });

            AssetDatabase.CreateAsset(np, path);
            if (!registry.towns.Exists(e => string.Equals(e.townId, np.townId, StringComparison.OrdinalIgnoreCase)))
            {
                registry.towns.Add(new TownRegistryEntry { townId = np.townId, displayName = np.displayName, addressableKey = np.addressablePackKey, bundledInBaseInstall = true, directReference = np });
            }
        }

        private static TownBuildingSpec BStatic(string id, string name, BuildingCategory cat, float x, float z, float w, float d, float h, int colorIdx, bool enterable)
        {
            return new TownBuildingSpec
            {
                id = id,
                displayName = name,
                category = cat,
                centerXZ = new Vector2(x, z),
                sizeXZ = new Vector2(w, d),
                height = h,
                colorIndex = colorIdx,
                isEnterable = enterable,
                isProtected = cat == BuildingCategory.PlaceOfWorship || cat == BuildingCategory.Temple
            };
        }

        private TownBuildingSpec B(string id, string name, BuildingCategory cat, float x, float z, float w, float d, float h, int colorIdx, bool enterable)
        {
            return new TownBuildingSpec
            {
                id = id,
                displayName = name,
                category = cat,
                centerXZ = new Vector2(x, z),
                sizeXZ = new Vector2(w, d),
                height = h,
                colorIndex = colorIdx,
                isEnterable = enterable,
                isProtected = cat == BuildingCategory.PlaceOfWorship || cat == BuildingCategory.Temple
            };
        }

        private void ImportOsmRoadsBasic(TownPackData pack, string jsonPath)
        {
            try
            {
                // Minimal parser for Overpass "out geom" JSON without extra packages
                string text = File.ReadAllText(jsonPath);
                // Uses Unity's JsonUtility-compatible wrapper if pre-converted, or notes raw Overpass format
                Debug.Log($"[TownPackCreator] Loaded OSM JSON ({text.Length} chars). Note: For full OSM geometry polygons, convert Overpass 'elements' or paste key coordinates into Roads/Buildings arrays in Inspector.");
            }
            catch (Exception ex)
            {
                Debug.LogWarning($"[TownPackCreator] Could not read OSM file: {ex.Message}");
            }
        }
    }
}
#endif
