using System.Collections.Generic;
using UnityEngine;
using HomeTownStory.Core;
using HomeTownStory.World;

namespace HomeTownStory.Combat
{
    /// <summary>
    /// Handles Rockets, Grenades (bouncing fuse), and Petrol Bombs (fire zone ticks).
    /// Respects ProtectedZoneMarker so explosions never damage places of worship.
    /// </summary>
    [RequireComponent(typeof(Rigidbody), typeof(SphereCollider))]
    public class CombatProjectile : MonoBehaviour
    {
        private WeaponKind _kind;
        private float _damage;
        private float _blastRadius;
        private float _fuseRemaining;
        private float _fireTickTimer;
        private bool _detonated;
        private bool _burningPool;
        private Transform _attacker;
        private Rigidbody _rb;
        private readonly Collider[] _blastHits = new Collider[24];
        private readonly HashSet<IDamageable> _damagedThisTick = new HashSet<IDamageable>();

        public void Launch(WeaponKind kind, Vector3 initialVelocity, float damage, float blastRadius, float fuseSeconds, Transform attacker)
        {
            _kind = kind;
            _damage = damage;
            _blastRadius = Mathf.Max(2f, blastRadius);
            _fuseRemaining = Mathf.Max(0.4f, fuseSeconds);
            _attacker = attacker;
            _rb = GetComponent<Rigidbody>();
            _rb.collisionDetectionMode = CollisionDetectionMode.ContinuousDynamic;
            _rb.useGravity = kind != WeaponKind.RocketLauncher;
            _rb.linearVelocity = initialVelocity;
        }

        private void Update()
        {
            if (QualityAndPerformanceManager.Instance != null && QualityAndPerformanceManager.Instance.IsPaused)
                return;

            float dt = Time.deltaTime;
            if (_burningPool)
            {
                _fuseRemaining -= dt;
                _fireTickTimer -= dt;
                if (_fireTickTimer <= 0f)
                {
                    _fireTickTimer = 0.45f;
                    ApplyRadialDamage(_damage * 0.25f, true);
                }
                if (_fuseRemaining <= 0f) Destroy(gameObject);
                return;
            }

            _fuseRemaining -= dt;
            if (_fuseRemaining <= 0f)
                Detonate();
        }

        private void OnCollisionEnter(Collision col)
        {
            if (_detonated || _burningPool) return;
            if (col.collider != null && _attacker != null && col.collider.transform.IsChildOf(_attacker))
                return;

            if (_kind == WeaponKind.RocketLauncher)
            {
                Detonate();
            }
            else if (_kind == WeaponKind.PetrolBomb)
            {
                StartFirePool();
            }
        }

        private void StartFirePool()
        {
            if (_burningPool) return;
            _burningPool = true;
            _fuseRemaining = 4.5f;
            _fireTickTimer = 0.1f;
            _rb.linearVelocity = Vector3.zero;
            _rb.isKinematic = true;
            transform.localScale = new Vector3(_blastRadius * 0.9f, 0.22f, _blastRadius * 0.9f);
            CombatEffects.SpawnBlastSphere(transform.position, _blastRadius * 0.7f, new Color(1f, 0.42f, 0.08f, 0.8f));
            EventBus.Publish(new NoiseEvent(transform.position, 28f, "crash"));
        }

        private void Detonate()
        {
            if (_detonated) return;
            _detonated = true;

            Color c = _kind == WeaponKind.PetrolBomb ? new Color(1f, 0.36f, 0.08f) : new Color(1f, 0.62f, 0.16f);
            CombatEffects.SpawnBlastSphere(transform.position, _blastRadius, c);
            CombatEffects.PlayBlastSound(transform.position);
            EventBus.Publish(new NoiseEvent(transform.position, 55f, "gun"));
            ApplyRadialDamage(_damage, false);
            Destroy(gameObject);
        }

        private void ApplyRadialDamage(float maxDmg, bool isFireTick)
        {
            if (ProtectedZoneMarker.IsIndestructibleAt(transform.position)) return;

            int count = Physics.OverlapSphereNonAlloc(transform.position, _blastRadius, _blastHits, ~0, QueryTriggerInteraction.Ignore);
            _damagedThisTick.Clear();

            for (int i = 0; i < count; i++)
            {
                var col = _blastHits[i];
                if (col == null) continue;
                var dmgTarget = col.GetComponentInParent<IDamageable>();
                if (dmgTarget == null || !dmgTarget.IsAlive || !_damagedThisTick.Add(dmgTarget)) continue;

                Vector3 hitPos = col.ClosestPoint(transform.position);
                if (ProtectedZoneMarker.IsIndestructibleAt(hitPos)) continue;

                float dist = Vector3.Distance(transform.position, hitPos);
                float falloff = Mathf.Clamp01(1f - (dist / (_blastRadius * 1.15f)));
                float finalDmg = maxDmg * Mathf.Max(0.25f, falloff);
                Vector3 dir = (hitPos - transform.position).normalized;

                dmgTarget.ApplyDamage(new DamageInfo(finalDmg, hitPos, -dir, dir, false, !isFireTick, true, _attacker));
            }
        }
    }
}
