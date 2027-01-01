using HomeTownStory.Character;
using HomeTownStory.Core;
using HomeTownStory.TownSystem;
using UnityEngine;

namespace HomeTownStory.Vehicles
{
    /// <summary>
    /// Base class for all drivable/flyable vehicles with:
    /// - Proper seating mode (hide visual inside enclosed car, straddle saddle on bike)
    /// - High-speed crash detection with spark burst, knockback, tumble/flip, and rider ejection!
    /// - Audio engine hum & crash SFX hooks
    /// - Safe Upright / Reset helper
    /// </summary>
    [RequireComponent(typeof(Rigidbody))]
    public abstract class VehicleBase : MonoBehaviour
    {
        public string vehicleId = "veh_default";
        public string displayName = "Vehicle";
        public VehicleKind kind = VehicleKind.Car;
        public bool hidesDriverInsideCabin = false;
        public float maxHealth = 100f;
        public float health = 100f;
        public float crashEjectSpeedKmh = 30f;
        public Transform SeatMount;

        public PlayerController Driver { get; private set; }
        public bool HasDriver => Driver != null;
        public float CurrentSpeedKmh { get; protected set; }
        public bool IsTumbled { get; protected set; }

        protected Rigidbody Rb;
        protected Vector3 SpawnPosition;
        protected Quaternion SpawnRotation;
        protected float TumbleTimer;
        private float _damageVfxTimer;
        private float _fireBlastTimer;
        private bool _isBurningDoom;

        protected virtual void Awake()
        {
            Rb = GetComponent<Rigidbody>();
            Rb.interpolation = RigidbodyInterpolation.Interpolate;
            Rb.collisionDetectionMode = CollisionDetectionMode.Continuous;
            SpawnPosition = transform.position;
            SpawnRotation = transform.rotation;
        }

        public virtual void SetDriver(PlayerController driver)
        {
            Driver = driver;
            if (driver != null)
            {
                AudioManager.Instance?.PlayDoor();
                if (IsTumbled) Upright();
            }
            else
            {
                AudioManager.Instance?.PlayDoor();
            }
        }

        public virtual void Upright()
        {
            IsTumbled = false;
            TumbleTimer = 0f;
            float yaw = transform.eulerAngles.y;
            transform.position = new Vector3(transform.position.x, Mathf.Max(0.8f, transform.position.y + 0.5f), transform.position.z);
            transform.rotation = Quaternion.Euler(0f, yaw, 0f);
            SetRbVelocity(Vector3.zero);
            Rb.angularVelocity = Vector3.zero;
            Rb.constraints = RigidbodyConstraints.FreezeRotationX | RigidbodyConstraints.FreezeRotationZ;
        }

        protected virtual void Update()
        {
            // Continuous GTA-style visible smoke (<65% HP), engine fire (<35% HP), and imminent blast!
            if (health <= 0f || health >= maxHealth * 0.65f) return;
            _damageVfxTimer -= Time.deltaTime;
            if (_damageVfxTimer <= 0f)
            {
                _damageVfxTimer = health < maxHealth * 0.35f ? 0.14f : 0.28f;
                Vector3 hoodPos = transform.position + transform.forward * 1.4f + Vector3.up * 1.0f;
                Color puff = health < maxHealth * 0.35f
                    ? (Random.value < 0.55f ? Palette.AccentMarigold : Palette.CarRed)
                    : Palette.ShadowSlate;
                HomeTownStory.Systems.WeaponSystem.SpawnComicBurst(hoodPos, puff, 1);
            }

            if (_isBurningDoom)
            {
                _fireBlastTimer -= Time.deltaTime;
                if (_fireBlastTimer <= 0f)
                {
                    _isBurningDoom = false;
                    ExplodeVehicle();
                }
            }
        }

        public virtual void ApplyDamage(float amount)
        {
            if (amount <= 0f) return;
            health = Mathf.Max(0f, health - amount);
            if (health <= maxHealth * 0.18f && !_isBurningDoom)
            {
                _isBurningDoom = true;
                _fireBlastTimer = 2.6f; // Brief dramatic countdown before huge explosion!
            }
            if (health <= 0f)
            {
                _isBurningDoom = false;
                ExplodeVehicle();
            }
        }

        protected virtual void ExplodeVehicle()
        {
            Vector3 blastPos = transform.position + Vector3.up * 0.8f;
            HomeTownStory.Systems.WeaponSystem.SpawnExplosionAt(blastPos, 9.5f, 120f, true);
            if (HasDriver) Driver.KnockOffVehicle(Vector3.up * 10f - transform.forward * 7f, 28f);
            // Pop vehicle slightly into the air dramatically before respawning!
            Rb.constraints = RigidbodyConstraints.None;
            Rb.AddForce(Vector3.up * 8f, ForceMode.VelocityChange);
            Respawn();
        }

        public virtual void Respawn()
        {
            health = maxHealth;
            IsTumbled = false;
            _isBurningDoom = false;
            _fireBlastTimer = 0f;
            TumbleTimer = 0f;
            transform.SetPositionAndRotation(SpawnPosition, SpawnRotation);
            SetRbVelocity(Vector3.zero);
            Rb.angularVelocity = Vector3.zero;
            Rb.constraints = RigidbodyConstraints.FreezeRotationX | RigidbodyConstraints.FreezeRotationZ;
        }

        protected virtual void OnCollisionEnter(Collision collision)
        {
            if (collision.collider == null) return;
            // Ignore smooth ground plane contact
            if (collision.collider.name == "Ground_Base") return;

            float impactSpeed = collision.relativeVelocity.magnitude;
            float impactKmh = impactSpeed * 3.6f;

            if (impactKmh < 14f) return;

            // Play crash sound + cartoon spark cubes
            float intensity = Mathf.Clamp01((impactKmh - 14f) / 60f);
            AudioManager.Instance?.PlayCrash(intensity);
            Vector3 hitPt = collision.contactCount > 0 ? collision.GetContact(0).point : transform.position;
            SpawnCartoonSparks(hitPt, Mathf.RoundToInt(Mathf.Lerp(4f, 10f, intensity)));

            // Damage vehicle slightly (GTA-style smoke/fire/explosion/respawn)
            ApplyDamage(intensity * 18f);

            // High-speed impact with building or another vehicle: tumble vehicle & eject rider!
            bool highSpeed = impactKmh >= crashEjectSpeedKmh;
            bool hitSolid = collision.collider.name == "Body" || collision.collider.GetComponentInParent<VehicleBase>() != null || collision.collider.name.StartsWith("Trunk") || collision.collider.name.StartsWith("Pole");

            if (highSpeed && hitSolid)
            {
                Vector3 knockDir = (transform.position - hitPt).normalized + Vector3.up * 0.45f;
                knockDir.Normalize();

                // Release tilt lock so bike/car visibly tumbles/falls over!
                IsTumbled = true;
                TumbleTimer = 2.6f;
                Rb.constraints = RigidbodyConstraints.None;
                Rb.AddForce(knockDir * Mathf.Clamp(impactSpeed * 0.65f, 4f, 12f), ForceMode.VelocityChange);
                Rb.AddTorque(new Vector3(Random.Range(-6f, 6f), Random.Range(-3f, 3f), Random.Range(-9f, 9f)), ForceMode.VelocityChange);

                if (HasDriver)
                {
                    var d = Driver;
                    Vector3 ejectVel = collision.relativeVelocity.normalized * -Mathf.Clamp(impactSpeed * 0.55f, 6f, 14f) + Vector3.up * 6.5f;
                    if (ejectVel.magnitude < 5f) ejectVel = knockDir * 8f;
                    float dmg = Mathf.Clamp(intensity * 22f, 5f, 22f);
                    d.KnockOffVehicle(ejectVel, dmg);
                }
            }
        }

        private void SpawnCartoonSparks(Vector3 pos, int count)
        {
            var mat = Palette.CreateMaterial(Palette.AccentMarigold, 0.6f, 0f, true);
            for (int i = 0; i < count; i++)
            {
                var p = GameObject.CreatePrimitive(PrimitiveType.Cube);
                p.transform.position = pos;
                p.transform.localScale = Vector3.one * Random.Range(0.14f, 0.28f);
                p.GetComponent<Renderer>().sharedMaterial = mat;
                var rb = p.AddComponent<Rigidbody>();
#if UNITY_6000_0_OR_NEWER
                rb.linearVelocity = new Vector3(Random.Range(-7f, 7f), Random.Range(3f, 8f), Random.Range(-7f, 7f));
#else
                rb.velocity = new Vector3(Random.Range(-7f, 7f), Random.Range(3f, 8f), Random.Range(-7f, 7f));
#endif
                Destroy(p.GetComponent<Collider>());
                Destroy(p, 0.55f);
            }
        }

        protected Vector3 GetRbVelocity()
        {
#if UNITY_6000_0_OR_NEWER
            return Rb.linearVelocity;
#else
            return Rb.velocity;
#endif
        }

        protected void SetRbVelocity(Vector3 v)
        {
#if UNITY_6000_0_OR_NEWER
            Rb.linearVelocity = v;
#else
            Rb.velocity = v;
#endif
        }
    }
}
