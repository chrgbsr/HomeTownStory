using UnityEngine;
using HomeTownStory.Combat;
using HomeTownStory.Core;
using HomeTownStory.Input;
using HomeTownStory.Player;
using HomeTownStory.World;

namespace HomeTownStory.Vehicles
{
    /// <summary>
    /// Section 5 unified Aircraft & Jetpack controller:
    /// - Helicopter: collective up/down, cyclic pitch/roll, auto-stabilize, spinning rotors
    /// - Small Plane: lift needs speed (stalls below 90 km/h per Section 5!), propeller spin
    /// - Jetpack: 60 s fuel hover/flight, gentle auto-refuel on ground
    /// </summary>
    [RequireComponent(typeof(Rigidbody), typeof(VehicleAudioController))]
    public class AircraftController : MonoBehaviour, IInteractable, IDamageable
    {
        [SerializeField] private VehicleConfig config;
        [SerializeField] private Transform seatPoint;
        [SerializeField] private Transform mainRotor;
        [SerializeField] private Transform tailRotor;
        [SerializeField] private float maxAltitudeMeters = 140f;

        public bool IsOccupied => _driver != null;
        public bool IsAlive => Health > 0f;
        public float Health { get; private set; }
        public float Fuel { get; private set; }
        public string PromptText => IsOccupied
            ? "EXIT"
            : config != null ? $"FLY {config.displayName}" : "FLY";

        private Rigidbody _rb;
        private VehicleAudioController _audio;
        private PlayerController _driver;
        private float _hudTimer;
        private float _rotorSpeed;

        public void Wire(VehicleConfig cfg, Transform seat, Transform rotor, Transform tail)
        {
            config = cfg;
            seatPoint = seat;
            mainRotor = rotor;
            tailRotor = tail;
        }

        private void Awake()
        {
            _rb = GetComponent<Rigidbody>();
            _audio = GetComponent<VehicleAudioController>();
            if (config == null) config = ScriptableObject.CreateInstance<VehicleConfig>();
            _rb.mass = config.massKg;
            _rb.linearDamping = 0.65f;
            _rb.angularDamping = 3.2f;
            _rb.collisionDetectionMode = CollisionDetectionMode.ContinuousDynamic;
            Health = config.maxHealth;
            Fuel = config.vehicleType == VehicleType.Jetpack ? 60f : 100f;
            _audio.Initialize(config);
        }

        public void OnInteract(Transform actor)
        {
            if (actor == null || !IsAlive) return;
            if (_driver != null) { ExitAircraft(); return; }
            if (actor.TryGetComponent<PlayerController>(out var pc)) EnterAircraft(pc);
        }

        public void EnterAircraft(PlayerController player)
        {
            _driver = player;
            var cc = player.GetComponent<CharacterController>();
            if (cc != null) cc.enabled = false;
            player.enabled = false;
            player.transform.SetParent(seatPoint != null ? seatPoint : transform, false);
            player.transform.localPosition = Vector3.zero;
            InputManager.Instance?.ResetAllInputs();
            _audio.PlayDoor();
            _audio.SetEngineRunning(true);
        }

        public void ExitAircraft()
        {
            if (_driver == null) return;
            var player = _driver;
            _driver = null;
            player.transform.SetParent(null, true);
            Vector3 exitPos = transform.position + transform.right * 2.4f + Vector3.up * 0.6f;
            var region = WorldChunkStreamer.Instance != null ? WorldChunkStreamer.Instance.ActiveRegion : null;
            if (region != null)
            {
                float gy = region.SampleHeight(exitPos.x, exitPos.z);
                if (exitPos.y < gy + 0.5f) exitPos.y = gy + 0.6f;
            }
            player.transform.position = exitPos;
            var cc = player.GetComponent<CharacterController>();
            if (cc != null) cc.enabled = true;
            player.enabled = true;
            _audio.SetEngineRunning(false);
            EventBus.Publish(new VehicleHudEvent(false, "", 0f, 1, 1f, 1f, false, false, 0f));
        }

        public void ApplyDamage(in DamageInfo info)
        {
            Health = Mathf.Max(0f, Health - info.Amount);
            if (Health <= 0f && _driver != null) ExitAircraft();
        }

        private void FixedUpdate()
        {
            if (!IsAlive || _driver == null)
            {
                _rotorSpeed = Mathf.Lerp(_rotorSpeed, 0f, Time.fixedDeltaTime * 1.5f);
                if (config.vehicleType == VehicleType.Jetpack && _driver == null)
                    Fuel = Mathf.Min(60f, Fuel + Time.fixedDeltaTime * 4f);
                return;
            }

            var input = InputManager.Instance;
            float fwd = input != null ? input.MoveInput.y : 0f;
            float yawTurn = input != null ? input.MoveInput.x : 0f;
            bool climb = input != null && input.SprintHeld;
            bool descend = input != null && input.CrouchHeld;
            float verticalCmd = (climb ? 1f : 0f) - (descend ? 1f : 0f);

            if (input != null && input.InteractPressedThisFrame) { ExitAircraft(); return; }

            float maxSpdMs = config.topSpeedKmh / 3.6f;
            float speedKmh = _rb.linearVelocity.magnitude * 3.6f;

            if (config.vehicleType == VehicleType.SmallPlane)
            {
                // Plane lift requires speed; stall below 90 km/h (Section 5)
                float thrust = Mathf.Clamp01(Mathf.Max(0f, fwd) + (climb ? 0.35f : 0f));
                _rb.AddForce(transform.forward * (thrust * _rb.mass * 24f), ForceMode.Force);
                float liftFactor = Mathf.Clamp01(speedKmh / 90f);
                _rb.AddForce(Vector3.up * (liftFactor * _rb.mass * 10.6f + verticalCmd * _rb.mass * 5.2f * liftFactor), ForceMode.Force);
                _rb.AddTorque(Vector3.up * (yawTurn * _rb.mass * 3.2f), ForceMode.Force);
            }
            else if (config.vehicleType == VehicleType.Jetpack)
            {
                // Jetpack: 60s fuel hover/flight
                if (Fuel > 0f && (climb || Mathf.Abs(fwd) > 0.1f))
                    Fuel = Mathf.Max(0f, Fuel - Time.fixedDeltaTime);
                float hoverForce = Fuel > 0f ? _rb.mass * (9.81f + verticalCmd * 10.5f) : 0f;
                _rb.AddForce(Vector3.up * hoverForce, ForceMode.Force);
                _rb.AddForce(transform.forward * (fwd * _rb.mass * 15f), ForceMode.Force);
                _rb.AddTorque(Vector3.up * (yawTurn * _rb.mass * 4.5f), ForceMode.Force);
            }
            else
            {
                // Helicopter: collective + cyclic + auto-stabilize
                _rb.AddForce(Vector3.up * (_rb.mass * (9.85f + verticalCmd * 11.5f)), ForceMode.Force);
                _rb.AddForce(transform.forward * (fwd * _rb.mass * 18f), ForceMode.Force);
                _rb.AddTorque(Vector3.up * (yawTurn * _rb.mass * 4.0f), ForceMode.Force);
            }

            // Clamp altitude & keep upright gently
            if (transform.position.y > maxAltitudeMeters && _rb.linearVelocity.y > 0f)
            {
                Vector3 v = _rb.linearVelocity; v.y = 0f; _rb.linearVelocity = v;
            }
            if (_rb.linearVelocity.magnitude > maxSpdMs)
                _rb.linearVelocity = _rb.linearVelocity.normalized * maxSpdMs;

            Quaternion level = Quaternion.Euler(0f, transform.eulerAngles.y, 0f);
            transform.rotation = Quaternion.Slerp(transform.rotation, level, Time.fixedDeltaTime * 2.5f);

            _rotorSpeed = Mathf.Lerp(_rotorSpeed, 1450f, Time.fixedDeltaTime * 2.5f);
            _audio.UpdateEngine(Mathf.Clamp01(speedKmh / config.topSpeedKmh), Mathf.Max(0.25f, Mathf.Abs(fwd)), Health < config.maxHealth * 0.4f);
        }

        private void Update()
        {
            if (mainRotor != null) mainRotor.Rotate(Vector3.up, _rotorSpeed * Time.deltaTime, Space.Self);
            if (tailRotor != null) tailRotor.Rotate(Vector3.right, _rotorSpeed * 1.6f * Time.deltaTime, Space.Self);

            if (_driver == null) return;
            _hudTimer += Time.deltaTime;
            if (_hudTimer >= 0.1f)
            {
                _hudTimer = 0f;
                float fuelMax = config.vehicleType == VehicleType.Jetpack ? 60f : 100f;
                EventBus.Publish(new VehicleHudEvent(
                    true, $"{config.displayName} (ALT {transform.position.y:0}m)",
                    _rb.linearVelocity.magnitude * 3.6f, 1,
                    Health / Mathf.Max(1f, config.maxHealth), Fuel / fuelMax, false, false, 0f));
            }
        }
    }
}
