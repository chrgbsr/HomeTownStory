using UnityEngine;
using UnityEngine.UI;
using HomeTownStory.Core;
using HomeTownStory.Input;
using HomeTownStory.Player;
using HomeTownStory.Vehicles;

namespace HomeTownStory.UI
{
    /// <summary>
    /// Modern minimal Android HUD bound strictly to EventBus events
    /// (zero per-frame polling of Player/Audio/Quality managers).
    /// </summary>
    public class MobileHUDController : MonoBehaviour
    {
        [Header("Stat Bars")]
        [SerializeField] private Image healthFill;
        [SerializeField] private Image armourFill;
        [SerializeField] private Image staminaFill;
        [SerializeField] private GameObject breathGroup;
        [SerializeField] private Image breathFill;

        [Header("Context & Dialogue")]
        [SerializeField] private GameObject talkButton;
        [SerializeField] private Text talkLabel;
        [SerializeField] private GameObject subtitleCard;
        [SerializeField] private Text subtitleSpeaker;
        [SerializeField] private Text subtitleText;

        [Header("Pause / Settings")]
        [SerializeField] private GameObject pausePanel;
        [SerializeField] private ThirdPersonCamera playerCamera;
        [SerializeField] private Text presetStatusText;

        [Header("Vehicle HUD (Phase 2)")]
        [SerializeField] private GameObject vehiclePanel;
        [SerializeField] private Text vehicleStatsText;
        [SerializeField] private GameObject flipButton;
        private VehicleController _activeVehicle;

        [Header("Time & Weather Chip (Phase 4)")]
        [SerializeField] private Text clockWeatherText;
        private string _lastTimeStr = "09:00";
        private string _lastWeatherStr = "CLEAR";

        [Header("Combat & Weapon HUD (Phase 5)")]
        [SerializeField] private Text weaponBadgeText;
        [SerializeField] private Image crosshairDot;
        [SerializeField] private GameObject safeZoneBanner;

        [Header("Wanted & Money HUD (Phase 6)")]
        [SerializeField] private Text moneyText;
        [SerializeField] private Text wantedStarsText;
        [SerializeField] private Text wantedStatusText;

        [Header("Missions & Save HUD (Phase 7)")]
        [SerializeField] private GameObject missionBanner;
        [SerializeField] private Text missionTitleText;
        [SerializeField] private Text missionObjectiveText;
        [SerializeField] private GameObject skipMissionButton;
        [SerializeField] private Text saveToastText;

        public void BindClockWeather(Text label) => clockWeatherText = label;
        public void BindMissionHud(GameObject banner, Text title, Text obj, GameObject skipBtn, Text toast)
        {
            missionBanner = banner;
            missionTitleText = title;
            missionObjectiveText = obj;
            skipMissionButton = skipBtn;
            saveToastText = toast;
        }
        public void BindCombatHud(Text weaponTxt, Image crosshair, GameObject safeBanner)
        {
            weaponBadgeText = weaponTxt;
            crosshairDot = crosshair;
            safeZoneBanner = safeBanner;
        }
        public void BindPoliceHud(Text money, Text stars, Text status)
        {
            moneyText = money;
            wantedStarsText = stars;
            wantedStatusText = status;
        }

        public void Bind(
            Image hp, Image ar, Image st, GameObject bGroup, Image bFill,
            GameObject talkBtn, Text talkTxt,
            GameObject subCard, Text subSpk, Text subTxt,
            GameObject pauseObj, ThirdPersonCamera cam, Text presetTxt)
        {
            healthFill = hp; armourFill = ar; staminaFill = st;
            breathGroup = bGroup; breathFill = bFill;
            talkButton = talkBtn; talkLabel = talkTxt;
            subtitleCard = subCard; subtitleSpeaker = subSpk; subtitleText = subTxt;
            pausePanel = pauseObj; playerCamera = cam; presetStatusText = presetTxt;
        }

        public void BindVehicleHud(GameObject panel, Text statsTxt, GameObject flipBtn)
        {
            vehiclePanel = panel;
            vehicleStatsText = statsTxt;
            flipButton = flipBtn;
        }

        private void OnEnable()
        {
            EventBus.Subscribe<PlayerStatsChangedEvent>(OnStatsChanged);
            EventBus.Subscribe<InteractionPromptEvent>(OnPromptChanged);
            EventBus.Subscribe<DialogueSubtitleEvent>(OnSubtitleChanged);
            EventBus.Subscribe<QualityChangedEvent>(OnQualityChanged);
            EventBus.Subscribe<VehicleHudEvent>(OnVehicleHudChanged);
            EventBus.Subscribe<TimeOfDayChangedEvent>(OnTimeChanged);
            EventBus.Subscribe<WeatherChangedEvent>(OnWeatherChanged);
            EventBus.Subscribe<WeaponStateChangedEvent>(OnWeaponStateChanged);
            EventBus.Subscribe<MoneyChangedEvent>(OnMoneyChanged);
            EventBus.Subscribe<WantedLevelChangedEvent>(OnWantedChanged);
            EventBus.Subscribe<MissionUpdatedEvent>(OnMissionUpdated);
            EventBus.Subscribe<MissionCompletedEvent>(OnMissionCompleted);
            EventBus.Subscribe<SaveCompletedEvent>(OnSaveCompleted);
        }

        private void OnDisable()
        {
            EventBus.Unsubscribe<PlayerStatsChangedEvent>(OnStatsChanged);
            EventBus.Unsubscribe<InteractionPromptEvent>(OnPromptChanged);
            EventBus.Unsubscribe<DialogueSubtitleEvent>(OnSubtitleChanged);
            EventBus.Unsubscribe<QualityChangedEvent>(OnQualityChanged);
            EventBus.Unsubscribe<VehicleHudEvent>(OnVehicleHudChanged);
            EventBus.Unsubscribe<TimeOfDayChangedEvent>(OnTimeChanged);
            EventBus.Unsubscribe<WeatherChangedEvent>(OnWeatherChanged);
            EventBus.Unsubscribe<WeaponStateChangedEvent>(OnWeaponStateChanged);
            EventBus.Unsubscribe<MoneyChangedEvent>(OnMoneyChanged);
            EventBus.Unsubscribe<WantedLevelChangedEvent>(OnWantedChanged);
            EventBus.Unsubscribe<MissionUpdatedEvent>(OnMissionUpdated);
            EventBus.Unsubscribe<MissionCompletedEvent>(OnMissionCompleted);
            EventBus.Unsubscribe<SaveCompletedEvent>(OnSaveCompleted);
        }

        private void OnMissionUpdated(MissionUpdatedEvent e)
        {
            if (missionBanner != null) missionBanner.SetActive(e.Active);
            if (missionTitleText != null) missionTitleText.text = e.Title.ToUpper();
            if (missionObjectiveText != null)
            {
                string tStr = e.TimeRemainingSec > 0.1f ? $"  •  {e.TimeRemainingSec:0}s" : string.Empty;
                missionObjectiveText.text = e.Active ? $"{e.ObjectiveText}  ({e.DistanceMeters:0} m){tStr}" : e.Title;
            }
            if (skipMissionButton != null) skipMissionButton.SetActive(e.Active && e.CanSkip);
        }

        private void OnMissionCompleted(MissionCompletedEvent e)
        {
            if (saveToastText != null)
                saveToastText.text = $"COMPLETE: {e.Title} (+₹{e.RewardMoney})";
        }

        private void OnSaveCompleted(SaveCompletedEvent e)
        {
            if (saveToastText != null) saveToastText.text = e.Message;
        }

        public void OnSaveSlot1() => SaveSystem.Instance?.SaveSlot(0);
        public void OnLoadSlot1() => SaveSystem.Instance?.LoadSlot(0);
        public void OnSkipMissionTap() => HomeTownStory.Missions.MissionManager.Instance?.SkipActiveMission();
        public void OnSkipCutsceneTap() => HomeTownStory.Missions.CutscenePlayer.Instance?.Skip();

        private void OnMoneyChanged(MoneyChangedEvent e)
        {
            if (moneyText != null) moneyText.text = $"₹ {e.Balance:N0}";
        }

        private void OnWantedChanged(WantedLevelChangedEvent e)
        {
            if (wantedStarsText != null)
            {
                string s = string.Empty;
                for (int i = 0; i < 5; i++) s += i < e.Stars ? "★ " : "☆ ";
                wantedStarsText.text = s.TrimEnd();
                wantedStarsText.color = e.Stars == 0
                    ? new Color(0.58f, 0.64f, 0.72f, 0.45f)
                    : e.InLineOfSight ? new Color(0.98f, 0.28f, 0.26f) : new Color(0.98f, 0.76f, 0.24f);
            }
            if (wantedStatusText != null)
            {
                wantedStatusText.text = e.Stars == 0
                    ? string.Empty
                    : e.InLineOfSight ? e.ResponseLabel : $"HIDING • {e.EscapeRemainingSec:0}s";
            }
        }

        public void AddWantedStarTest() => HomeTownStory.Police.WantedManager.Instance?.AddStars(1);
        public void ClearWantedTest() => HomeTownStory.Police.WantedManager.Instance?.ClearWanted();
        public void TriggerArrestTest() => HomeTownStory.Police.WantedManager.Instance?.TriggerArrest();

        private void OnWeaponStateChanged(WeaponStateChangedEvent e)
        {
            if (weaponBadgeText != null)
            {
                if (e.BlockedBySafeZone) weaponBadgeText.text = $"{e.WeaponName.ToUpper()}  •  SAFE ZONE";
                else if (e.IsReloading) weaponBadgeText.text = $"{e.WeaponName.ToUpper()}  •  RELOADING";
                else if (e.IsMeleeOrUnlimited) weaponBadgeText.text = $"{e.WeaponName.ToUpper()}";
                else weaponBadgeText.text = $"{e.WeaponName.ToUpper()}  •  {e.MagazineAmmo}/{e.ReserveAmmo}";
            }
            if (safeZoneBanner != null) safeZoneBanner.SetActive(e.BlockedBySafeZone);
            if (crosshairDot != null) crosshairDot.enabled = !e.BlockedBySafeZone;
        }

        public void OnFireDown() => InputManager.Instance?.SetTouchFire(true);
        public void OnFireUp() => InputManager.Instance?.SetTouchFire(false);
        public void OnReloadTap() => InputManager.Instance?.QueueReload();
        public void OnNextWeaponTap() => InputManager.Instance?.QueueNextWeapon();

        private void OnTimeChanged(TimeOfDayChangedEvent e)
        {
            _lastTimeStr = e.FormattedTime;
            RefreshClockChip();
        }

        private void OnWeatherChanged(WeatherChangedEvent e)
        {
            _lastWeatherStr = e.WeatherLabel;
            RefreshClockChip();
        }

        private void RefreshClockChip()
        {
            if (clockWeatherText != null)
                clockWeatherText.text = $"{_lastTimeStr}  •  {_lastWeatherStr}";
        }

        public void SetTimeDay() => HomeTownStory.World.TimeManager.Instance?.SetHour(10.5f);
        public void SetTimeNight() => HomeTownStory.World.TimeManager.Instance?.SetHour(21.5f);
        public void SetWeatherClear() => HomeTownStory.World.WeatherManager.Instance?.SetWeather(HomeTownStory.World.WeatherType.Clear);
        public void SetWeatherRain() => HomeTownStory.World.WeatherManager.Instance?.SetWeather(HomeTownStory.World.WeatherType.MonsoonRain);

        private void OnVehicleHudChanged(VehicleHudEvent e)
        {
            if (vehiclePanel != null) vehiclePanel.SetActive(e.InVehicle);
            if (flipButton != null) flipButton.SetActive(e.InVehicle && e.NeedsFlip);
            if (vehicleStatsText != null && e.InVehicle)
            {
                string warn = e.OnFire ? $"  |  FIRE {e.FireCountdown:0.0}s!" : string.Empty;
                vehicleStatsText.text = $"{e.Name}  •  {e.SpeedKmh:0} KM/H  •  G{e.Gear}  •  HP {e.HealthRatio * 100f:0}%  •  FUEL {e.FuelRatio * 100f:0}%{warn}";
            }
            if (e.InVehicle && _activeVehicle == null)
            {
                var all = FindObjectsByType<VehicleController>(FindObjectsSortMode.None);
                foreach (var v in all) if (v.IsOccupied) { _activeVehicle = v; break; }
            }
            else if (!e.InVehicle) _activeVehicle = null;
        }

        public void OnHornTap() => _activeVehicle?.Honk();
        public void OnLightsTap() => _activeVehicle?.ToggleLights();
        public void OnFlipTap() => _activeVehicle?.TryFlipUpright();
        public void OnExitVehicleTap() => _activeVehicle?.ExitVehicle(false);

        private void OnStatsChanged(PlayerStatsChangedEvent e)
        {
            if (healthFill != null && e.MaxHealth > 0f) healthFill.fillAmount = Mathf.Clamp01(e.Health / e.MaxHealth);
            if (armourFill != null && e.MaxArmour > 0f) armourFill.fillAmount = Mathf.Clamp01(e.Armour / e.MaxArmour);
            if (staminaFill != null && e.MaxStamina > 0f) staminaFill.fillAmount = Mathf.Clamp01(e.Stamina / e.MaxStamina);
            if (breathGroup != null) breathGroup.SetActive(e.IsUnderwater || e.Breath < e.MaxBreath - 0.5f);
            if (breathFill != null && e.MaxBreath > 0f) breathFill.fillAmount = Mathf.Clamp01(e.Breath / e.MaxBreath);
        }

        private void OnPromptChanged(InteractionPromptEvent e)
        {
            if (talkButton != null) talkButton.SetActive(e.Visible);
            if (talkLabel != null && !string.IsNullOrEmpty(e.Label)) talkLabel.text = e.Label;
        }

        private void OnSubtitleChanged(DialogueSubtitleEvent e)
        {
            if (subtitleCard != null) subtitleCard.SetActive(e.Visible);
            if (subtitleSpeaker != null) subtitleSpeaker.text = e.Speaker;
            if (subtitleText != null) subtitleText.text = e.Text;
        }

        private void OnQualityChanged(QualityChangedEvent e)
        {
            if (presetStatusText != null) presetStatusText.text = $"QUALITY: {e.Preset.ToString().ToUpper()}";
        }

        public void OnJumpTap() => InputManager.Instance?.QueueJump();
        public void OnTalkTap() => InputManager.Instance?.QueueInteract();
        public void OnCameraTap() => InputManager.Instance?.QueueCameraToggle();
        public void OnSprintDown() => InputManager.Instance?.SetTouchSprint(true);
        public void OnSprintUp() => InputManager.Instance?.SetTouchSprint(false);
        public void OnAimDown() => InputManager.Instance?.SetTouchAim(true);
        public void OnAimUp() => InputManager.Instance?.SetTouchAim(false);
        public void OnCrouchDown() => InputManager.Instance?.SetTouchCrouch(true);
        public void OnCrouchUp() => InputManager.Instance?.SetTouchCrouch(false);

        public void OnTogglePause()
        {
            bool next = pausePanel != null && !pausePanel.activeSelf;
            if (pausePanel != null) pausePanel.SetActive(next);
            InputManager.Instance?.ResetAllInputs();
            QualityAndPerformanceManager.Instance?.SetPaused(next);
        }

        public void SetPresetLow() => QualityAndPerformanceManager.Instance?.ApplyPreset(GraphicsPreset.Low);
        public void SetPresetMedium() => QualityAndPerformanceManager.Instance?.ApplyPreset(GraphicsPreset.Medium);
        public void SetPresetHigh() => QualityAndPerformanceManager.Instance?.ApplyPreset(GraphicsPreset.High);
        public void SetPresetAuto() => QualityAndPerformanceManager.Instance?.ApplyPreset(GraphicsPreset.Auto);
        public void SetVolume(float v) => AudioManager.Instance?.SetMasterVolume(v);
        public void SetSensitivity(float s) { if (playerCamera != null) playerCamera.SensitivityMultiplier = s; }
        public void SetFov(float f) { if (playerCamera != null) playerCamera.BaseFovOverride = f; }
    }
}
