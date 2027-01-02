using System;
using UnityEngine;
using HomeTownStory.Core;

namespace HomeTownStory.Economy
{
    public enum SideJobType
    {
        Delivery = 0,
        TaxiAuto = 1,
        EMitraCounter = 2,
        RunawayBuffalo = 3,
        WeddingBandRescue = 4,
        OtpMonkeyChase = 5,
        AmbulanceRun = 6,
        FireResponse = 7
    }

    /// <summary>
    /// Section 10 & 12 Side Jobs, Funny Local Contracts, Double-Money bonus,
    /// and passive property income (Shreenath Tech Hub).
    /// </summary>
    public class SideJobManager : MonoBehaviour
    {
        public static SideJobManager Instance { get; private set; }

        [SerializeField] private float passiveIncomeIntervalSec = 60f;
        [SerializeField] private int shopPassivePayout = 450;

        public bool DoubleMoneyActive => _doubleMoneyTimer > 0f;
        public string ActiveJobName { get; private set; } = string.Empty;

        private float _doubleMoneyTimer;
        private float _incomeTimer;
        private float _jobTimer;
        private int _pendingJobReward;
        private bool _jobRunning;

        public void ActivateDoubleMoney(float seconds = 60f)
        {
            _doubleMoneyTimer = Mathf.Max(_doubleMoneyTimer, seconds);
            AudioManager.Instance?.PlayInteractionDialogue("Power-Up", "Double Money active for 60 seconds!", null);
        }

        private void Awake()
        {
            if (Instance != null && Instance != this) { Destroy(gameObject); return; }
            Instance = this;
        }

        private void Update()
        {
            if (QualityAndPerformanceManager.Instance != null && QualityAndPerformanceManager.Instance.IsPaused)
                return;

            float dt = Time.deltaTime;
            if (_doubleMoneyTimer > 0f) _doubleMoneyTimer -= dt;

            _incomeTimer += dt;
            if (_incomeTimer >= passiveIncomeIntervalSec)
            {
                _incomeTimer = 0f;
                int amt = ApplyBonus(shopPassivePayout);
                PlayerWallet.Instance?.AddMoney(amt);
                AudioManager.Instance?.PlayInteractionDialogue("Shreenath Tech Hub", $"Shop income collected: +₹{amt}", null);
            }

            if (_jobRunning)
            {
                _jobTimer -= dt;
                if (_jobTimer <= 0f)
                {
                    _jobRunning = false;
                    int pay = ApplyBonus(_pendingJobReward);
                    PlayerWallet.Instance?.AddMoney(pay);
                    AudioManager.Instance?.PlayInteractionDialogue(ActiveJobName, $"Job complete! Earned +₹{pay}", null);
                    ActiveJobName = string.Empty;
                }
            }
        }

        public void StartRandomFunnyJob()
        {
            if (_jobRunning) return;
            var jobs = (SideJobType[])Enum.GetValues(typeof(SideJobType));
            var picked = jobs[UnityEngine.Random.Range(0, jobs.Length)];
            StartJob(picked);
        }

        public void StartJob(SideJobType job)
        {
            _jobRunning = true;
            _jobTimer = 18f;
            switch (job)
            {
                case SideJobType.RunawayBuffalo:
                    ActiveJobName = "Runaway Buffalo"; _pendingJobReward = 900;
                    AudioManager.Instance?.PlayInteractionDialogue("Bazaar Uncle", "Arre bhains bhaag gayi! Catch her near Haat ground!", null);
                    break;
                case SideJobType.WeddingBandRescue:
                    ActiveJobName = "Wedding Band Rescue"; _pendingJobReward = 1200;
                    AudioManager.Instance?.PlayInteractionDialogue("DJ Master", "Save my speakers before the baraat leaves!", null);
                    break;
                case SideJobType.OtpMonkeyChase:
                    ActiveJobName = "OTP Monkey Chase"; _pendingJobReward = 1100;
                    AudioManager.Instance?.PlayInteractionDialogue("Shreenath Tech", "A monkey stole my OTP phone! Get it back fast!", null);
                    break;
                case SideJobType.EMitraCounter:
                    ActiveJobName = "e-Mitra Rush"; _pendingJobReward = 750;
                    AudioManager.Instance?.PlayInteractionDialogue("Shreenath Tech", "Clearing ration card forms at the counter!", null);
                    break;
                case SideJobType.AmbulanceRun:
                    ActiveJobName = "Ambulance Run"; _pendingJobReward = 1400;
                    AudioManager.Instance?.PlayInteractionDialogue("Jeevan Hospital", "Emergency pickup en route!", null);
                    break;
                case SideJobType.FireResponse:
                    ActiveJobName = "Fire Response"; _pendingJobReward = 1500;
                    AudioManager.Instance?.PlayInteractionDialogue("Agni Force", "Haystack fire near farm track — rushing in!", null);
                    break;
                case SideJobType.TaxiAuto:
                    ActiveJobName = "Auto Ride"; _pendingJobReward = 650;
                    AudioManager.Instance?.PlayInteractionDialogue("Passenger", "Bus Stand se Bazaar chalo bhaiya!", null);
                    break;
                default:
                    ActiveJobName = "Chai Delivery"; _pendingJobReward = 600;
                    AudioManager.Instance?.PlayInteractionDialogue("Chai Stall", "Deliver cutting chai before it cools!", null);
                    break;
            }
        }

        private int ApplyBonus(int baseAmount) => DoubleMoneyActive ? baseAmount * 2 : baseAmount;

        private void OnDestroy()
        {
            if (Instance == this) Instance = null;
        }
    }
}
