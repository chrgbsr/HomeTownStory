using HomeTownStory.InputSystemBridge;
using UnityEngine;

namespace HomeTownStory.Vehicles
{
    /// <summary>
    /// Nimble chunky voxel motorbike controller with banking lean into turns.
    /// </summary>
    public class BlockyBikeController : VehicleBase
    {
        [Header("Bike Handling")]
        public float acceleration = 25f;
        public float brakeForce = 28f;
        public float maxForwardSpeed = 30f;
        public float maxReverseSpeed = 6f;
        public float steerSpeed = 108f;
        public float leanAngle = 22f;

        public Transform bodyVisual;
        public Transform[] wheels;

        private float _currentLean;

        protected override void Awake()
        {
            base.Awake();
            Rb.mass = 260f;
            Rb.centerOfMass = new Vector3(0f, -0.4f, 0f);
            Rb.constraints = RigidbodyConstraints.FreezeRotationX | RigidbodyConstraints.FreezeRotationZ;
        }

        private void FixedUpdate()
        {
            float throttle = HasDriver ? TouchControlsUI.ThrottleInput : 0f;
            float steer = HasDriver ? TouchControlsUI.SteerInput : 0f;

            Vector3 vel = GetRbVelocity();
            Vector3 localVel = transform.InverseTransformDirection(vel);

            if (Mathf.Abs(throttle) > 0.05f)
            {
                float force = throttle > 0f ? acceleration : brakeForce;
                localVel.z += throttle * force * Time.fixedDeltaTime;
            }
            else
            {
                localVel.z = Mathf.MoveTowards(localVel.z, 0f, 10f * Time.fixedDeltaTime);
            }

            localVel.z = Mathf.Clamp(localVel.z, -maxReverseSpeed, maxForwardSpeed);
            localVel.x = Mathf.Lerp(localVel.x, 0f, 11f * Time.fixedDeltaTime);
            SetRbVelocity(transform.TransformDirection(localVel));

            float speedFactor = Mathf.Clamp01(Mathf.Abs(localVel.z) / 3.2f);
            if (Mathf.Abs(steer) > 0.02f && speedFactor > 0.05f)
            {
                float dirSign = localVel.z >= -0.1f ? 1f : -1f;
                float yawDelta = steer * steerSpeed * speedFactor * dirSign * Time.fixedDeltaTime;
                Rb.MoveRotation(Rb.rotation * Quaternion.Euler(0f, yawDelta, 0f));
            }

            CurrentSpeedKmh = Mathf.Abs(localVel.z) * 3.6f;

            float targetLean = -steer * leanAngle * speedFactor;
            _currentLean = Mathf.Lerp(_currentLean, targetLean, Time.fixedDeltaTime * 9f);
            if (bodyVisual != null)
                bodyVisual.localRotation = Quaternion.Euler(0f, 0f, _currentLean);

            if (wheels != null)
            {
                float wheelSpin = localVel.z * 115f * Time.fixedDeltaTime;
                foreach (var w in wheels)
                {
                    if (w != null) w.Rotate(wheelSpin, 0f, 0f, Space.Self);
                }
            }
        }
    }
}
