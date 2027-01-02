using UnityEngine;
using HomeTownStory.Core;

namespace HomeTownStory.Core
{
    /// <summary>
    /// Minimal persistent player wallet used across fines, bail, lawyer fees,
    /// shops, and missions (Section 12).
    /// </summary>
    public class PlayerWallet : MonoBehaviour
    {
        public static PlayerWallet Instance { get; private set; }

        [SerializeField] private int startingBalance = 5000;
        public int Balance { get; private set; }

        private void Awake()
        {
            if (Instance != null && Instance != this) { Destroy(gameObject); return; }
            Instance = this;
            Balance = Mathf.Max(0, startingBalance);
        }

        private void Start()
        {
            EventBus.Publish(new MoneyChangedEvent(Balance, 0));
        }

        public void AddMoney(int amount)
        {
            if (amount == 0) return;
            Balance = Mathf.Max(0, Balance + amount);
            EventBus.Publish(new MoneyChangedEvent(Balance, amount));
        }

        public bool TrySpend(int amount)
        {
            if (amount < 0 || Balance < amount) return false;
            Balance -= amount;
            EventBus.Publish(new MoneyChangedEvent(Balance, -amount));
            return true;
        }

        public void SetBalance(int amount)
        {
            int delta = amount - Balance;
            Balance = Mathf.Max(0, amount);
            EventBus.Publish(new MoneyChangedEvent(Balance, delta));
        }

        private void OnDestroy()
        {
            if (Instance == this) Instance = null;
        }
    }
}
