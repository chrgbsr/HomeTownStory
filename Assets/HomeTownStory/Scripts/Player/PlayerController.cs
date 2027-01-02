using UnityEngine;
using HomeTownStory.Core;
using HomeTownStory.Input;
using HomeTownStory.World;

namespace HomeTownStory.Player
{
    [RequireComponent(typeof(CharacterController))]
    public class PlayerController : MonoBehaviour
    {
        [Header("References")]
        [SerializeField] private PlayerConfig config;
        [SerializeField] private Transform cameraTransform;
        [SerializeField] private Transform visualRoot;
        [SerializeField] private Transform leftLeg;
        [SerializeField] private Transform rightLeg;
        [SerializeField] private Transform leftArm;
        [SerializeField] private Transform rightArm;

        public PlayerStateMachine StateMachine { get; } = new PlayerStateMachine();
        public float Health { get; private set; }
        public float Armour { get; private set; }
        public float Stamina { get; private set; }
        public float Breath { get; private set; }
        public bool IsUnderwater { get; private set; }
        public bool IsInWater { get; private set; }
        public bool IsCrouching { get; private set; }

        private CharacterController _cc;
        private Vector3 _velocity;
        private Vector3 _lastSafeGroundPos;
        private float _safeSampleTimer;
        private float _coyoteTimer;
        private float _jumpBufferTimer;
        private float _airPeakY;
        private bool _wasGrounded;
        private float _waterSurfaceY;
        private float _waterFloorY;
        private float _animTime;
        private float _statsPublishTimer;
        private IInteractable _nearestInteractable;
        private string _lastPromptLabel;
        private readonly Collider[] _overlapBuffer = new Collider[12];

        private void Awake()
        {
            _cc = GetComponent<CharacterController>();
            if (config == null) config = ScriptableObject.CreateInstance<PlayerConfig>();
            Health = config.maxHealth;
            Armour = config.maxArmour * 0.5f;
            Stamina = config.maxStamina;
            Breath = config.maxBreath;
            _lastSafeGroundPos = transform.position;
            _airPeakY = transform.position.y;
        }

        public void SetRigReferences(
            PlayerConfig cfg,
            Transform cam,
            Transform vis,
            Transform lLeg,
            Transform rLeg,
            Transform lArm,
            Transform rArm)
        {
            config = cfg;
            cameraTransform = cam;
            visualRoot = vis;
            leftLeg = lLeg;
            rightLeg = rLeg;
            leftArm = lArm;
            rightArm = rArm;
        }

        public void EnterWater(float surfaceY, float floorY)
        {
            IsInWater = true;
            _waterSurfaceY = surfaceY;
            _waterFloorY = floorY;
        }

        public void ExitWater()
        {
            IsInWater = false;
            IsUnderwater = false;
        }

        private void Update()
        {
            if (QualityAndPerformanceManager.Instance != null && QualityAndPerformanceManager.Instance.IsPaused)
                return;

            float dt = Time.deltaTime;
            var input = InputManager.Instance;
            if (input == null) return;

            if (input.JumpPressedThisFrame) _jumpBufferTimer = config.jumpBufferTime;
            else if (_jumpBufferTimer > 0f) _jumpBufferTimer -= dt;

            UpdateMovement(input, dt);
            UpdateSafetyFloor(dt);
            UpdateStats(input, dt);
            UpdateInteraction(input);
            UpdateProceduralAnimation(dt);

            StateMachine.Tick(dt);

            _statsPublishTimer += dt;
            if (_statsPublishTimer >= 0.08f)
            {
                _statsPublishTimer = 0f;
                EventBus.Publish(new PlayerStatsChangedEvent(
                    Health, config.maxHealth,
                    Armour, config.maxArmour,
                    Stamina, config.maxStamina,
                    Breath, config.maxBreath,
                    IsUnderwater));
            }
        }

        private void UpdateMovement(InputManager input, float dt)
        {
            bool grounded = _cc.isGrounded;
            float depth = IsInWater ? Mathf.Max(0f, _waterSurfaceY - transform.position.y) : 0f;
            bool swimming = IsInWater && depth > 1.05f;
            IsUnderwater = IsInWater && (transform.position.y + 1.55f) < _waterSurfaceY;

            // Fall damage evaluation strictly on landing (none under 3m, 8 dmg/m above, cancelled in >2m water!)
            if (!_wasGrounded && grounded && !swimming)
            {
                float drop = _airPeakY - transform.position.y;
                if (drop > config.safeFallHeight)
                {
                    float waterDepthAtLand = IsInWater ? (_waterSurfaceY - _waterFloorY) : 0f;
                    if (waterDepthAtLand <= config.safeWaterCancelDepth)
                    {
                        float dmg = (drop - config.safeFallHeight) * config.fallDamagePerMeter;
                        ApplyDamage(dmg);
                    }
                }
                _airPeakY = transform.position.y;
            }
            if (!grounded && !swimming && transform.position.y > _airPeakY)
                _airPeakY = transform.position.y;
            _wasGrounded = grounded;

            if (grounded) _coyoteTimer = config.coyoteTime;
            else _coyoteTimer -= dt;

            IsCrouching = !swimming && input.CrouchHeld;
            _cc.height = IsCrouching ? 1.2f : 1.8f;
            _cc.center = new Vector3(0f, _cc.height * 0.5f, 0f);

            // Compute camera-relative horizontal direction
            Vector2 move = input.MoveInput;
            Vector3 fwd = cameraTransform != null ? cameraTransform.forward : transform.forward;
            Vector3 rgt = cameraTransform != null ? cameraTransform.right : transform.right;
            fwd.y = 0f; rgt.y = 0f;
            fwd.Normalize(); rgt.Normalize();
            Vector3 wishDir = fwd * move.y + rgt * move.x;
            float mag = Mathf.Clamp01(wishDir.magnitude);
            if (mag > 0.01f) wishDir.Normalize();

            bool canSprint = !IsCrouching && input.SprintHeld && Stamina > 5f && mag > 0.2f && !input.AimHeld;
            float targetSpeed = swimming
                ? config.swimSpeed
                : IsCrouching
                    ? config.crouchSpeed
                    : canSprint
                        ? config.sprintSpeed
                        : (mag > 0.65f ? config.runSpeed : config.walkSpeed);

            Vector3 horizVel = wishDir * (targetSpeed * mag);
            _velocity.x = horizVel.x;
            _velocity.z = horizVel.z;

            if (swimming)
            {
                float targetY = input.DiveHeld
                    ? -config.diveSpeed
                    : (input.JumpPressedThisFrame || _jumpBufferTimer > 0f)
                        ? config.swimSpeed
                        : (_waterSurfaceY - 1.25f - transform.position.y) * 4.5f;
                _velocity.y = Mathf.Clamp(targetY, -config.diveSpeed, config.swimSpeed);
                _jumpBufferTimer = 0f;
                StateMachine.TryTransition(input.DiveHeld ? PlayerState.Dive : PlayerState.Swim);
            }
            else
            {
                if (grounded && _velocity.y < 0f) _velocity.y = -2f;

                if (_jumpBufferTimer > 0f && _coyoteTimer > 0f && !IsCrouching)
                {
                    _velocity.y = Mathf.Sqrt(config.jumpHeight * -2f * config.gravity);
                    _jumpBufferTimer = 0f;
                    _coyoteTimer = 0f;
                    _airPeakY = transform.position.y;
                    StateMachine.TryTransition(PlayerState.Jump);
                }

                _velocity.y += config.gravity * dt;
                _velocity.y = Mathf.Clamp(_velocity.y, -36f, 20f);

                if (!grounded)
                {
                    if (_velocity.y < -1f) StateMachine.TryTransition(PlayerState.Fall);
                }
                else if (IsCrouching) StateMachine.TryTransition(PlayerState.Crouch);
                else if (mag < 0.05f) StateMachine.TryTransition(PlayerState.Idle);
                else if (canSprint) StateMachine.TryTransition(PlayerState.Sprint);
                else if (mag > 0.65f) StateMachine.TryTransition(PlayerState.Run);
                else StateMachine.TryTransition(PlayerState.Walk);
            }

            // Smooth facing rotation (lock to camera forward when aiming)
            if (input.AimHeld && cameraTransform != null)
            {
                float targetYaw = cameraTransform.eulerAngles.y;
                transform.rotation = Quaternion.Slerp(transform.rotation, Quaternion.Euler(0f, targetYaw, 0f), dt * 20f);
            }
            else if (mag > 0.05f)
            {
                Quaternion targetRot = Quaternion.LookRotation(wishDir, Vector3.up);
                transform.rotation = Quaternion.Slerp(transform.rotation, targetRot, dt * config.rotationSmoothSpeed);
            }

            _cc.Move(_velocity * dt);
        }

        private void UpdateSafetyFloor(float dt)
        {
            if (_cc.isGrounded && !IsInWater)
            {
                _safeSampleTimer += dt;
                if (_safeSampleTimer >= config.safeSampleInterval)
                {
                    _safeSampleTimer = 0f;
                    _lastSafeGroundPos = transform.position;
                }
            }

            if (transform.position.y < config.killFloorY || float.IsNaN(transform.position.y))
            {
                _cc.enabled = false;
                transform.position = _lastSafeGroundPos + Vector3.up * 0.5f;
                _velocity = Vector3.zero;
                _airPeakY = transform.position.y;
                _cc.enabled = true;
                EventBus.Publish(new PlayerSafeResetEvent("Returned to last safe ground."));
            }
        }

        private void UpdateStats(InputManager input, float dt)
        {
            if (StateMachine.Current == PlayerState.Sprint)
                Stamina = Mathf.Max(0f, Stamina - config.sprintStaminaDrain * dt);
            else if (input.MoveInput.sqrMagnitude < 0.2f || !input.SprintHeld)
                Stamina = Mathf.Min(config.maxStamina, Stamina + config.staminaRegenRate * dt);

            if (IsUnderwater)
            {
                Breath = Mathf.Max(0f, Breath - dt);
                if (Breath <= 0f) ApplyDamage(config.drownDamagePerSec * dt);
            }
            else
            {
                Breath = Mathf.Min(config.maxBreath, Breath + config.breathRegenRate * dt);
            }
        }

        public void ApplyDamage(float amount)
        {
            if (amount <= 0f) return;
            if (Armour > 0f)
            {
                float absorbed = Mathf.Min(Armour, amount * 0.65f);
                Armour -= absorbed;
                amount -= absorbed;
            }
            Health = Mathf.Max(0f, Health - amount);
            if (Health <= 0f)
            {
                // Phase 1 clean safe respawn (full hospital wake-up arrives with later phases)
                Health = config.maxHealth;
                Armour = config.maxArmour * 0.5f;
                _cc.enabled = false;
                transform.position = _lastSafeGroundPos + Vector3.up * 0.5f;
                _velocity = Vector3.zero;
                _cc.enabled = true;
                EventBus.Publish(new PlayerSafeResetEvent("Respawned safely (Phase 1)."));
            }
        }

        public void RestoreHealthAndArmour(float healthAmt, float armourAmt)
        {
            Health = Mathf.Clamp(Health + healthAmt, 0f, config.maxHealth);
            Armour = Mathf.Clamp(Armour + armourAmt, 0f, config.maxArmour);
        }

        private void UpdateInteraction(InputManager input)
        {
            int count = Physics.OverlapSphereNonAlloc(transform.position + Vector3.up, config.interactRadius, _overlapBuffer, config.interactLayer);
            IInteractable best = null;
            float bestDistSq = float.MaxValue;

            for (int i = 0; i < count; i++)
            {
                var col = _overlapBuffer[i];
                if (col == null) continue;
                if (col.TryGetComponent<IInteractable>(out var interactable))
                {
                    float dSq = (col.transform.position - transform.position).sqrMagnitude;
                    if (dSq < bestDistSq)
                    {
                        bestDistSq = dSq;
                        best = interactable;
                    }
                }
            }

            _nearestInteractable = best;
            string label = best != null ? best.PromptText : string.Empty;
            if (label != _lastPromptLabel)
            {
                _lastPromptLabel = label;
                EventBus.Publish(new InteractionPromptEvent(best != null, label));
            }

            if (input.InteractPressedThisFrame && _nearestInteractable != null)
                _nearestInteractable.OnInteract(transform);
        }

        private void UpdateProceduralAnimation(float dt)
        {
            if (visualRoot == null) return;
            _animTime += dt;

            float legAmp = 0f;
            float freq = 0f;
            float targetY = 0f;

            switch (StateMachine.Current)
            {
                case PlayerState.Walk:   legAmp = 24f; freq = 7f;  break;
                case PlayerState.Run:    legAmp = 38f; freq = 10f; break;
                case PlayerState.Sprint: legAmp = 52f; freq = 13f; break;
                case PlayerState.Crouch: legAmp = 18f; freq = 6f;  targetY = -0.32f; break;
                case PlayerState.Swim:
                case PlayerState.Dive:   legAmp = 32f; freq = 8f;  break;
            }

            float swing = freq > 0f ? Mathf.Sin(_animTime * freq) * legAmp : 0f;
            float k = Mathf.Clamp01(dt * 14f);

            if (leftLeg != null) leftLeg.localRotation = Quaternion.Slerp(leftLeg.localRotation, Quaternion.Euler(swing, 0f, 0f), k);
            if (rightLeg != null) rightLeg.localRotation = Quaternion.Slerp(rightLeg.localRotation, Quaternion.Euler(-swing, 0f, 0f), k);
            if (leftArm != null) leftArm.localRotation = Quaternion.Slerp(leftArm.localRotation, Quaternion.Euler(-swing * 0.8f, 0f, 0f), k);
            if (rightArm != null) rightArm.localRotation = Quaternion.Slerp(rightArm.localRotation, Quaternion.Euler(swing * 0.8f, 0f, 0f), k);

            Vector3 p = visualRoot.localPosition;
            p.y = Mathf.Lerp(p.y, targetY, k);
            visualRoot.localPosition = p;
        }
    }
}
