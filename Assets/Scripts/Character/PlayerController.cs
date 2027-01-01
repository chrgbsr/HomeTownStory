using HomeTownStory.Core;
using HomeTownStory.InputSystemBridge;
using HomeTownStory.Vehicles;
using UnityEngine;

namespace HomeTownStory.Character
{
    /// <summary>
    /// Realistic-yet-fun CharacterController movement (walk, run, jump with coyote time
    /// and jump buffer), health/armour/stamina, swim/climb hooks, and procedural gait motion.
    /// </summary>
    [RequireComponent(typeof(CharacterController))]
    public class PlayerController : MonoBehaviour
    {
        [Header("Movement")]
        public float walkSpeed = 5.5f;
        public float runSpeed = 9.5f;
        public float jumpHeight = 1.65f;
        public float gravity = -22f;
        public float turnSpeed = 12f;

        [Header("Stats")]
        public float maxHealth = 100f;
        public float maxArmour = 100f;
        public float maxStamina = 100f;
        public float health = 100f;
        public float armour = 25f;
        public float stamina = 100f;

        [Header("Procedural Motion")]
        public float stepFrequency = 2.6f;
        public float bobAmplitude = 0.08f;
        public float limbSwingAngle = 36f;

        public bool IsInVehicle => CurrentVehicle != null;
        public VehicleBase CurrentVehicle { get; private set; }
        public VehicleBase NearbyVehicle { get; private set; }
        public bool IsSwimming { get; private set; }
        public bool IsClimbing { get; private set; }
        public bool GodMode { get; set; }
        public bool HasJetpack { get; set; }
        public bool JetpackActive { get; private set; }
        public bool IsGrounded => _controller != null && _controller.isGrounded;

        public VoxelCharacterBuilder CharacterVisual { get; private set; }

        private CharacterController _controller;
        private Transform _cameraTransform;
        private Vector3 _velocity;
        private float _coyoteTimer;
        private float _jumpBufferTimer;
        private float _gaitPhase;
        private float _gaitBlend;
        private float _squashTimer;
        private bool _wasGrounded = true;
        private float _idleTime;
        private float _stepSfxTimer;
        private float _stunTimer;
        private Vector3 _ejectVelocity;

        private void Awake()
        {
            _controller = GetComponent<CharacterController>();
            _controller.height = 1.85f;
            _controller.radius = 0.36f;
            _controller.center = new Vector3(0f, 0.925f, 0f);
            _controller.slopeLimit = 50f;
            _controller.stepOffset = 0.4f;

            // Per craft-game-floors: keep a kinematic Rigidbody + trigger collider on root
            // so pickups and zone triggers fire even while driving or paused.
            var rb = gameObject.GetComponent<Rigidbody>();
            if (rb == null) rb = gameObject.AddComponent<Rigidbody>();
            rb.isKinematic = true;
            rb.useGravity = false;

            var trigger = gameObject.GetComponent<SphereCollider>();
            if (trigger == null) trigger = gameObject.AddComponent<SphereCollider>();
            trigger.isTrigger = true;
            trigger.radius = 1.1f;
            trigger.center = new Vector3(0f, 0.9f, 0f);

            CharacterVisual = GetComponent<VoxelCharacterBuilder>();
            if (CharacterVisual == null)
                CharacterVisual = gameObject.AddComponent<VoxelCharacterBuilder>();

            health = SaveManager.Data.health > 0f ? SaveManager.Data.health : maxHealth;
            armour = SaveManager.Data.armour;
            stamina = SaveManager.Data.stamina > 0f ? SaveManager.Data.stamina : maxStamina;
        }

        public void SetCameraTransform(Transform cam)
        {
            _cameraTransform = cam;
        }

        public void ApplyCustomization(CharacterCustomizationData data)
        {
            CharacterVisual.Build(data);
        }

        public void Teleport(Vector3 pos, float yaw)
        {
            bool prev = _controller.enabled;
            _controller.enabled = false;
            transform.position = pos;
            transform.rotation = Quaternion.Euler(0f, yaw, 0f);
            _velocity = Vector3.zero;
            _controller.enabled = prev;
        }

        private void Update()
        {
            UpdateNearbyVehicle();

            // Knocked-off-vehicle tumble/recovery state
            if (_stunTimer > 0f)
            {
                _stunTimer -= Time.deltaTime;
                _ejectVelocity.y += gravity * Time.deltaTime;
                _controller.Move(_ejectVelocity * Time.deltaTime);
                if (_controller.isGrounded)
                {
                    _ejectVelocity.x *= 0.85f;
                    _ejectVelocity.z *= 0.85f;
                }
                if (CharacterVisual?.VisualRoot != null)
                    CharacterVisual.VisualRoot.localRotation = Quaternion.Euler(82f, 0f, 0f);
                if (_stunTimer <= 0f && CharacterVisual?.VisualRoot != null)
                    CharacterVisual.VisualRoot.localRotation = Quaternion.identity;
                return;
            }

            if (IsInVehicle)
            {
                if (TouchControlsUI.ConsumeEnterExitPressed())
                    ExitVehicle();
                return;
            }

            AudioManager.Instance?.UpdateEngine(false, false, 0f);

            if (TouchControlsUI.ConsumeEnterExitPressed() && NearbyVehicle != null)
            {
                EnterVehicle(NearbyVehicle);
                return;
            }

            HandleMovement();
            UpdateProceduralMotion();
        }

        private void HandleMovement()
        {
            Vector2 moveInput = TouchControlsUI.MoveInput;
            bool sprinting = TouchControlsUI.IsSprinting && moveInput.sqrMagnitude > 0.1f && stamina > 5f;
            float speed = sprinting ? runSpeed : walkSpeed;

            if (IsSwimming) speed *= 0.65f;

            // Stamina drain / regen
            if (sprinting)
                stamina = Mathf.Max(0f, stamina - 20f * Time.deltaTime);
            else
                stamina = Mathf.Min(maxStamina, stamina + 14f * Time.deltaTime);

            Vector3 camFwd = _cameraTransform != null ? _cameraTransform.forward : Vector3.forward;
            Vector3 camRight = _cameraTransform != null ? _cameraTransform.right : Vector3.right;
            camFwd.y = 0f; camRight.y = 0f;
            camFwd.Normalize(); camRight.Normalize();

            Vector3 moveDir = (camFwd * moveInput.y + camRight * moveInput.x);
            if (moveDir.sqrMagnitude > 1f) moveDir.Normalize();

            // Coyote time & jump buffer
            if (_controller.isGrounded)
            {
                _coyoteTimer = 0.14f;
                if (_velocity.y < 0f) _velocity.y = -2f;
                if (!_wasGrounded)
                {
                    _squashTimer = 0.12f;
                    AudioManager.Instance?.PlayLand();
                }
            }
            else
            {
                _coyoteTimer -= Time.deltaTime;
            }

            if (TouchControlsUI.ConsumeJumpPressed())
                _jumpBufferTimer = 0.14f;
            else
                _jumpBufferTimer -= Time.deltaTime;

            if (HasJetpack && TouchControlsUI.IsJumpingHeld)
            {
                JetpackActive = true;
                _velocity.y = 9.5f;
                if (Random.value < 0.2f) HomeTownStory.Systems.WeaponSystem.SpawnComicBurst(transform.position, Palette.AccentMarigold, 1);
            }
            else if (IsClimbing)
            {
                JetpackActive = false;
                _velocity.y = moveInput.y * 4.5f;
            }
            else if (IsSwimming)
            {
                JetpackActive = false;
                _velocity.y = TouchControlsUI.IsJumpingHeld ? 3.5f : -0.6f;
            }
            else
            {
                JetpackActive = false;
                if (_jumpBufferTimer > 0f && _coyoteTimer > 0f)
                {
                    _velocity.y = Mathf.Sqrt(jumpHeight * -2f * gravity);
                    _jumpBufferTimer = 0f;
                    _coyoteTimer = 0f;
                    AudioManager.Instance?.PlayJump();
                }
                _velocity.y += gravity * Time.deltaTime;
            }

            // Footstep SFX cadence
            if (_controller.isGrounded && moveDir.sqrMagnitude > 0.08f)
            {
                _stepSfxTimer -= Time.deltaTime;
                if (_stepSfxTimer <= 0f)
                {
                    AudioManager.Instance?.PlayFootstep();
                    _stepSfxTimer = sprinting ? 0.28f : 0.42f;
                }
            }

            Vector3 horizontal = moveDir * speed;
            _controller.Move((horizontal + Vector3.up * _velocity.y) * Time.deltaTime);

            // Rotate smoothly toward move direction in 3rd person
            if (moveDir.sqrMagnitude > 0.02f && !DualViewCameraRigIsFirstPerson())
            {
                Quaternion targetRot = Quaternion.LookRotation(moveDir, Vector3.up);
                transform.rotation = Quaternion.Slerp(transform.rotation, targetRot, turnSpeed * Time.deltaTime);
            }
            else if (DualViewCameraRigIsFirstPerson() && _cameraTransform != null)
            {
                Vector3 fwd = _cameraTransform.forward; fwd.y = 0f;
                if (fwd.sqrMagnitude > 0.01f)
                    transform.rotation = Quaternion.LookRotation(fwd);
            }

            _wasGrounded = _controller.isGrounded;
        }

        private bool DualViewCameraRigIsFirstPerson()
        {
            var rig = FindFirstObjectByType<CameraRig.DualViewCameraRig>();
            return rig != null && rig.IsFirstPerson;
        }

        private void UpdateProceduralMotion()
        {
            if (CharacterVisual == null || CharacterVisual.VisualRoot == null) return;

            float horizSpeed = new Vector3(_controller.velocity.x, 0f, _controller.velocity.z).magnitude;
            float speedN = Mathf.Clamp01(horizSpeed / runSpeed);
            _gaitBlend = Mathf.MoveTowards(_gaitBlend, speedN, Time.deltaTime * 4.5f);
            _idleTime += Time.deltaTime;

            if (speedN > 0.05f && _controller.isGrounded)
                _gaitPhase += Time.deltaTime * stepFrequency * Mathf.Lerp(0.7f, 1.3f, speedN) * Mathf.PI * 2f;

            float sin = Mathf.Sin(_gaitPhase);
            float swing = sin * limbSwingAngle * _gaitBlend;
            float bob = Mathf.Abs(sin) * bobAmplitude * _gaitBlend;
            float idleBreathe = Mathf.Sin(_idleTime * 2.1f) * 0.018f * (1f - _gaitBlend);

            if (CharacterVisual.TorsoPivot != null)
            {
                CharacterVisual.TorsoPivot.localPosition = new Vector3(0f, 0.72f + bob + idleBreathe, 0f);
                CharacterVisual.TorsoPivot.localRotation = Quaternion.Euler(speedN * 7f, 0f, sin * 2.5f * _gaitBlend);
            }

            if (CharacterVisual.LeftLegPivot != null)
                CharacterVisual.LeftLegPivot.localRotation = Quaternion.Euler(swing, 0f, 0f);
            if (CharacterVisual.RightLegPivot != null)
                CharacterVisual.RightLegPivot.localRotation = Quaternion.Euler(-swing, 0f, 0f);
            if (CharacterVisual.LeftArmPivot != null)
                CharacterVisual.LeftArmPivot.localRotation = Quaternion.Euler(-swing * 0.85f, 0f, 4f);
            if (CharacterVisual.RightArmPivot != null)
                CharacterVisual.RightArmPivot.localRotation = Quaternion.Euler(swing * 0.85f, 0f, -4f);

            // Squash & stretch on landing / jumping
            if (_squashTimer > 0f)
            {
                _squashTimer -= Time.deltaTime;
                CharacterVisual.VisualRoot.localScale = Vector3.Lerp(
                    CharacterVisual.VisualRoot.localScale,
                    new Vector3(1.1f, 0.86f, 1.1f) * SaveManager.Data.character.bodyScale,
                    Time.deltaTime * 18f);
            }
            else if (!_controller.isGrounded && _velocity.y > 0.5f)
            {
                CharacterVisual.VisualRoot.localScale = Vector3.Lerp(
                    CharacterVisual.VisualRoot.localScale,
                    new Vector3(0.94f, 1.09f, 0.94f) * SaveManager.Data.character.bodyScale,
                    Time.deltaTime * 12f);
            }
            else
            {
                CharacterVisual.VisualRoot.localScale = Vector3.Lerp(
                    CharacterVisual.VisualRoot.localScale,
                    Vector3.one * SaveManager.Data.character.bodyScale,
                    Time.deltaTime * 12f);
            }
        }

        private void UpdateNearbyVehicle()
        {
            if (IsInVehicle)
            {
                NearbyVehicle = CurrentVehicle;
                return;
            }

            VehicleBase closest = null;
            float bestDist = 4.2f;
            var all = FindObjectsByType<VehicleBase>(FindObjectsSortMode.None);
            foreach (var v in all)
            {
                float d = Vector3.Distance(transform.position, v.transform.position);
                if (d < bestDist)
                {
                    bestDist = d;
                    closest = v;
                }
            }
            NearbyVehicle = closest;
        }

        public void EnterVehicle(VehicleBase vehicle)
        {
            if (vehicle == null) return;
            CurrentVehicle = vehicle;
            _controller.enabled = false;
            transform.SetParent(vehicle.SeatMount != null ? vehicle.SeatMount : vehicle.transform, false);
            transform.localPosition = Vector3.zero;
            transform.localRotation = Quaternion.identity;

            // Hide player mesh inside enclosed car cabin; straddle nicely on bike saddle!
            if (CharacterVisual != null && CharacterVisual.VisualRoot != null)
            {
                if (vehicle.hidesDriverInsideCabin)
                {
                    CharacterVisual.VisualRoot.gameObject.SetActive(false);
                }
                else
                {
                    CharacterVisual.VisualRoot.gameObject.SetActive(true);
                    CharacterVisual.VisualRoot.localRotation = Quaternion.Euler(14f, 0f, 0f);
                    if (CharacterVisual.LeftLegPivot != null) CharacterVisual.LeftLegPivot.localRotation = Quaternion.Euler(-48f, -18f, 18f);
                    if (CharacterVisual.RightLegPivot != null) CharacterVisual.RightLegPivot.localRotation = Quaternion.Euler(-48f, 18f, -18f);
                    if (CharacterVisual.LeftArmPivot != null) CharacterVisual.LeftArmPivot.localRotation = Quaternion.Euler(-58f, 0f, 8f);
                    if (CharacterVisual.RightArmPivot != null) CharacterVisual.RightArmPivot.localRotation = Quaternion.Euler(-58f, 0f, -8f);
                    if (CharacterVisual.TorsoPivot != null) CharacterVisual.TorsoPivot.localRotation = Quaternion.Euler(12f, 0f, 0f);
                }
            }
            vehicle.SetDriver(this);
        }

        public void ExitVehicle()
        {
            if (CurrentVehicle == null) return;
            var v = CurrentVehicle;
            v.SetDriver(null);
            transform.SetParent(null, true);
            if (CharacterVisual != null && CharacterVisual.VisualRoot != null)
            {
                CharacterVisual.VisualRoot.gameObject.SetActive(true);
                CharacterVisual.VisualRoot.localRotation = Quaternion.identity;
            }
            Vector3 exitPos = v.transform.position - v.transform.right * 2.2f + Vector3.up * 0.6f;
            CurrentVehicle = null;
            Teleport(exitPos, v.transform.eulerAngles.y);
            _controller.enabled = true;
            AudioManager.Instance?.UpdateEngine(false, false, 0f);
        }

        public void KnockOffVehicle(Vector3 launchVelocity, float damage)
        {
            if (CurrentVehicle != null)
            {
                var v = CurrentVehicle;
                v.SetDriver(null);
                transform.SetParent(null, true);
                CurrentVehicle = null;
            }
            if (CharacterVisual != null && CharacterVisual.VisualRoot != null)
            {
                CharacterVisual.VisualRoot.gameObject.SetActive(true);
                CharacterVisual.VisualRoot.localRotation = Quaternion.Euler(82f, 0f, 0f);
            }
            _controller.enabled = true;
            _ejectVelocity = launchVelocity;
            _stunTimer = 1.45f;
            AudioManager.Instance?.UpdateEngine(false, false, 0f);

            // Absorb damage with armour first
            float rem = damage;
            if (armour > 0f)
            {
                float absorbed = Mathf.Min(armour, rem * 0.6f);
                armour = Mathf.Max(0f, armour - absorbed);
                rem -= absorbed;
            }
            health = Mathf.Max(5f, health - rem);
        }

        private void OnTriggerEnter(Collider other)
        {
            if (other.name.StartsWith("Water_"))
                IsSwimming = true;
        }

        private void OnTriggerExit(Collider other)
        {
            if (other.name.StartsWith("Water_"))
                IsSwimming = false;
        }

        public void ApplyDamage(float dmg)
        {
            if (GodMode) return;
            float rem = dmg;
            if (armour > 0f)
            {
                float abs = Mathf.Min(armour, rem * 0.6f);
                armour = Mathf.Max(0f, armour - abs);
                rem -= abs;
            }
            health = Mathf.Max(0f, health - rem);
            if (health <= 0f)
            {
                // Respawn safely at town spawn (Hospital fee ₹50)
                health = maxHealth;
                SaveManager.Data.money = Mathf.Max(0, SaveManager.Data.money - 50);
                Teleport(new Vector3(0f, 1.5f, -14f), 0f);
                HomeTownStory.Systems.WantedSystem.Instance?.ClearWanted();
            }
        }

        public void PersistStats()
        {
            SaveManager.Data.health = health;
            SaveManager.Data.armour = armour;
            SaveManager.Data.stamina = stamina;
            SaveManager.Save();
        }
    }
}
