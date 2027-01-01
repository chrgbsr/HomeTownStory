using HomeTownStory.Character;
using HomeTownStory.InputSystemBridge;
using UnityEngine;

namespace HomeTownStory.CameraRig
{
    /// <summary>
    /// Smooth Third-Person / First-Person toggle camera with touch-drag orbit,
    /// vehicle follow zoom, shoulder framing, and sphere-cast wall clamping.
    /// </summary>
    public class DualViewCameraRig : MonoBehaviour
    {
        public Transform target;
        public PlayerController player;

        [Header("Third-Person Framing")]
        public float distance = 5.8f;
        public Vector3 shoulderOffset = new Vector3(0.45f, 1.65f, 0f);
        public float vehicleDistance = 8.2f;
        public float vehicleHeight = 2.8f;

        [Header("First-Person Framing")]
        public Vector3 firstPersonOffset = new Vector3(0f, 1.56f, 0.14f);

        [Header("Orbit & Smoothing")]
        public float sensitivity = 0.22f;
        public float minPitch = -35f;
        public float maxPitch = 65f;
        public float followDamping = 10f;
        public LayerMask collisionMask = ~0;

        public bool IsFirstPerson { get; private set; }

        private Camera _cam;
        private float _yaw;
        private float _pitch = 18f;
        private Vector3 _smoothedPivot;

        private void Awake()
        {
            _cam = GetComponent<Camera>();
            if (_cam == null) _cam = gameObject.AddComponent<Camera>();
            _cam.nearClipPlane = 0.15f;
            _cam.farClipPlane = 1200f;
            _cam.fieldOfView = 58f;
        }

        public void SetTarget(PlayerController p)
        {
            player = p;
            target = p.transform;
            _yaw = target.eulerAngles.y;
            _smoothedPivot = target.position + Vector3.up * 1.6f;
            p.SetCameraTransform(transform);
        }

        public void ToggleView()
        {
            IsFirstPerson = !IsFirstPerson;
            if (player != null && player.CharacterVisual != null)
                player.CharacterVisual.SetFirstPersonVisibility(IsFirstPerson);
        }

        private void LateUpdate()
        {
            if (TouchControlsUI.ConsumeCameraTogglePressed())
                ToggleView();

            if (target == null) return;

            Vector2 look = TouchControlsUI.LookDelta;
            _yaw += look.x * sensitivity;
            _pitch = Mathf.Clamp(_pitch - look.y * sensitivity, minPitch, maxPitch);

            bool inVehicle = player != null && player.IsInVehicle;
            Transform activeRoot = inVehicle ? player.CurrentVehicle.transform : target;

            // Gentle auto-align behind moving vehicle when user isn't dragging camera
            if (inVehicle && look.sqrMagnitude < 0.01f)
            {
                float targetYaw = activeRoot.eulerAngles.y;
                _yaw = Mathf.LerpAngle(_yaw, targetYaw, Time.deltaTime * 2.5f);
            }

            Quaternion rot = Quaternion.Euler(_pitch, _yaw, 0f);

            if (IsFirstPerson)
            {
                float targetFov = inVehicle ? 68f : 65f;
                _cam.fieldOfView = Mathf.Lerp(_cam.fieldOfView, targetFov, Time.deltaTime * 8f);
                Vector3 fpPos = inVehicle
                    ? activeRoot.position + activeRoot.TransformVector(new Vector3(0f, 1.55f, 0.35f))
                    : target.position + firstPersonOffset;
                transform.position = fpPos;
                transform.rotation = rot;
            }
            else
            {
                float targetFov = inVehicle ? 64f : 58f;
                _cam.fieldOfView = Mathf.Lerp(_cam.fieldOfView, targetFov, Time.deltaTime * 8f);

                float dist = inVehicle ? vehicleDistance : distance;
                Vector3 pivotTarget = inVehicle
                    ? activeRoot.position + Vector3.up * vehicleHeight
                    : target.position + rot * new Vector3(shoulderOffset.x, 0f, 0f) + Vector3.up * shoulderOffset.y;

                _smoothedPivot = Vector3.Lerp(_smoothedPivot, pivotTarget, 1f - Mathf.Exp(-followDamping * Time.deltaTime));

                Vector3 desiredPos = _smoothedPivot - rot * Vector3.forward * dist;
                Vector3 dir = desiredPos - _smoothedPivot;
                float len = dir.magnitude;

                if (len > 0.05f && Physics.SphereCast(_smoothedPivot, 0.25f, dir / len, out RaycastHit hit, len, collisionMask, QueryTriggerInteraction.Ignore))
                {
                    if (!hit.transform.IsChildOf(activeRoot))
                        desiredPos = _smoothedPivot + (dir / len) * Mathf.Max(0.8f, hit.distance - 0.15f);
                }

                transform.position = desiredPos;
                transform.rotation = rot;
            }
        }
    }
}
