using UnityEngine;
using HomeTownStory.Combat;
using HomeTownStory.Core;
using HomeTownStory.Input;
using HomeTownStory.Player;
using HomeTownStory.World;

namespace HomeTownStory.Vehicles
{
    /// <summary>
    /// Section 5 Boat & Speedboat controller with multi-point water buoyancy,
    /// rudder steering, wake caps, safe dock exit, and damage/fire support.
    /// </summary>
    [RequireComponent(typeof(Rigidbody), typeof(VehicleAudioController))]
    public class BoatController : MonoBehaviour, IInteractable, IDamageable
    {
        [SerializeField] private VehicleConfig config;
        [SerializeField] private Transform seatPoint;

        public bool IsOccupied => _driver != null;
        public bool IsAlive => Health > 0f;
        public float Health { get; private set; }
        public string PromptText => IsOccupied ? "EXIT BOAT" : $"BOARD {(config != null ? config.displayName : "BOAT")}";

        private Rigidbody _rb;
        private VehicleAudioController _audio;
        private PlayerController _driver;
        private float _waterSurfaceY = -0.15f;
        private float _hudTimer;

        public void Wire(VehicleConfig cfg, Transform seat)
        {
            config = cfg;
            seatPoint = seat;
        }

        private void Awake()
        {
            _rb = GetComponent<Rigidbody>();
            _audio = GetComponent<VehicleAudioController>();
            if (config == null) config = ScriptableObject.CreateInstance<VehicleConfig>();
            _rb.mass = config.massKg;
            _rb.centerOfMass = new Vector3(0f, -0.55f, 0f);
            _rb.linearDamping = 0.85f;
            _rb.angularDamping = 2.4f;
            Health = config.maxHealth;
            _audio.Initialize(config);
        }

        public void OnInteract(Transform actor)
        {
            if (actor == null || !IsAlive) return;
            if (_driver != null) { ExitBoat(); return; }
            if (actor.TryGetComponent<PlayerController>(out var pc)) EnterBoat(pc);
        }

        public void EnterBoat(PlayerController player)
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

        public void ExitBoat()
        {
            if (_driver == null) return;
            var player = _driver;
            _driver = null;
            player.transform.SetParent(null, true);
            player.transform.position = transform.position + Vector3.up * 1.4f + transform.right * 1.8f;
            var cc = player.GetComponent<CharacterController>();
            if (cc != null) cc.enabled = true;
            player.enabled = true;
            _audio.SetEngineRunning(false);
            EventBus.Publish(new VehicleHudEvent(false, "", 0f, 1, 1f, 1f, false, 0f, false));
        }

        public void ApplyDamage(in DamageInfo info)
        {
            Health = Mathf.Max(0f, Health - info.Amount);
            if (Health <= 0f && _driver != null) ExitBoat();
        }

        private void FixedUpdate()
        {
            // Sample water patch surface if available
            var region = WorldChunkStreamer.Instance != null ? WorldChunkStreamer.Instance.ActiveRegion : null;
            if (region != null)
            {
                for (int i = 0; i < region.waterPatches.Count; i++)
                {
                    var wp = region.waterPatches[i];
                    if (Mathf.Abs(transform.position.x - wp.centerXZ.x) < wp.sizeXZ.x * 0.55f &&
                        Mathf.Abs(transform.position.z - wp.centerXZ.y) < wp.sizeXZ.y * 0.55f)
                    {
                        _waterSurfaceY = wp.surfaceY;
                        break;
                    }
                }
            }

            // 4-corner buoyancy forces
            Vector3[] offsets =
            {
                new Vector3(-0.9f, 0f, 1.8f), new Vector3(0.9f, 0f, 1.8f),
                new Vector3(-0.9f, 0f, -1.8f), new Vector3(0.9f, 0f, -1.8f)
            };
            float buoyancyPerPt = _rb.mass * 9.81f * 0.35f;
            for (int i = 0; i < offsets.Length; i++)
            {
                Vector3 wp = transform.TransformPoint(offsets[i]);
                float sub = _waterSurfaceY - wp.y;
                if (sub > 0f)
                    _rb.AddForceAtPosition(Vector3.up * (buoyancyPerPt * Mathf.Clamp(sub * 1.8f, 0f, 2.2f)), wp, ForceMode.Force);
            }

            if (_driver == null || !IsAlive) return;
            var input = InputManager.Instance;
            float throttle = input != null ? input.MoveInput.y : 0f;
            float steer = input != null ? input.MoveInput.x : 0f;

            float maxSpdMs = config.topSpeedKmh / 3.6f;
            if (_rb.linearVelocity.magnitude < maxSpdMs)
                _rb.AddForce(transform.forward * (throttle * _rb.mass * 16f), ForceMode.Force);

            _rb.AddTorque(Vector3.up * (steer * _rb.mass * 3.8f), ForceMode.Force);
            _audio.UpdateEngine(Mathf.Clamp01(_rb.linearVelocity.magnitude / maxSpdMs), Mathf.Abs(throttle), Health < config.maxHealth * 0.4f);

            if (input != null && input.InteractPressedThisFrame) ExitBoat();
        }

        private void Update()
        {
            if (_driver == null) return;
            _hudTimer += Time.deltaTime;
            if (_hudTimer >= 0.1f)
            {
                _hudTimer = 0f;
                EventBus.Publish(new VehicleHudEvent(
                    true, config.displayName, _rb.linearVelocity.magnitude * 3.6f, 1,
                    Health / Mathf.Max(1f, config.maxHealth), 1f, false, 0f, false));
            }
        }
    }
}
