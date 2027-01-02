using UnityEngine;
using HomeTownStory.Combat;
using HomeTownStory.Core;
using HomeTownStory.Player;
using HomeTownStory.World;

namespace HomeTownStory.Police
{
    /// <summary>
    /// Pooled police responder unit:
    /// - 1 star: Constable chases & uses lathi / offers arrest
    /// - 2-5 stars: Armed unit chases faster, flashes beacon, fires at player
    /// Implements IDamageable (attacking police escalates wanted to 4 stars per Section 9).
    /// </summary>
    [RequireComponent(typeof(CapsuleCollider))]
    public class PoliceUnit : MonoBehaviour, IPoolable, IDamageable
    {
        [SerializeField] private Light beaconLight;

        public bool IsAlive => _health > 0f;

        private WantedConfig _config;
        private Transform _targetPlayer;
        private PlayerController _playerCtrl;
        private TownRegionData _region;
        private int _tierStars = 1;
        private float _health = 100f;
        private float _attackCooldown;
        private float _beaconTimer;

        public void Wire(Light beacon) => beaconLight = beacon;

        public void OnSpawnedFromPool()
        {
            _health = 100f;
            _attackCooldown = 0.6f;
        }

        public void OnReturnedToPool()
        {
            _targetPlayer = null;
            _playerCtrl = null;
        }

        public void Activate(int stars, Transform player, PlayerController pc, WantedConfig cfg, TownRegionData region)
        {
            _tierStars = Mathf.Clamp(stars, 1, 5);
            _targetPlayer = player;
            _playerCtrl = pc;
            _config = cfg;
            _region = region;
            _health = _tierStars >= 4 ? 140f : 95f;
        }

        public void ApplyDamage(in DamageInfo info)
        {
            if (_health <= 0f) return;
            _health = Mathf.Max(0f, _health - info.Amount);
            EventBus.Publish(new CrimeReportedEvent("Police attacked", 4, transform.position, true));
        }

        private void Update()
        {
            if (!IsAlive || _targetPlayer == null || _config == null) return;
            if (QualityAndPerformanceManager.Instance != null && QualityAndPerformanceManager.Instance.IsPaused)
                return;

            float dt = Time.deltaTime;
            _attackCooldown -= dt;

            if (beaconLight != null)
            {
                _beaconTimer += dt * 7f;
                beaconLight.color = Mathf.Sin(_beaconTimer) > 0f ? Color.red : Color.blue;
            }

            Vector3 toPlayer = _targetPlayer.position - transform.position;
            toPlayer.y = 0f;
            float dist = toPlayer.magnitude;
            if (dist > 0.1f)
            {
                Vector3 dir = toPlayer / dist;
                transform.rotation = Quaternion.Slerp(transform.rotation, Quaternion.LookRotation(dir, Vector3.up), dt * 10f);

                float desiredRange = _tierStars >= 2 ? 11f : 1.6f;
                if (dist > desiredRange)
                {
                    float speed = _tierStars >= 2 ? _config.armedUnitSpeed : _config.constableSpeed;
                    transform.position += dir * (speed * dt);
                }
            }

            if (_region != null)
            {
                Vector3 p = transform.position;
                p.y = _region.SampleHeight(p.x, p.z);
                transform.position = p;
            }

            // Arrest when close on foot at 1-2 stars (or player very low HP)
            if (_playerCtrl != null && _playerCtrl.enabled && dist <= _config.arrestDistanceMeters)
            {
                if (_tierStars <= 2 || _playerCtrl.Health < 25f)
                {
                    WantedManager.Instance?.TriggerArrest();
                    return;
                }
            }

            // Attack
            if (_attackCooldown <= 0f)
            {
                if (_tierStars == 1 && dist <= 2.7f && _playerCtrl != null && _playerCtrl.enabled)
                {
                    _attackCooldown = _config.unitAttackCooldown;
                    _playerCtrl.ApplyDamage(_config.lathiDamage);
                }
                else if (_tierStars >= 2 && dist <= 26f && _playerCtrl != null && _playerCtrl.enabled)
                {
                    _attackCooldown = _config.unitAttackCooldown;
                    Vector3 muzzle = transform.position + Vector3.up * 1.4f + transform.forward * 0.4f;
                    Vector3 targetPt = _targetPlayer.position + Vector3.up * 1.1f;
                    CombatEffects.SpawnTracer(muzzle, targetPt, new Color(1f, 0.55f, 0.25f), 0.08f);
                    if (Random.value < 0.58f) _playerCtrl.ApplyDamage(_config.bulletDamage);
                }
            }
        }
    }
}
