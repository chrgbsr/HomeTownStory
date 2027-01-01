using HomeTownStory.CameraRig;
using HomeTownStory.Character;
using HomeTownStory.InputSystemBridge;
using HomeTownStory.Systems;
using HomeTownStory.TownSystem;
using HomeTownStory.UI;
using HomeTownStory.Vehicles;
using HomeTownStory.World;
using UnityEngine;

namespace HomeTownStory.Core
{
    /// <summary>
    /// Root scene bootstrap for HomeTown Story (Phase 1).
    /// - Enforces Android Landscape orientation
    /// - Loads offline save data & graphics preset
    /// - Shows pre-game Character Customization before entering the town
    /// - Loads the active Town Pack via Addressables / Registry (zero hard-coded towns!)
    /// - Builds world, spawns customized player, vehicles, dual camera, touch controls & HUD
    /// </summary>
    public class GameBootstrap : MonoBehaviour
    {
        [Header("Town System")]
        [Tooltip("Assign Assets/Data/TownPackRegistry.asset here (created by Town Pack Creator tool).")]
        public TownPackRegistry townRegistry;
        public bool alwaysShowCustomizationOnBoot = false;

        private TownPackLoader _loader;
        private TownWorldBuilder _worldBuilder;
        private PlayerController _player;
        private DualViewCameraRig _cameraRig;
        private TouchControlsUI _touchUI;
        private Phase1HUD _hud;
        private Transform _vehiclesRoot;
        private InteriorManager _interiors;
        private Transform _lifeRoot;
        private WeaponSystem _weapons;
        private WantedSystem _wanted;
        private PowerUpSystem _powerUps;
        private MissionManager _missions;
        private DayNightWeatherSystem _weather;
        private PlotBuilderSystem _plotBuilder;

        private void Awake()
        {
            // Force Android landscape mode
            Screen.autorotateToPortrait = false;
            Screen.autorotateToPortraitUpsideDown = false;
            Screen.autorotateToLandscapeLeft = true;
            Screen.autorotateToLandscapeRight = true;
            Screen.orientation = ScreenOrientation.LandscapeLeft;
            Screen.sleepTimeout = SleepTimeout.NeverSleep;

            SaveManager.Load();
            AudioManager.EnsureInstance();
            HindiVoiceManager.EnsureInstance();
            GraphicsQualityManager.Apply((GraphicsTier)Mathf.Clamp(SaveManager.Data.graphicsQuality, 0, 2), false);

            _loader = gameObject.AddComponent<TownPackLoader>();
            _worldBuilder = gameObject.AddComponent<TownWorldBuilder>();
            _vehiclesRoot = new GameObject("VehiclesRoot").transform;
            _vehiclesRoot.SetParent(transform, false);
        }

        private void Start()
        {
            try
            {
                if (alwaysShowCustomizationOnBoot || !SaveManager.Data.hasCompletedCustomization)
                {
                    CharacterCustomizationUI.Show(SaveManager.Data.character, OnCharacterConfirmed);
                }
                else
                {
                    StartGameWithTown(SaveManager.Data.currentTownId);
                }
            }
            catch (System.Exception ex)
            {
                ShowEmergencyMessage($"Startup Error:\n{ex.Message}");
                Debug.LogException(ex);
            }
        }

        private void ShowEmergencyMessage(string msg)
        {
            var go = new GameObject("EmergencyErrorOverlay");
            var canvas = go.AddComponent<Canvas>();
            canvas.renderMode = RenderMode.ScreenSpaceOverlay;
            canvas.sortingOrder = 999;
            var txtGo = new GameObject("Msg");
            txtGo.transform.SetParent(go.transform, false);
            var txt = txtGo.AddComponent<UnityEngine.UI.Text>();
            txt.font = Palette.GetUIFont();
            txt.fontSize = 24;
            txt.color = Palette.TextPrimary;
            txt.alignment = TextAnchor.MiddleCenter;
            txt.text = msg;
            var rt = txt.rectTransform;
            rt.anchorMin = Vector2.zero;
            rt.anchorMax = Vector2.one;
            rt.offsetMin = new Vector2(40f, 40f);
            rt.offsetMax = new Vector2(-40f, -40f);
        }

        private void OnCharacterConfirmed(CharacterCustomizationData customData)
        {
            SaveManager.Data.character = customData.Clone();
            SaveManager.Data.hasCompletedCustomization = true;
            SaveManager.Save();

            if (_player != null)
            {
                _player.ApplyCustomization(customData);
                SetGameplayActive(true);
            }
            else
            {
                StartGameWithTown(SaveManager.Data.currentTownId);
            }
        }

        public void StartGameWithTown(string townId)
        {
            _loader.LoadTown(townRegistry, townId, OnTownReady);
        }

        private void OnTownReady(TownPackData pack)
        {
            _worldBuilder.BuildWorld(pack);

            // Respawn vehicles for active Town Pack
            for (int i = _vehiclesRoot.childCount - 1; i >= 0; i--)
                Destroy(_vehiclesRoot.GetChild(i).gameObject);

            if (pack.vehicleSpawns != null)
            {
                foreach (var vs in pack.vehicleSpawns)
                    VehicleSpawnerAndVisuals.SpawnVehicle(vs, _vehiclesRoot);
            }
            // Phase 5 Full Vehicle Fleet with DISTINCT physics profiles!
            SpecialVehicleController.SpawnSpecial(VehicleKind.AutoRickshaw, new Vector3(11f, 0f, -14f), 90f, _vehiclesRoot);
            SpecialVehicleController.SpawnSpecial(VehicleKind.Tractor, new Vector3(-12f, 0f, -14f), 0f, _vehiclesRoot);
            SpecialVehicleController.SpawnSpecial(VehicleKind.Boat, new Vector3(-12f, 0.2f, 56f), 0f, _vehiclesRoot);
            SpecialVehicleController.SpawnSpecial(VehicleKind.Helicopter, new Vector3(134f, 0f, 92f), 0f, _vehiclesRoot);
            SpecialVehicleController.SpawnSpecial(VehicleKind.Plane, new Vector3(165f, 0f, -100f), 180f, _vehiclesRoot);
            VehicleSpawnerAndVisuals.SpawnVehicle(new TownVehicleSpawnSpec { spawnId = "supercar_1", kind = VehicleKind.Supercar, position = new Vector3(18f, 0f, -8f), rotationY = 90f }, _vehiclesRoot);
            VehicleSpawnerAndVisuals.SpawnVehicle(new TownVehicleSpawnSpec { spawnId = "superbike_1", kind = VehicleKind.Superbike, position = new Vector3(-18f, 0f, -8f), rotationY = 0f }, _vehiclesRoot);
            // Parked Police Station SUV with flashing lightbar (stealable!)
            PoliceVehicleController.SpawnPoliceSUV(new Vector3(-28f, 0f, 12f), 90f, _vehiclesRoot);
            // Extra city vehicles spread around expanded Kushalgarh landmarks!
            SpecialVehicleController.SpawnSpecial(VehicleKind.AutoRickshaw, new Vector3(-34f, 0f, -38f), 90f, _vehiclesRoot);
            VehicleSpawnerAndVisuals.SpawnVehicle(new TownVehicleSpawnSpec { spawnId = "supercar_2", kind = VehicleKind.Supercar, position = new Vector3(46f, 0f, 22f), rotationY = 180f }, _vehiclesRoot);
            VehicleSpawnerAndVisuals.SpawnVehicle(new TownVehicleSpawnSpec { spawnId = "superbike_2", kind = VehicleKind.Superbike, position = new Vector3(-42f, 0f, 34f), rotationY = 90f }, _vehiclesRoot);
            VehicleSpawnerAndVisuals.SpawnVehicle(new TownVehicleSpawnSpec { spawnId = "car_2", kind = VehicleKind.Car, position = new Vector3(52f, 0f, -24f), rotationY = 0f }, _vehiclesRoot);
            VehicleSpawnerAndVisuals.SpawnVehicle(new TownVehicleSpawnSpec { spawnId = "bike_2", kind = VehicleKind.Bike, position = new Vector3(22f, 0f, -68f), rotationY = 0f }, _vehiclesRoot);

            // Spawn player
            if (_player == null)
            {
                var pGo = new GameObject("Player");
                pGo.AddComponent<CharacterController>();
                _player = pGo.AddComponent<PlayerController>();
            }
            _player.ApplyCustomization(SaveManager.Data.character);
            _player.Teleport(pack.playerSpawnPosition, pack.playerSpawnYaw);

            // Camera rig
            if (_cameraRig == null)
            {
                var mainCam = Camera.main;
                GameObject camGo = mainCam != null ? mainCam.gameObject : new GameObject("Main Camera");
                camGo.tag = "MainCamera";
                var camComp = camGo.GetComponent<Camera>();
                if (camComp != null)
                {
                    camComp.enabled = true;
                    camComp.clearFlags = CameraClearFlags.Skybox;
                }
                _cameraRig = camGo.GetComponent<DualViewCameraRig>();
                if (_cameraRig == null) _cameraRig = camGo.AddComponent<DualViewCameraRig>();
            }
            _cameraRig.SetTarget(_player);

            // Phase 2: Enterable Interiors, NPCs with routines, Auto/Car/Bike Traffic, Animals!
            if (_interiors == null) _interiors = gameObject.AddComponent<InteriorManager>();
            _interiors.Initialize(_player, _worldBuilder.AllPlacedBuildings);

            if (_lifeRoot != null) Destroy(_lifeRoot.gameObject);
            _lifeRoot = new GameObject("LivingWorld").transform;
            _lifeRoot.SetParent(transform, false);

            var publicSpots = new System.Collections.Generic.List<Vector3>();
            foreach (var b in _worldBuilder.AllPlacedBuildings)
            {
                if (b.category == BuildingCategory.Market || b.category == BuildingCategory.BusStand
                    || b.category == BuildingCategory.Park || b.category == BuildingCategory.Stadium
                    || b.category == BuildingCategory.Temple || b.category == BuildingCategory.Hospital
                    || b.category == BuildingCategory.School || b.category == BuildingCategory.Safehouse)
                {
                    publicSpots.Add(new Vector3(b.centerXZ.x, 0f, b.centerXZ.y - b.sizeXZ.y * 0.5f - 4f));
                }
            }
            NPCSpawner.SpawnTownNPCs(_lifeRoot, publicSpots, _player, 24);
            // Spawn 4 live voiced street vendors right behind their colorful carts!
            SpawnVendor("panipuri", new Vector3(14f, 0.1f, -19.6f), publicSpots, 901);
            SpawnVendor("sabzi",    new Vector3(36f, 0.1f,   8.4f), publicSpots, 902);
            SpawnVendor("fal",      new Vector3(-16f, 0.1f, 10.4f), publicSpots, 903);
            SpawnVendor("samosa",   new Vector3(24f, 0.1f, -11.6f), publicSpots, 904);
            TrafficManager.SpawnTraffic(_lifeRoot, _player);
            AnimalSpawner.SpawnAnimals(_lifeRoot, publicSpots, _player);

            // Phases 3–6 Core Systems
            if (_weapons == null) _weapons = gameObject.AddComponent<WeaponSystem>();
            _weapons.Initialize(_player);

            if (_wanted == null) _wanted = gameObject.AddComponent<WantedSystem>();
            _wanted.Initialize(_player);

            if (_powerUps == null) _powerUps = gameObject.AddComponent<PowerUpSystem>();
            _powerUps.Initialize(_player, publicSpots);

            if (_missions == null) _missions = gameObject.AddComponent<MissionManager>();
            _missions.Initialize(_player);

            if (_weather == null) _weather = gameObject.AddComponent<DayNightWeatherSystem>();
            _weather.Initialize(_player);

            if (_plotBuilder == null) _plotBuilder = gameObject.AddComponent<PlotBuilderSystem>();
            _plotBuilder.Initialize(_player);

            // Touch controls & minimal GTA VC HUD (vector radar map + Settings menu)
            if (_touchUI == null) _touchUI = TouchControlsUI.Create(_player);
            else _touchUI.SetPlayer(_player);

            if (_hud == null) _hud = Phase1HUD.Create(_player, pack, _worldBuilder.AllRenderedRoads, _worldBuilder.AllPlacedBuildings, OpenCustomizationInGame, StartGameWithTown);
            else _hud.UpdateTownData(pack, _worldBuilder.AllRenderedRoads, _worldBuilder.AllPlacedBuildings);

            SetGameplayActive(true);
        }

        private void SpawnVendor(string kind, Vector3 pos, System.Collections.Generic.List<Vector3> wp, int seed)
        {
            var v = NPCSpawner.SpawnOne(_lifeRoot, pos, wp, _player, false, false, false, seed);
            v.vendorKind = kind;
            v.name = $"Vendor_{kind}";
        }

        private void OpenCustomizationInGame()
        {
            SetGameplayActive(false);
            CharacterCustomizationUI.Show(SaveManager.Data.character, OnCharacterConfirmed, false);
        }

        private void SetGameplayActive(bool active)
        {
            if (_touchUI != null) _touchUI.gameObject.SetActive(active);
            if (_hud != null) _hud.gameObject.SetActive(active);
        }

        private void OnApplicationPause(bool paused)
        {
            if (paused)
            {
                if (_player != null) _player.PersistStats();
                else SaveManager.Save();
            }
        }
    }
}
