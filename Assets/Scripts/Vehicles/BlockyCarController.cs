using HomeTownStory.InputSystemBridge;
using UnityEngine;

namespace HomeTownStory.Vehicles
{
    /// <summary>
    /// Arcade-realistic blocky voxel car controller for Android touch and tilt steering.
    /// </summary>
    public class BlockyCarController : VehicleBase
    {
        [Header("Handling")]
        public float acceleration = 19f;
        public float brakeForce = 26f;
        public float maxForwardSpeed = 24f;
        public float maxReverseSpeed = 9f;
        public float steerSpeed = 78f;
        public float grip = 6.5f;

        public Transform[] wheels;

        protected override void Awake()
        {
            base.Awake();
            Rb.mass = 1150f;
            Rb.centerOfMass = new Vector3(0f, -0.35f, 0f);
            Rb.constraints = RigidbodyConstraints.FreezeRotationX | RigidbodyConstraints.FreezeRotationZ;
        }

        private void FixedUpdate()
        {
            float throttle = HasDriver ? TouchControlsUI.ThrottleInput : 0f;
            float steer = HasDriver ? TouchControlsUI.SteerInput : 0f;

            Vector3 vel = GetRbVelocity();
            Vector3 localVel = transform.InverseTransformDirection(vel);

            // Accelerate / reverse
            if (Mathf.Abs(throttle) > 0.05f)
            {
                float force = throttle > 0f ? acceleration : brakeForce;
                localVel.z += throttle * force * Time.fixedDeltaTime;
            }
            else
            {
                localVel.z = Mathf.MoveTowards(localVel.z, 0f, 8f * Time.fixedDeltaTime);
            }

            localVel.z = Mathf.Clamp(localVel.z, -maxReverseSpeed, maxForwardSpeed);
            // Lateral tire grip (allows gentle drift when turning fast)
            localVel.x = Mathf.Lerp(localVel.x, 0f, grip * Time.fixedDeltaTime);

            SetRbVelocity(transform.TransformDirection(localVel));

            // Steer proportionally to speed
            float speedFactor = Mathf.Clamp01(Mathf.Abs(localVel.z) / 4.5f);
            float dirSign = localVel.z >= -0.1f ? 1f : -1f;
            if (Mathf.Abs(steer) > 0.02f && speedFactor > 0.05f)
            {
                float yawDelta = steer * steerSpeed * speedFactor * dirSign * Time.fixedDeltaTime;
                Rb.MoveRotation(Rb.rotation * Quaternion.Euler(0f, yawDelta, 0f));
            }

            CurrentSpeedKmh = Mathf.Abs(localVel.z) * 3.6f;

            // Spin wheels visually
            if (wheels != null)
            {
                float wheelSpin = localVel.z * 95f * Time.fixedDeltaTime;
                foreach (var w in wheels)
                {
                    if (w != null) w.Rotate(wheelSpin, 0f, 0f, Space.Self);
                }
            }
        }
    }
}
