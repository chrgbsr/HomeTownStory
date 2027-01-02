using System;
using System.Collections.Generic;
using UnityEngine;
using UnityEngine.UI;
using HomeTownStory.Core;
using HomeTownStory.Input;

namespace HomeTownStory.Police
{
    [Serializable]
    public struct FirRecord
    {
        public string firNumber;
        public string sectionCode;
        public string offense;
        public int bailAmount;
        public int fineAmount;
        public bool resolved;
    }

    /// <summary>
    /// Fictional FIR, Bail, Lawyer Hiring (Cheap/Normal/Expert), and Court Hearing flow (Section 9).
    /// Wakes player safely at the police station without ever losing mission progress.
    /// </summary>
    public class CourtCaseSystem : MonoBehaviour
    {
        public static CourtCaseSystem Instance { get; private set; }

        [Header("UI References")]
        [SerializeField] private GameObject panelRoot;
        [SerializeField] private Text headerText;
        [SerializeField] private Text bodyText;
        [SerializeField] private Text verdictText;

        public IReadOnlyList<FirRecord> CaseHistory => _cases;

        private readonly List<FirRecord> _cases = new List<FirRecord>(16);
        private FirRecord _activeCase;
        private bool _hasActiveCase;

        public void Bind(GameObject root, Text header, Text body, Text verdict)
        {
            panelRoot = root;
            headerText = header;
            bodyText = body;
            verdictText = verdict;
        }

        private void Awake()
        {
            if (Instance != null && Instance != this) { Destroy(gameObject); return; }
            Instance = this;
            if (panelRoot != null) panelRoot.SetActive(false);
        }

        private void OnEnable() => EventBus.Subscribe<PlayerArrestedEvent>(OnPlayerArrested);
        private void OnDisable() => EventBus.Unsubscribe<PlayerArrestedEvent>(OnPlayerArrested);

        private void OnPlayerArrested(PlayerArrestedEvent e)
        {
            _activeCase = new FirRecord
            {
                firNumber = e.FirNumber,
                sectionCode = e.SectionCode,
                offense = e.OffenseSummary,
                bailAmount = e.BailAmount,
                fineAmount = e.FineAmount,
                resolved = false
            };
            _cases.Add(_activeCase);
            _hasActiveCase = true;

            InputManager.Instance?.ResetAllInputs();
            QualityAndPerformanceManager.Instance?.SetPaused(true);

            if (panelRoot != null) panelRoot.SetActive(true);
            if (headerText != null) headerText.text = $"ARRESTED  •  {e.FirNumber}";
            if (bodyText != null)
            {
                int bal = PlayerWallet.Instance != null ? PlayerWallet.Instance.Balance : 0;
                bodyText.text =
                    $"Section: {e.SectionCode}\n" +
                    $"Charge: {e.OffenseSummary}\n" +
                    $"Bail: ₹{e.BailAmount}   |   Fine: ₹{e.FineAmount}   |   Wallet: ₹{bal}\n\n" +
                    "Choose how to handle this hearing (mission progress is safe):";
            }
            if (verdictText != null) verdictText.text = string.Empty;
        }

        public void OnPayBail()
        {
            if (!_hasActiveCase) return;
            var wallet = PlayerWallet.Instance;
            int cost = _activeCase.bailAmount;
            if (wallet != null && wallet.TrySpend(cost))
                ResolveCase($"Bail paid (₹{cost}). Released from Kushalgarh Thana!");
            else
                SetVerdict("Not enough money for bail — try Community Service or Jail Skip.");
        }

        public void OnHireCheapLawyer() => RunLawyerHearing("Cheap Lawyer", WantedManager.Instance?.Config.cheapLawyerFee ?? 250, 0.38f);
        public void OnHireNormalLawyer() => RunLawyerHearing("Normal Lawyer", WantedManager.Instance?.Config.normalLawyerFee ?? 800, 0.68f);
        public void OnHireExpertLawyer() => RunLawyerHearing("Expert Lawyer", WantedManager.Instance?.Config.expertLawyerFee ?? 2000, 0.90f);

        private void RunLawyerHearing(string tier, int fee, float winChance)
        {
            if (!_hasActiveCase) return;
            var wallet = PlayerWallet.Instance;
            if (wallet != null && !wallet.TrySpend(fee))
            {
                SetVerdict($"Need ₹{fee} to hire {tier}.");
                return;
            }

            if (UnityEngine.Random.value <= winChance)
            {
                ResolveCase($"{tier} argued well! Case dismissed — released free.");
            }
            else
            {
                int reducedFine = Mathf.RoundToInt(_activeCase.fineAmount * 0.5f);
                wallet?.TrySpend(Mathf.Min(reducedFine, wallet.Balance));
                ResolveCase($"Judge ordered reduced fine (₹{reducedFine}). Case closed!");
            }
        }

        public void OnCommunityService()
        {
            if (!_hasActiveCase) return;
            ResolveCase("Completed Bazaar Clean-Up service! Charges dropped.");
        }

        public void OnJailTimeSkip()
        {
            if (!_hasActiveCase) return;
            HomeTownStory.World.TimeManager.Instance?.AdvanceHours(6f);
            ResolveCase("Served short 6-hour lockup skip. Released outside Thana!");
        }

        private void ResolveCase(string message)
        {
            _activeCase.resolved = true;
            if (_cases.Count > 0) _cases[_cases.Count - 1] = _activeCase;
            _hasActiveCase = false;

            SetVerdict(message);
            AudioManager.Instance?.PlayInteractionDialogue("Court Clerk", message, null);
            if (panelRoot != null) panelRoot.SetActive(false);
            QualityAndPerformanceManager.Instance?.SetPaused(false);
        }

        private void SetVerdict(string msg)
        {
            if (verdictText != null) verdictText.text = msg;
        }

        private void OnDestroy()
        {
            if (Instance == this) Instance = null;
        }
    }
}
