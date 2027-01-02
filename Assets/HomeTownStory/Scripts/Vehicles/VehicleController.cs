using UnityEngine;
using HomeTownStory.Combat;
using HomeTownStory.Core;
using HomeTownStory.Input;
using HomeTownStory.Player;
using HomeTownStory.World;

namespace HomeTownStory.Vehicles
{
    public enum DamageZone
    {
        Front,
        Rear,
        Left,
        Right,
        Roof
    }

    public readonly struct VehicleHudEvent : IGameEvent
    {
        public readonly bool InVehicle;
        public readonly string Name;
        public readonly float SpeedKmh;
        public readonly int Gear;
        public readonly float HealthRatio;
        public readonly float FuelRatio;
        public readonly bool NeedsFlip;
        public readonly bool OnFire;
        public readonly float FireCountdown;

        public VehicleHudEvent(
            bool inVehicle, string name, float speedKmh, int gear,
            float healthRatio, float fuelRatio, bool needsFlip,
            bool onFire, float fireCountdown)
        {
            InVehicle = inVehicle;
            Name = name;
            SpeedKmh = speedKmh;
            Gear = gear;
            HealthRatio = healthRatio;
            FuelRatio = fuelRatio;
            NeedsFlip = needsFlip;
            OnFire = onFire;
            FireCountdown = fireCountdown;
        }
    }

    [RequireComponent(typeof(Rigidbody))]
    [RequireComponent(typeof(VehicleAudioController))]
    public class VehicleController : MonoBehaviour, IInteractable, IDamageable
    {
        [Header("Config & Wheels")]
        [SerializeField] private VehicleConfig config;
        [SerializeField] private WheelCollider[] frontWheels;
        [SerializeField] private WheelCollider[] rearWheels;
        [SerializeField] private Transform[] frontWheelMeshes;
        [SerializeField] private Transform[] rearWheelMeshes;

        [Header("Lights & FX")]
        [SerializeField] private Light[] headlights;
        [SerializeField] private Light[] brakeLights;
        [SerializeField] private ParticleSystem smokeFx;
        [SerializeField] private ParticleSystem fireFx;
        [SerializeField] private ParticleSystem explosionFx;
        [SerializeField] private Transform seatPoint;

        public VehicleConfig Config => config;
        public bool IsOccupied => _driver != null;
        public float CurrentSpeedKmh => _rb != null ? _rb.linearVelocity.magnitude * 3.6f : 0f;
        public float Health { get; private set; }
        public float Fuel { get; private set; }
        public bool IsWrecked { get; private set; }
        public bool IsAlive => !IsWrecked;

        public void ApplyDamage(in DamageInfo info)
        {
            if (IsWrecked) return;
            ApplyDamage(info.Amount);
        }
        public bool NeedsFlip => _upsideDownTimer >= (config != null ? config.upsideDownFlipDelay : 3f);

        public string PromptText => IsWrecked
            ? "WRECKED"
            : (config != null && config.isTwoWheeler ? "RIDE BIKE" : "DRIVE CAR");

        private Rigidbody _rb;
        private VehicleAudioController _audio;
        private PlayerController _driver;
        private ThirdPersonCamera _driverCam;
        private bool _lightsOn;
        private float _upsideDownTimer;
        private float _fireCountdown;
        private bool _onFire;
        private bool _frontLeftTyreBurst;
        private bool _frontRightTyreBurst;
        private float _lastCrashTime;
        private float _hudTimer;
        private Vector3 _spawnPos;
        private Quaternion _spawnRot;
        private readonly float[] _zoneDamage = new float[5];
        private readonly Collider[] _exitOverlap = new Collider[8];

        private void Awake()
        {
            _rb = GetComponent<Rigidbody>();
            _audio = GetComponent<VehicleAudioController>();
            if (config == null) config = ScriptableObject.CreateInstance<VehicleConfig>();

            _rb.mass = config.massKg;
            _rb.centerOfMass = config.centerOfMassOffset;
            _rb.collisionDetectionMode = CollisionDetectionMode.ContinuousDynamic;
            _rb.maxAngularVelocity = config.maxAngularVelocity;
            _spawnPos = transform.position;
            _spawnRot = transform.rotation;

            Health = config.maxHealth;
            Fuel = config.maxFuel;

            ApplySuspensionToWheels(frontWheels);
            ApplySuspensionToWheels(rearWheels);
            _audio.Initialize(config);
            SetLights(false);
        }

        public void Wire(
            VehicleConfig cfg,
            WheelCollider[] front, WheelCollider[] rear,
            Transform[] fMeshes, Transform[] rMeshes,
            Light[] heads, Light[] brakes,
            ParticleSystem smoke, ParticleSystem fire, ParticleSystem boom,
            Transform seat)
        {
            config = cfg;
            frontWheels = front; rearWheels = rear;
            frontWheelMeshes = fMeshes; rearWheelMeshes = rMeshes;
            headlights = heads; brakeLights = brakes;
            smokeFx = smoke; fireFx = fire; explosionFx = boom;
            seatPoint = seat;
        }

        private void ApplySuspensionToWheels(WheelCollider[] wheels)
        {
            if (wheels == null) return;
            foreach (var w in wheels)
            {
                if (w == null) continue;
                w.suspensionDistance = config.suspensionDistance;
                var sp = w.suspensionSpring;
                sp.spring = config.springStrength;
                sp.damper = config.damperStrength;
                sp.targetPosition = 0.5f;
                w.suspensionSpring = sp;
            }
        }

        public void OnInteract(Transform actor)
        {
            if (IsWrecked || _driver != null || actor == null) return;
            if (!actor.TryGetComponent<PlayerController>(out var player)) return;
            EnterVehicle(player);
        }

        public void EnterVehicle(PlayerController player)
        {
            if (player == null || IsWrecked) return;
            _driver = player;
            _driverCam = Camera.main != null ? Camera.main.GetComponent<ThirdPersonCamera>() : null;

            var cc = player.GetComponent<CharacterController>();
            if (cc != null) cc.enabled = false;
            player.enabled = false;
            player.transform.SetParent(seatPoint != null ? seatPoint : transform, false);
            player.transform.localPosition = Vector3.zero;
            player.transform.localRotation = Quaternion.identity;
            player.gameObject.SetActive(config.isTwoWheeler);

            InputManager.Instance?.ResetAllInputs();
            _audio.PlayDoor();
            _audio.SetEngineRunning(true);

            if (_driverCam != null) _driverCam.SetVehicleTarget(this);
            PublishHud(true);
        }

        public void ExitVehicle(bool forceEject = false)
        {
            if (_driver == null) return;
            var player = _driver;
            _driver = null;

            float speedKmh = CurrentSpeedKmh;
            Vector3 exitPos = FindSafeExitPosition();

            player.transform.SetParent(null, true);
            player.gameObject.SetActive(true);
            player.transform.position = exitPos;
            player.transform.rotation = Quaternion.Euler(0f, transform.eulerAngles.y, 0f);
            var cc = player.GetComponent<CharacterController>();
            if (cc != null) cc.enabled = true;
            player.enabled = true;

            if (forceEject || speedKmh > 45f)
                player.ApplyDamage(Mathf.Min(35f, (speedKmh - 30f) * 0.45f));

            ApplyBrakesAndZeroMotor();
            _audio.PlayDoor();
            _audio.SetEngineRunning(false);
            InputManager.Instance?.ResetAllInputs();

            if (_driverCam != null) _driverCam.SetVehicleTarget(null);
            PublishHud(false);
        }

        public void ToggleLights() => SetLights(!_lightsOn);
        public void Honk()
        {
            _audio.PlayHorn();
            EventBus.Publish(new NoiseEvent(transform.position, 22f, "horn"));
        }

        public void TryFlipUpright()
        {
            if (!NeedsFlip || IsWrecked) return;
            _upsideDownTimer = 0f;
            _rb.linearVelocity = Vector3.zero;
            _rb.angularVelocity = Vector3.zero;
            transform.position += Vector3.up * 1.1f;
            transform.rotation = Quaternion.Euler(0f, transform.eulerAngles.y, 0f);
        }

        private void SetLights(bool on)
        {
            _lightsOn = on;
            if (headlights != null)
                foreach (var l in headlights) if (l != null) l.enabled = on;
        }

        private Vector3 FindSafeExitPosition()
        {
            Vector3[] offsets =
            {
                -transform.right * 2.1f,
                transform.right * 2.1f,
                -transform.forward * 2.9f,
                transform.forward * 2.9f,
                Vector3.up * 2.4f
            };
            foreach (var off in offsets)
            {
                Vector3 candidate = transform.position + off;
                candidate.y = Mathf.Max(transform.position.y, 0.25f);
                int hits = Physics.OverlapCapsuleNonAlloc(
                    candidate + Vector3.up * 0.4f,
                    candidate + Vector3.up * 1.5f,
                    0.38f, _exitOverlap, ~0, QueryTriggerInteraction.Ignore);

                bool blocked = false;
                for (int i = 0; i < hits; i++)
                {
                    if (_exitOverlap[i] != null && !_exitOverlap[i].transform.IsChildOf(transform))
                    {
                        blocked = true;
                        break;
                    }
                }
                if (!blocked) return candidate;
            }
            return transform.position + Vector3.up * 2.5f;
        }

        private void FixedUpdate()
        {
            // Clamp runaway physics velocities cleanly
            if (_rb.linearVelocity.magnitude > config.maxLinearVelocityMs)
                _rb.linearVelocity = _rb.linearVelocity.normalized * config.maxLinearVelocityMs;
            if (_rb.position.y < -15f || float.IsNaN(_rb.position.y))
            {
                _rb.position = _spawnPos + Vector3.up * 0.5f;
                _rb.rotation = _spawnRot;
                _rb.linearVelocity = Vector3.zero;
                _rb.angularVelocity = Vector3.zero;
            }

            if (IsWrecked)
            {
                ApplyBrakesAndZeroMotor();
                return;
            }

            bool upsideDown = Vector3.Dot(transform.up, Vector3.up) < 0.35f;
            if (upsideDown) _upsideDownTimer += Time.fixedDeltaTime;
            else _upsideDownTimer = 0f;

            float throttle = 0f;
            float brakeInput = 0f;
            float steerInput = 0f;
            bool handbrake = false;

            if (_driver != null && InputManager.Instance != null)
            {
                var input = InputManager.Instance;
                throttle = input.MoveInput.y;
                steerInput = input.MoveInput.x;
                handbrake = input.SprintHeld || input.JumpPressedThisFrame;
                if (input.InteractPressedThisFrame) { ExitVehicle(false); return; }
                if (throttle < -0.1f && Vector3.Dot(_rb.linearVelocity, transform.forward) > 1.5f)
                {
                    brakeInput = Mathf.Abs(throttle);
                    throttle = 0f;
                }
            }

            float speedKmh = CurrentSpeedKmh;
            float speedRatio = Mathf.Clamp01(speedKmh / Mathf.Max(1f, config.topSpeedKmh));
            float healthRatio = Health / config.maxHealth;

            // Surface grip multiplier per wheel
            float avgGrip = ComputeSurfaceGripAndApplyFriction();

            // Speed-sensitive steering + burst tyre pull
            float maxSteer = Mathf.Lerp(config.maxSteerAngle, config.minSteerAngleAtTopSpeed, speedRatio);
            float tyrePull = (_frontLeftTyreBurst ? -config.burstTyrePullSteer : 0f) + (_frontRightTyreBurst ? config.burstTyrePullSteer : 0f);
            float steerAngle = steerInput * maxSteer + tyrePull;

            if (frontWheels != null)
                foreach (var w in frontWheels) if (w != null) w.steerAngle = steerAngle;

            // Fuel & damage power loss (<40% HP)
            bool hasFuel = Fuel > 0.05f;
            float powerFactor = healthRatio < config.smokeThresholdRatio ? 0.65f : 1.0f;
            float torqueMult = config.torqueCurve.Evaluate(speedRatio) * avgGrip * powerFactor;
            float motor = (hasFuel && !handbrake) ? throttle * config.motorTorque * torqueMult : 0f;

            // Cap top forward/reverse speed smoothly
            float fwdSpeedKmh = Vector3.Dot(_rb.linearVelocity, transform.forward) * 3.6f;
            if ((throttle > 0f && fwdSpeedKmh > config.topSpeedKmh) || (throttle < 0f && fwdSpeedKmh < -config.reverseTopSpeedKmh))
                motor = 0f;

            float brake = handbrake ? config.handbrakeTorque : brakeInput * config.brakeTorque;
            if (rearWheels != null)
            {
                foreach (var w in rearWheels)
                {
                    if (w == null) continue;
                    w.motorTorque = motor;
                    w.brakeTorque = brake;
                }
            }
            if (frontWheels != null)
            {
                foreach (var w in frontWheels)
                {
                    if (w == null) continue;
                    w.brakeTorque = brake * 0.7f;
                }
            }

            if (brakeLights != null)
                foreach (var bl in brakeLights) if (bl != null) bl.enabled = brake > 50f;

            if (hasFuel && _driver != null)
                Fuel = Mathf.Max(0f, Fuel - _rb.linearVelocity.magnitude * Time.fixedDeltaTime * config.fuelBurnPerMeter);

            // Downforce & Anti-Roll Bar / Bike Balance Assist
            _rb.AddForce(-transform.up * (_rb.linearVelocity.sqrMagnitude * config.downforceCoefficient));
            if (config.isTwoWheeler) ApplyBikeBalance(steerInput, speedRatio);
            else ApplyAntiRollBar(frontWheels);

            _audio.UpdateEngine(speedRatio, Mathf.Abs(throttle), healthRatio < config.smokeThresholdRatio);
        }

        private float ComputeSurfaceGripAndApplyFriction()
        {
            float sum = 0f;
            int count = 0;
            ApplyGripToGroup(frontWheels, ref sum, ref count);
            ApplyGripToGroup(rearWheels, ref sum, ref count);
            return count > 0 ? sum / count : 1f;
        }

        private void ApplyGripToGroup(WheelCollider[] wheels, ref float sum, ref int count)
        {
            if (wheels == null) return;
            foreach (var w in wheels)
            {
                if (w == null) continue;
                float grip = config.asphaltGrip;
                if (w.GetGroundHit(out WheelHit hit) && hit.collider != null)
                {
                    if (hit.collider.TryGetComponent<SurfaceTag>(out var tag))
                        grip = config.GetSurfaceGrip(tag.SurfaceType);
                }
                grip *= HomeTownStory.World.WeatherManager.GlobalTyreGripMultiplier;
                var f = w.forwardFriction; f.stiffness = grip; w.forwardFriction = f;
                var s = w.sidewaysFriction; s.stiffness = grip * 1.15f; w.sidewaysFriction = s;
                sum += grip; count++;
            }
        }

        private void ApplyAntiRollBar(WheelCollider[] axle)
        {
            if (axle == null || axle.Length < 2 || axle[0] == null || axle[1] == null) return;
            float travelL = 1f, travelR = 1f;
            bool gL = axle[0].GetGroundHit(out WheelHit hitL);
            if (gL) travelL = (-axle[0].transform.InverseTransformPoint(hitL.point).y - axle[0].radius) / axle[0].suspensionDistance;
            bool gR = axle[1].GetGroundHit(out WheelHit hitR);
            if (gR) travelR = (-axle[1].transform.InverseTransformPoint(hitR.point).y - axle[1].radius) / axle[1].suspensionDistance;

            float force = (travelL - travelR) * config.antiRollStiffness;
            if (gL) _rb.AddForceAtPosition(axle[0].transform.up * -force, axle[0].transform.position);
            if (gR) _rb.AddForceAtPosition(axle[1].transform.up * force, axle[1].transform.position);
        }

        private void ApplyBikeBalance(float steerInput, float speedRatio)
        {
            float targetLeanZ = -steerInput * config.bikeMaxLeanDegrees * speedRatio;
            Quaternion targetTilt = Quaternion.Euler(transform.eulerAngles.x, transform.eulerAngles.y, targetLeanZ);
            Quaternion delta = targetTilt * Quaternion.Inverse(transform.rotation);
            delta.ToAngleAxis(out float angle, out Vector3 axis);
            if (angle > 180f) angle -= 360f;
            if (Mathf.Abs(angle) > 0.2f)
            {
                Vector3 torque = axis.normalized * (angle * Mathf.Deg2Rad * config.bikeUprightStrength) - _rb.angularVelocity * config.bikeUprightDamping;
                _rb.AddTorque(torque * _rb.mass, ForceMode.Force);
            }
        }

        private void Update()
        {
            SyncWheelVisuals(frontWheels, frontWheelMeshes);
            SyncWheelVisuals(rearWheels, rearWheelMeshes);

            if (_onFire && !IsWrecked)
            {
                _fireCountdown -= Time.deltaTime;
                if (_fireCountdown <= 0f) Explode();
            }

            if (_driver != null)
            {
                _hudTimer += Time.deltaTime;
                if (_hudTimer >= 0.08f)
                {
                    _hudTimer = 0f;
                    PublishHud(true);
                }
            }
        }

        private void SyncWheelVisuals(WheelCollider[] cols, Transform[] meshes)
        {
            if (cols == null || meshes == null) return;
            int n = Mathf.Min(cols.Length, meshes.Length);
            for (int i = 0; i < n; i++)
            {
                if (cols[i] == null || meshes[i] == null) continue;
                cols[i].GetWorldPose(out Vector3 pos, out Quaternion rot);
                meshes[i].SetPositionAndRotation(pos, rot);
            }
        }

        private void OnCollisionEnter(Collision collision)
        {
            if (IsWrecked || Time.time - _lastCrashTime < 0.25f) return;
            float relKmh = collision.relativeVelocity.magnitude * 3.6f;
            float dmg = Mathf.Max(0f, (relKmh - config.minImpactSpeedKmh) * config.impactMassFactor);
            if (dmg <= 0.1f) return;

            _lastCrashTime = Time.time;
            _audio.PlayImpact(Mathf.Clamp01(relKmh / 110f));

            Vector3 localPt = transform.InverseTransformPoint(collision.GetContact(0).point);
            DamageZone zone = ClassifyZone(localPt);
            _zoneDamage[(int)zone] += dmg;

            if (zone == DamageZone.Front && relKmh > 65f)
            {
                if (localPt.x < 0f) _frontLeftTyreBurst = true;
                else _frontRightTyreBurst = true;
            }

            ApplyDamage(dmg);
        }

        private DamageZone ClassifyZone(Vector3 localPt)
        {
            if (localPt.y > 1.15f) return DamageZone.Roof;
            if (Mathf.Abs(localPt.z) >= Mathf.Abs(localPt.x))
                return localPt.z >= 0f ? DamageZone.Front : DamageZone.Rear;
            return localPt.x < 0f ? DamageZone.Left : DamageZone.Right;
        }

        public void ApplyDamage(float dmg)
        {
            if (IsWrecked || dmg <= 0f) return;
            Health = Mathf.Max(0f, Health - dmg);
            float ratio = Health / config.maxHealth;

            if (ratio <= config.smokeThresholdRatio && smokeFx != null && !smokeFx.isPlaying)
                smokeFx.Play();

            if (ratio <= config.fireThresholdRatio && !_onFire)
            {
                _onFire = true;
                _fireCountdown = config.fireExplosionDelaySeconds;
                if (fireFx != null && !fireFx.isPlaying) fireFx.Play();
            }

            if (Health <= 0f) Explode();
        }

        private void Explode()
        {
            if (IsWrecked) return;
            IsWrecked = true;
            _onFire = false;
            _audio.PlayExplosion();
            if (fireFx != null) fireFx.Stop();
            if (explosionFx != null) explosionFx.Play();

            if (_driver != null)
            {
                var p = _driver;
                ExitVehicle(true);
                p.ApplyDamage(config.explosionPlayerDamage);
            }

            _rb.AddForce(Vector3.up * config.explosionForce, ForceMode.Impulse);
            ApplyBrakesAndZeroMotor();
        }

        private void ApplyBrakesAndZeroMotor()
        {
            if (frontWheels != null) foreach (var w in frontWheels) if (w != null) { w.motorTorque = 0f; w.brakeTorque = 3000f; }
            if (rearWheels != null) foreach (var w in rearWheels) if (w != null) { w.motorTorque = 0f; w.brakeTorque = 3000f; }
        }

        private int ComputeGear(float kmh)
        {
            if (config.gearTopSpeedKmh == null || config.gearTopSpeedKmh.Length == 0) return 1;
            for (int i = 0; i < config.gearTopSpeedKmh.Length; i++)
                if (kmh <= config.gearTopSpeedKmh[i]) return i + 1;
            return config.gearTopSpeedKmh.Length;
        }

        private void PublishHud(bool inVeh)
        {
            float kmh = CurrentSpeedKmh;
            EventBus.Publish(new VehicleHudEvent(
                inVeh,
                config != null ? config.displayName : name,
                kmh,
                ComputeGear(kmh),
                Health / Mathf.Max(1f, config.maxHealth),
                Fuel / Mathf.Max(1f, config.maxFuel),
                NeedsFlip,
                _onFire,
                Mathf.Max(0f, _fireCountdown)));
        }
    }
}
