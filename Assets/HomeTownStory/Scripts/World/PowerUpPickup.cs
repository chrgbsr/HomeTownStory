using UnityEngine;
using HomeTownStory.Core;
using HomeTownStory.Economy;
using HomeTownStory.Player;
using HomeTownStory.Police;

namespace HomeTownStory.World
{
    public enum PowerUpType
    {
        Health = 0,
        Armour = 1,
        DoubleMoney60s = 2,
        ReduceWantedStar = 3,
        CashBundle = 4
    }

    /// <summary>
    /// Section 12 collectible power-up pickups scattered around town (auto-respawn after 45s).
    /// </summary>
    [RequireComponent(typeof(SphereCollider))]
    public class PowerUpPickup : MonoBehaviour
    {
        [SerializeField] private PowerUpType type = PowerUpType.CashBundle;
        [SerializeField] private float respawnSeconds = 45f;

        private bool _available = true;
        private float _respawnTimer;
        private Renderer _renderer;

        public void Configure(PowerUpType t) => type = t;

        private void Awake()
        {
            GetComponent<SphereCollider>().isTrigger = true;
            _renderer = GetComponent<Renderer>();
        }

        private void Update()
        {
            if (_available)
            {
                transform.Rotate(Vector3.up, 75f * Time.deltaTime, Space.World);
                return;
            }
            _respawnTimer -= Time.deltaTime;
            if (_respawnTimer <= 0f)
            {
                _available = true;
                if (_renderer != null) _renderer.enabled = true;
            }
        }

        private void OnTriggerEnter(Collider other)
        {
            if (!_available) return;
            if (!other.TryGetComponent<PlayerController>(out _)) return;

            _available = false;
            _respawnTimer = respawnSeconds;
            if (_renderer != null) _renderer.enabled = false;

            switch (type)
            {
                case PowerUpType.Health:
                    if (other.TryGetComponent<PlayerController>(out var hp)) hp.RestoreHealthAndArmour(100f, 0f);
                    AudioManager.Instance?.PlayInteractionDialogue("Pickup", "Health Boost (+100)!", null);
                    break;
                case PowerUpType.Armour:
                    if (other.TryGetComponent<PlayerController>(out var ar)) ar.RestoreHealthAndArmour(0f, 100f);
                    AudioManager.Instance?.PlayInteractionDialogue("Pickup", "Armour Vest Restored (+100)!", null);
                    break;
                case PowerUpType.DoubleMoney60s:
                    SideJobManager.Instance?.ActivateDoubleMoney(60f);
                    break;
                case PowerUpType.ReduceWantedStar:
                    WantedManager.Instance?.ReduceStars(1);
                    AudioManager.Instance?.PlayInteractionDialogue("Pickup", "Wanted level reduced by 1 star!", null);
                    break;
                default:
                    PlayerWallet.Instance?.AddMoney(1000);
                    AudioManager.Instance?.PlayInteractionDialogue("Pickup", "+₹1,000 Cash Bundle!", null);
                    break;
            }
        }
    }
}
