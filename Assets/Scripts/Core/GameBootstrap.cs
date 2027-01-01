using HomeTownStory.CameraRig;
using HomeTownStory.Character;
using HomeTownStory.InputSystemBridge;
using HomeTownStory.TownSystem;
using HomeTownStory.UI;
using HomeTownStory.Vehicles;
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
        public bool alwaysShowCustomizationOnBoot = true;

        private TownPackLoader _loader;
        private TownWorldBuilder _worldBuilder;
        private PlayerController _player;
        private DualViewCameraRig _cameraRig;
        private TouchControlsUI _touchUI;
        private Phase1HUD _hud;
        private Transform _vehiclesRoot;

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
            GraphicsQualityManager.Apply((GraphicsTier)Mathf.Clamp(SaveManager.Data.graphicsQuality, 0, 2), false);

            _loader = gameObject.AddComponent<TownPackLoader>();
            _worldBuilder = gameObject.AddComponent<TownWorldBuilder>();
            _vehiclesRoot = new GameObject("VehiclesRoot").transform;
            _vehiclesRoot.SetParent(transform, false);
        }

        private void Start()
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
                _cameraRig = camGo.GetComponent<DualViewCameraRig>();
                if (_cameraRig == null) _cameraRig = camGo.AddComponent<DualViewCameraRig>();
            }
            _cameraRig.SetTarget(_player);

            // Touch controls & HUD
            if (_touchUI == null) _touchUI = TouchControlsUI.Create(_player);
            else _touchUI.SetPlayer(_player);

            if (_hud == null) _hud = Phase1HUD.Create(_player, pack, OpenCustomizationInGame);
            else _hud.SetTownInfo(pack);

            SetGameplayActive(true);
        }

        private void OpenCustomizationInGame()
        {
            SetGameplayActive(false);
            CharacterCustomizationUI.Show(SaveManager.Data.character, OnCharacterConfirmed);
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
