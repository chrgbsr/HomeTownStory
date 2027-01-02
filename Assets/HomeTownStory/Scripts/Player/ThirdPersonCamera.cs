using UnityEngine;
using HomeTownStory.Core;
using HomeTownStory.Input;
using HomeTownStory.Vehicles;

namespace HomeTownStory.Player
{
    /// <summary>
    /// Authoritative camera supporting Third-Person with wall SphereCast collision,
    /// Over-Shoulder Aim (42 deg FOV), Vehicle Chase with auto-align, and First-Person toggle.
    /// </summary>
    [RequireComponent(typeof(Camera))]
    public class ThirdPersonCamera : MonoBehaviour
    {
        [SerializeField] private CameraConfig config;
        [SerializeField] private PlayerController target;

        public bool IsFirstPerson { get; private set; }
        public float SensitivityMultiplier { get; set; } = 1.0f;
        public float BaseFovOverride { get; set; } = 58f;

        private Camera _cam;
        private VehicleController _vehicleTarget;
        private float _yaw;
        private float _pitch = 16f;
        private float _currentDistance;
        private float _lastLookInputTime;
        private Vector3 _smoothedPivot;
        private bool _initialized;

        public void Initialize(CameraConfig cfg, PlayerController player)
        {
            config = cfg;
            target = player;
            BaseFovOverride = cfg.baseFov;
            _currentDistance = cfg.defaultDistance;
        }

        public void SetVehicleTarget(VehicleController vehicle)
        {
            _vehicleTarget = vehicle;
            if (vehicle != null)
            {
                _yaw = vehicle.transform.eulerAngles.y;
                _pitch = 14f;
                _lastLookInputTime = -10f;
            }
        }

        private void Awake()
        {
            _cam = GetComponent<Camera>();
            if (config == null) config = ScriptableObject.CreateInstance<CameraConfig>();
            _currentDistance = config.defaultDistance;
            BaseFovOverride = config.baseFov;
        }

        public void ToggleFirstPerson()
        {
            IsFirstPerson = !IsFirstPerson;
        }

        public void AddRecoil(float pitchUpDeg, float yawSideDeg)
        {
            _pitch = Mathf.Clamp(_pitch - pitchUpDeg, config.minPitch, config.maxPitch);
            _yaw += yawSideDeg;
        }

        private void LateUpdate()
        {
            if (target == null) return;
            if (QualityAndPerformanceManager.Instance != null && QualityAndPerformanceManager.Instance.IsPaused)
                return;

            var input = InputManager.Instance;
            if (input != null)
            {
                if (input.CameraTogglePressedThisFrame) ToggleFirstPerson();
                Vector2 look = input.LookDelta;
                if (look.sqrMagnitude > 0.01f) _lastLookInputTime = Time.time;
                _yaw += look.x * config.lookSensitivityX * SensitivityMultiplier;
                _pitch = Mathf.Clamp(_pitch - look.y * config.lookSensitivityY * SensitivityMultiplier, config.minPitch, config.maxPitch);
            }

            float dt = Time.deltaTime;
            if (_vehicleTarget != null)
            {
                if (Time.time - _lastLookInputTime > 1.0f)
                {
                    _yaw = Mathf.LerpAngle(_yaw, _vehicleTarget.transform.eulerAngles.y, Mathf.Clamp01(dt * 3.8f));
                    _pitch = Mathf.Lerp(_pitch, 14f, Mathf.Clamp01(dt * 2.5f));
                }

                Quaternion vRot = Quaternion.Euler(_pitch, _yaw, 0f);
                Vector3 vPivot = _vehicleTarget.transform.position + Vector3.up * 2.0f;
                _smoothedPivot = Vector3.Lerp(_smoothedPivot, vPivot, Mathf.Clamp01(dt * 12f));
                float vDist = _vehicleTarget.Config != null && _vehicleTarget.Config.isTwoWheeler ? 5.8f : 7.8f;
                Vector3 vDir = vRot * -Vector3.forward;
                float allowed = vDist;
                if (Physics.SphereCast(_smoothedPivot, config.collisionRadius, vDir, out RaycastHit vHit, vDist, config.collisionMask, QueryTriggerInteraction.Ignore))
                {
                    if (!vHit.collider.transform.IsChildOf(_vehicleTarget.transform))
                        allowed = Mathf.Clamp(vHit.distance - 0.1f, config.minDistance, vDist);
                }
                _currentDistance = Mathf.Lerp(_currentDistance, allowed, Mathf.Clamp01(dt * 14f));
                transform.position = _smoothedPivot + vDir * _currentDistance;
                transform.rotation = vRot;
                float speedFov = Mathf.Clamp(BaseFovOverride + (_vehicleTarget.CurrentSpeedKmh / 150f) * 12f, BaseFovOverride, BaseFovOverride + 14f);
                _cam.fieldOfView = Mathf.Lerp(_cam.fieldOfView, speedFov, Mathf.Clamp01(dt * 6f));
                return;
            }

            bool aiming = input != null && input.AimHeld;

            if (IsFirstPerson)
            {
                float eyeY = target.IsCrouching ? 1.15f : config.firstPersonEyeHeight;
                transform.position = target.transform.position + Vector3.up * eyeY;
                transform.rotation = Quaternion.Euler(_pitch, _yaw, 0f);
                _cam.fieldOfView = Mathf.Lerp(_cam.fieldOfView, aiming ? config.aimFov : BaseFovOverride, dt * 12f);
                return;
            }

            Quaternion orbitRot = Quaternion.Euler(_pitch, _yaw, 0f);
            float pivotY = target.IsCrouching ? config.crouchPivotHeight : config.pivotHeight;
            float offsetX = aiming ? config.aimOffsetX : config.shoulderOffsetX;
            Vector3 desiredPivot = target.transform.position + Vector3.up * pivotY + (orbitRot * Vector3.right) * offsetX;

            if (!_initialized)
            {
                _smoothedPivot = desiredPivot;
                _initialized = true;
            }
            else
            {
                _smoothedPivot = Vector3.Lerp(_smoothedPivot, desiredPivot, Mathf.Clamp01(dt * config.followSmoothSpeed));
            }

            float targetDist = aiming ? config.aimDistance : config.defaultDistance;
            Vector3 castDir = orbitRot * -Vector3.forward;

            float allowedDist = targetDist;
            if (Physics.SphereCast(_smoothedPivot, config.collisionRadius, castDir, out RaycastHit hit, targetDist, config.collisionMask, QueryTriggerInteraction.Ignore))
            {
                if (!hit.collider.transform.IsChildOf(target.transform))
                    allowedDist = Mathf.Clamp(hit.distance - 0.1f, config.minDistance, targetDist);
            }

            _currentDistance = Mathf.Lerp(_currentDistance, allowedDist, Mathf.Clamp01(dt * 18f));
            transform.position = _smoothedPivot + castDir * _currentDistance;
            transform.rotation = orbitRot;

            float goalFov = aiming ? config.aimFov : BaseFovOverride;
            _cam.fieldOfView = Mathf.Lerp(_cam.fieldOfView, goalFov, Mathf.Clamp01(dt * 12f));
        }
    }
}
