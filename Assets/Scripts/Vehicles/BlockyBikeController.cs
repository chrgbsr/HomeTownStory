using HomeTownStory.Core;
using HomeTownStory.InputSystemBridge;
using UnityEngine;

namespace HomeTownStory.Vehicles
{
    /// <summary>
    /// Super-responsive chunky motorbike controller that NEVER gets stuck off-road,
    /// banks smoothly into turns, revs audio dynamically, and falls over + ejects
    /// rider on high-speed collisions!
    /// </summary>
    public class BlockyBikeController : VehicleBase
    {
        [Header("Responsive Bike Handling")]
        public float acceleration = 36f;
        public float brakeForce = 40f;
        public float maxForwardSpeed = 36f; // ~130 km/h
        public float maxReverseSpeed = 8f;
        public float steerSpeed = 138f;
        public float leanAngle = 28f;

        public Transform bodyVisual;
        public Transform[] wheels;

        private float _currentLean;

        protected override void Awake()
        {
            base.Awake();
            hidesDriverInsideCabin = false;
            crashEjectSpeedKmh = 28f; // Easier to fall off bike on high-speed crash!
            Rb.mass = 240f;
            Rb.centerOfMass = new Vector3(0f, -0.55f, 0f);
            Rb.constraints = RigidbodyConstraints.FreezeRotationX | RigidbodyConstraints.FreezeRotationZ;
        }

        private void FixedUpdate()
        {
            if (IsTumbled)
            {
                TumbleTimer -= Time.fixedDeltaTime;
                CurrentSpeedKmh = GetRbVelocity().magnitude * 3.6f;
                // Auto-upright gently once settled and unmanned only when player approaches or presses RIDE
                return;
            }

            float throttle = HasDriver ? TouchControlsUI.ThrottleInput : 0f;
            float steer = HasDriver ? TouchControlsUI.SteerInput : 0f;

            Vector3 vel = GetRbVelocity();
            Vector3 localVel = transform.InverseTransformDirection(vel);

            if (Mathf.Abs(throttle) > 0.04f)
            {
                float force = (throttle > 0f)
                    ? (localVel.z < -0.5f ? brakeForce * 1.5f : acceleration)
                    : (localVel.z > 0.5f ? brakeForce * 1.5f : brakeForce * 0.6f);
                localVel.z += throttle * force * Time.fixedDeltaTime;
            }
            else
            {
                localVel.z = Mathf.MoveTowards(localVel.z, 0f, 12f * Time.fixedDeltaTime);
            }

            localVel.z = Mathf.Clamp(localVel.z, -maxReverseSpeed, maxForwardSpeed);
            localVel.x = Mathf.Lerp(localVel.x, 0f, 14f * Time.fixedDeltaTime);
            // Keep bike cleanly grounded off-road (prevent accidental upward snag pop)
            if (localVel.y > 4f) localVel.y = 4f;
            SetRbVelocity(transform.TransformDirection(localVel));

            float speedFactor = Mathf.Clamp01(Mathf.Abs(localVel.z) / 1.8f);
            if (Mathf.Abs(steer) > 0.02f && speedFactor > 0.06f)
            {
                float dirSign = localVel.z >= -0.15f ? 1f : -1f;
                float yawDelta = steer * steerSpeed * speedFactor * dirSign * Time.fixedDeltaTime;
                Rb.MoveRotation(Rb.rotation * Quaternion.Euler(0f, yawDelta, 0f));
            }

            CurrentSpeedKmh = Mathf.Abs(localVel.z) * 3.6f;

            if (HasDriver)
                AudioManager.Instance?.UpdateEngineForKind(true, kind, Mathf.Clamp01(Mathf.Abs(localVel.z) / maxForwardSpeed));

            float targetLean = -steer * leanAngle * speedFactor;
            _currentLean = Mathf.Lerp(_currentLean, targetLean, Time.fixedDeltaTime * 11f);
            if (bodyVisual != null)
                bodyVisual.localRotation = Quaternion.Euler(0f, 0f, _currentLean);

            if (wheels != null)
            {
                float wheelSpin = localVel.z * 135f * Time.fixedDeltaTime;
                foreach (var w in wheels)
                    if (w != null) w.Rotate(wheelSpin, 0f, 0f, Space.Self);
            }
        }
    }
}
