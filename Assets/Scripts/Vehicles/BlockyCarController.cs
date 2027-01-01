using HomeTownStory.Core;
using HomeTownStory.InputSystemBridge;
using UnityEngine;

namespace HomeTownStory.Vehicles
{
    /// <summary>
    /// Snappy, responsive blocky car controller (GTA-style arcade grip + drift feel,
    /// driver sits cleanly INSIDE the cabin, high-speed crash tumble & sparks).
    /// </summary>
    public class BlockyCarController : VehicleBase
    {
        [Header("Responsive Car Handling")]
        public float acceleration = 28f;
        public float brakeForce = 36f;
        public float maxForwardSpeed = 30f; // ~108 km/h
        public float maxReverseSpeed = 12f;
        public float steerSpeed = 112f;
        public float grip = 9.5f;

        public Transform[] wheels;

        protected override void Awake()
        {
            base.Awake();
            hidesDriverInsideCabin = true;
            crashEjectSpeedKmh = 46f;
            Rb.mass = 1150f;
            Rb.centerOfMass = new Vector3(0f, -0.45f, 0f);
            Rb.constraints = RigidbodyConstraints.FreezeRotationX | RigidbodyConstraints.FreezeRotationZ;
        }

        private void FixedUpdate()
        {
            if (IsTumbled)
            {
                TumbleTimer -= Time.fixedDeltaTime;
                CurrentSpeedKmh = GetRbVelocity().magnitude * 3.6f;
                return;
            }

            float throttle = HasDriver ? TouchControlsUI.ThrottleInput : 0f;
            float steer = HasDriver ? TouchControlsUI.SteerInput : 0f;

            Vector3 vel = GetRbVelocity();
            Vector3 localVel = transform.InverseTransformDirection(vel);

            if (Mathf.Abs(throttle) > 0.04f)
            {
                float force = (throttle > 0f)
                    ? (localVel.z < -0.5f ? brakeForce * 1.4f : acceleration)
                    : (localVel.z > 0.5f ? brakeForce * 1.4f : brakeForce * 0.65f);
                localVel.z += throttle * force * Time.fixedDeltaTime;
            }
            else
            {
                localVel.z = Mathf.MoveTowards(localVel.z, 0f, 11f * Time.fixedDeltaTime);
            }

            localVel.z = Mathf.Clamp(localVel.z, -maxReverseSpeed, maxForwardSpeed);
            localVel.x = Mathf.Lerp(localVel.x, 0f, grip * Time.fixedDeltaTime);

            SetRbVelocity(transform.TransformDirection(localVel));

            // Instant responsive steering even at low speeds
            float speedFactor = Mathf.Clamp01(Mathf.Abs(localVel.z) / 2.2f);
            float dirSign = localVel.z >= -0.15f ? 1f : -1f;
            if (Mathf.Abs(steer) > 0.02f && speedFactor > 0.08f)
            {
                float yawDelta = steer * steerSpeed * speedFactor * dirSign * Time.fixedDeltaTime;
                Rb.MoveRotation(Rb.rotation * Quaternion.Euler(0f, yawDelta, 0f));
            }

            CurrentSpeedKmh = Mathf.Abs(localVel.z) * 3.6f;

            if (HasDriver)
                AudioManager.Instance?.UpdateEngineForKind(true, kind, Mathf.Clamp01(Mathf.Abs(localVel.z) / maxForwardSpeed));

            if (wheels != null)
            {
                float wheelSpin = localVel.z * 110f * Time.fixedDeltaTime;
                foreach (var w in wheels)
                    if (w != null) w.Rotate(wheelSpin, 0f, 0f, Space.Self);
            }
        }
    }
}
