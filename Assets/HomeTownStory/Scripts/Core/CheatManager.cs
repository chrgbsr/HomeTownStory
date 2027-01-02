using UnityEngine;
using HomeTownStory.Combat;
using HomeTownStory.Core;
using HomeTownStory.Player;
using HomeTownStory.Police;
using HomeTownStory.Vehicles;
using HomeTownStory.World;

namespace HomeTownStory.Core
{
    /// <summary>
    /// Implements EVERY Section 13 cheat code from the Master Prompt.
    /// Flags CheatsUsed = true so saves record cheat usage and disable achievements.
    /// </summary>
    public class CheatManager : MonoBehaviour
    {
        public static CheatManager Instance { get; private set; }

        [SerializeField] private Transform playerTransform;
        [SerializeField] private PlayerController playerController;

        public bool CheatsUsed { get; private set; }
        public bool InfiniteFuel { get; private set; }
        public bool MoonJumpEnabled { get; private set; }
        public bool BhootNightEnabled { get; private set; }
        public bool SlowMoEnabled { get; private set; }

        public void Configure(Transform player, PlayerController pc)
        {
            playerTransform = player;
            playerController = pc;
        }

        private void Awake()
        {
            if (Instance != null && Instance != this) { Destroy(gameObject); return; }
            Instance = this;
        }

        public string ExecuteCode(string rawCode)
        {
            string code = (rawCode ?? string.Empty).Trim().ToUpperInvariant();
            if (string.IsNullOrEmpty(code)) return "Enter a cheat code.";

            string result;
            switch (code)
            {
                case "FULLHEALTH":
                    playerController?.RestoreHealthAndArmour(100f, 100f);
                    result = "FULLHEALTH: Health & Armour full!";
                    break;
                case "PAISA":
                    PlayerWallet.Instance?.AddMoney(100000);
                    result = "PAISA: +₹1,00,000 added!";
                    break;
                case "ALLGUNS":
                    PlayerCombat.Instance?.RefillAllAmmo();
                    result = "ALLGUNS: All weapons & ammo refilled!";
                    break;
                case "NOPOLICE":
                    if (WantedManager.Instance != null)
                    {
                        WantedManager.Instance.ClearWanted();
                        WantedManager.Instance.Frozen = true;
                    }
                    result = "NOPOLICE: Wanted cleared & frozen!";
                    break;
                case "MOREPOLICE":
                    if (WantedManager.Instance != null)
                    {
                        WantedManager.Instance.Frozen = false;
                        WantedManager.Instance.AddStars(2);
                    }
                    result = "MOREPOLICE: +2 stars!";
                    break;
                case "SUPERCAR":
                    VehicleFleetManager.Instance?.SpawnNearPlayer("supercar", playerTransform, 6.5f);
                    result = "SUPERCAR: Vayu GT spawned!";
                    break;
                case "UDANKHATOLA":
                    VehicleFleetManager.Instance?.SpawnNearPlayer("helicopter", playerTransform, 9.0f);
                    result = "UDANKHATOLA: Helicopter spawned!";
                    break;
                case "JETPACK":
                    VehicleFleetManager.Instance?.SpawnNearPlayer("jetpack", playerTransform, 3.5f);
                    result = "JETPACK: Vayu Pack spawned!";
                    break;
                case "BARISH":
                    WeatherManager.Instance?.SetWeather(WeatherType.MonsoonRain);
                    result = "BARISH: Monsoon rain started!";
                    break;
                case "RAAT":
                    TimeManager.Instance?.SetHour(22.5f);
                    result = "RAAT: Switched to Night!";
                    break;
                case "DIN":
                    TimeManager.Instance?.SetHour(10.5f);
                    result = "DIN: Switched to Day!";
                    break;
                case "MOONJUMP":
                    MoonJumpEnabled = !MoonJumpEnabled;
                    Physics.gravity = new Vector3(0f, MoonJumpEnabled ? -4.2f : -9.81f, 0f);
                    result = $"MOONJUMP: {(MoonJumpEnabled ? "ON" : "OFF")}";
                    break;
                case "BHOOTNIGHT":
                    BhootNightEnabled = !BhootNightEnabled;
                    if (BhootNightEnabled)
                    {
                        TimeManager.Instance?.SetHour(23.5f);
                        RenderSettings.ambientLight = new Color(0.14f, 0.24f, 0.18f);
                    }
                    result = $"BHOOTNIGHT: {(BhootNightEnabled ? "ZOMBIE NIGHT ON" : "OFF")}";
                    break;
                case "INFINITEFUEL":
                    InfiniteFuel = !InfiniteFuel;
                    result = $"INFINITEFUEL: {(InfiniteFuel ? "ON" : "OFF")}";
                    break;
                case "SLOWMO":
                    SlowMoEnabled = !SlowMoEnabled;
                    if (QualityAndPerformanceManager.Instance == null || !QualityAndPerformanceManager.Instance.IsPaused)
                        Time.timeScale = SlowMoEnabled ? 0.45f : 1.0f;
                    result = $"SLOWMO: {(SlowMoEnabled ? "ON" : "OFF")}";
                    break;
                default:
                    return $"Unknown code: {code}";
            }

            CheatsUsed = true;
            AudioManager.Instance?.PlayInteractionDialogue("Phone Cheat", result, null);
            return result;
        }

        private void OnDestroy()
        {
            Physics.gravity = new Vector3(0f, -9.81f, 0f);
            if (Instance == this) Instance = null;
        }
    }
}
