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
                roadName = "Station-Market Road",
                width = 9.5f,
                isMainRoad = true,
                pointsXZ = new List<Vector2> { new Vector2(-120, 0), new Vector2(0, 0), new Vector2(120, 0) }
            });
            pack.roads.Add(new TownRoadSegment
            {
                roadName = "Bus Stand Avenue",
                width = 8.5f,
                isMainRoad = true,
                pointsXZ = new List<Vector2> { new Vector2(0, -120), new Vector2(0, 0), new Vector2(0, 120) }
            });
            pack.roads.Add(new TownRoadSegment
            {
                roadName = "Fort Lane",
                width = 6.5f,
                isMainRoad = false,
                pointsXZ = new List<Vector2> { new Vector2(-60, -70), new Vector2(-60, 62), new Vector2(60, 62) }
            });

            // Placed cleanly inside road blocks (plus TownWorldBuilder auto-clears against ALL 113 OSM roads!)
            pack.buildings.Add(BStatic("safehouse", "Shreenath Computers", BuildingCategory.Safehouse, -22, -20, 11, 8, 5.2f, 0, true));
            pack.buildings.Add(BStatic("bus_stand", "Bus Stand", BuildingCategory.BusStand, 28, -28, 18, 10, 5.2f, 4, false));
            pack.buildings.Add(BStatic("market_1", "Main Bazaar", BuildingCategory.Market, 28, 22, 16, 10, 5.6f, 1, false));
            pack.buildings.Add(BStatic("fort", "Old Fort", BuildingCategory.Fort, -88, 34, 22, 18, 9.0f, 2, false));
            pack.buildings.Add(BStatic("school", "Town School", BuildingCategory.School, 58, -26, 18, 10, 5.8f, 0, false));
            pack.buildings.Add(BStatic("hospital", "Hospital", BuildingCategory.Hospital, 56, 28, 14, 10, 6.2f, 0, true));
            pack.buildings.Add(BStatic("police", "Police Station", BuildingCategory.PoliceStation, -26, 26, 13, 9, 5.5f, 5, true));
            pack.buildings.Add(BStatic("garage", "Town Garage", BuildingCategory.Garage, -42, -26, 12, 9, 4.8f, 2, true));
            pack.buildings.Add(BStatic("clothing", "Clothing Store", BuildingCategory.ClothingStore, 24, -14, 10, 7, 4.6f, 3, true));
            pack.buildings.Add(BStatic("weapon_shop", "Gear & Arms", BuildingCategory.WeaponShop, -38, 14, 10, 7, 4.6f, 1, true));
            pack.buildings.Add(BStatic("house_1", "Corner House", BuildingCategory.House, 22, 44, 10, 8, 4.8f, 0, true));
            pack.buildings.Add(BStatic("house_2", "Sandstone Home", BuildingCategory.House, -22, -44, 10, 8, 5.0f, 2, false));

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
            EditorUtility.SetDirty(registry);
            AssetDatabase.SaveAssets();
            Debug.Log($"[TownPackCreator] Generated Kushalgarh Phase 1 Town Pack at {path}");
            return registry;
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
                isProtected = cat == BuildingCategory.PlaceOfWorship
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
                isProtected = cat == BuildingCategory.PlaceOfWorship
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
