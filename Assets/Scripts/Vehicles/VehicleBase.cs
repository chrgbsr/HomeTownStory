using HomeTownStory.Character;
using HomeTownStory.TownSystem;
using UnityEngine;

namespace HomeTownStory.Vehicles
{
    /// <summary>
    /// Base class for all drivable/flyable vehicles (Phase 1: Car & Bike;
    /// Phase 3+: GTA-style damage, smoke, fire, explosion & respawn hooks).
    /// </summary>
    [RequireComponent(typeof(Rigidbody))]
    public abstract class VehicleBase : MonoBehaviour
    {
        public string vehicleId = "veh_default";
        public string displayName = "Vehicle";
        public VehicleKind kind = VehicleKind.Car;
        public float maxHealth = 100f;
        public float health = 100f;
        public Transform SeatMount;

        public PlayerController Driver { get; private set; }
        public bool HasDriver => Driver != null;
        public float CurrentSpeedKmh { get; protected set; }

        protected Rigidbody Rb;
        protected Vector3 SpawnPosition;
        protected Quaternion SpawnRotation;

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
        }

        public virtual void Respawn()
        {
            health = maxHealth;
            transform.SetPositionAndRotation(SpawnPosition, SpawnRotation);
            SetRbVelocity(Vector3.zero);
            Rb.angularVelocity = Vector3.zero;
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
