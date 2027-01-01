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
        public HomeTownStory.World.TrafficAgent NearbyTraffic { get; private set; }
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
        private float _airTime;
        private Vector3 _ejectVelocity;

        // Action animation state (punch combo, shoot recoil, throw, hit stagger, busted, carjack, swim!)
        private enum ActionAnim { None, PunchL, PunchR, Shoot, Throw, Hit, Busted, Carjack }
        private ActionAnim _actionAnim = ActionAnim.None;
        private float _actionTimer;
        private float _actionDuration;
        private bool _nextPunchLeft;
        private float _swimSplashTimer;
        private bool _wasSwimming;
        private float _waterSurfaceY;
        private HomeTownStory.TownSystem.TownWorldBuilder _worldRef;
        private VehicleBase _pendingStealVehicle;
        private HomeTownStory.World.TrafficAgent _pendingStealTraffic;

        private static readonly string[] PlayerStealLines =
        {
            "हट बे चूतिए, अब मैं चलाऊँगा!",
            "निकल बाहर साले, तेरी गाड़ी आज मेरी हुई!",
            "साइड हो जा रे, बहुत बड़ी इमरजेंसी है!",
            "लाइसेंस क्या दिखाऊँ, पहले चाबी दे!",
            "भाई थोड़ी देर घुमा के वापस कर दूँगा, पक्का!",
            "ये गाड़ी मेरे लिए ही बनी है बे, उतर!",
            "चेतक के दूर के रिश्तेदार, अब उड़ते हैं!",
            "ओए साइड हट, डीजे जनरेटर लेके जा रहा हूँ!"
        };
        private static readonly string[] OwnerCryLines =
        {
            "मत करो साहब जी, गरीब की बददुआ लगेगी!",
            "अरे भाई किश्त अभी बाकी है, मत ले जा!",
            "ओए कुत्ते कमीने, मेरी गाड़ी छोड़!",
            "अरे मेरी बीवी मारेगी रे, गाड़ी वापस कर!",
            "चोर! चोर! कोई रोको इसको!",
            "हाय राम, पेट्रोल अभी-अभी डलवाया था!",
            "भाई मेरी रीढ़ की हड्डी ईएमआई पे है, धीरे चलाइयो!"
        };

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

        public void TriggerPunchAnim()
        {
            _actionAnim = _nextPunchLeft ? ActionAnim.PunchL : ActionAnim.PunchR;
            _nextPunchLeft = !_nextPunchLeft;
            _actionDuration = 0.34f;
            _actionTimer = _actionDuration;
        }

        public void TriggerComboPunchAnim(int step)
        {
            _actionAnim = (step == 1) ? ActionAnim.PunchL : ActionAnim.PunchR;
            _actionDuration = (step == 3) ? 0.44f : 0.28f;
            _actionTimer = _actionDuration;
            // Forward melee lunge for crisp punch impact feel!
            if (_controller != null && _controller.enabled && !IsSwimming)
                _controller.Move(transform.forward * (step == 3 ? 0.45f : 0.22f));
        }

        public void TriggerShootAnim(bool heavy = false)
        {
            _actionAnim = ActionAnim.Shoot;
            _actionDuration = heavy ? 0.28f : 0.16f;
            _actionTimer = _actionDuration;
        }

        public void TriggerThrowAnim()
        {
            _actionAnim = ActionAnim.Throw;
            _actionDuration = 0.42f;
            _actionTimer = _actionDuration;
        }

        public void TriggerHitAnim()
        {
            if (_actionAnim == ActionAnim.Busted) return;
            _actionAnim = ActionAnim.Hit;
            _actionDuration = 0.26f;
            _actionTimer = _actionDuration;
        }

        public void TriggerBusted()
        {
            if (_actionAnim == ActionAnim.Busted) return;
            if (IsInVehicle) ExitVehicle();
            _actionAnim = ActionAnim.Busted;
            _actionDuration = 2.2f;
            _actionTimer = _actionDuration;
            AudioManager.Instance?.PlayBusted();
        }

        private void StartCarjack(VehicleBase parked, HomeTownStory.World.TrafficAgent traffic)
        {
            _pendingStealVehicle = parked;
            _pendingStealTraffic = traffic;
            _actionAnim = ActionAnim.Carjack;
            _actionDuration = 0.62f;
            _actionTimer = _actionDuration;

            Transform targetTf = traffic != null ? traffic.transform : parked.transform;
            Vector3 flatRight = new Vector3(targetTf.right.x, 0f, targetTf.right.z);
            if (flatRight.sqrMagnitude < 0.001f) flatRight = Vector3.right;
            flatRight.Normalize();
            Vector3 sidePos = targetTf.position - flatRight * 1.65f;
            sidePos.y = transform.position.y;
            Teleport(sidePos, Quaternion.LookRotation(flatRight).eulerAngles.y);

            AudioManager.Instance?.PlayDoor();
            if (traffic != null || (parked != null && parked.displayName.Contains("Police")))
                HindiVoiceManager.Instance?.Speak(PlayerStealLines[Random.Range(0, PlayerStealLines.Length)], VoicePersona.VillagerMale, true);
        }

        private void CheckWaterBounds()
        {
            if (_worldRef == null)
                _worldRef = FindFirstObjectByType<HomeTownStory.TownSystem.TownWorldBuilder>();
            if (_worldRef == null || _worldRef.AllWaterBounds == null) return;

            bool inside = false;
            float surfaceY = 0.04f;
            Vector3 p = transform.position;
            foreach (var b in _worldRef.AllWaterBounds)
            {
                if (p.x >= b.min.x && p.x <= b.max.x && p.z >= b.min.z && p.z <= b.max.z && p.y < b.max.y + 0.8f)
                {
                    inside = true;
                    surfaceY = b.max.y;
                    break;
                }
            }
            if (inside && !_wasSwimming)
                AudioManager.Instance?.PlaySplash();
            IsSwimming = inside;
            _wasSwimming = inside;
            _waterSurfaceY = surfaceY;
        }

        private void Update()
        {
            UpdateNearbyVehicle();

            if (_actionAnim == ActionAnim.Busted)
            {
                _actionTimer -= Time.deltaTime;
                UpdateProceduralMotion();
                if (_actionTimer <= 0f)
                {
                    _actionAnim = ActionAnim.None;
                    int stars = Mathf.Max(1, HomeTownStory.Systems.WantedSystem.Instance != null ? HomeTownStory.Systems.WantedSystem.Instance.Stars : 1);
                    SaveManager.Data.money = Mathf.Max(0, SaveManager.Data.money - stars * 100);
                    health = maxHealth;
                    HomeTownStory.Systems.WantedSystem.Instance?.ClearWanted();
                    Teleport(new Vector3(-32f, 1.0f, 12f), 90f); // Respawn outside Police Station
                }
                return;
            }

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

            if (_actionAnim == ActionAnim.Carjack)
            {
                _actionTimer -= Time.deltaTime;
                UpdateProceduralMotion();
                if (_actionTimer <= 0f)
                {
                    _actionAnim = ActionAnim.None;
                    VehicleBase targetVeh = _pendingStealVehicle;
                    if (_pendingStealTraffic != null)
                    {
                        var tr = _pendingStealTraffic;
                        _pendingStealTraffic = null;
                        // Spawn ejected angry/pleading driver onto the street with ragdoll push!
                        Vector3 ejectPos = tr.transform.position - tr.transform.right * 2.1f + Vector3.up * 0.2f;
                        var ownerNpc = HomeTownStory.World.NPCSpawner.SpawnOne(null, ejectPos, new System.Collections.Generic.List<Vector3> { ejectPos + Vector3.forward * 10f }, this, false, false, false, Random.Range(0, 99));
                        ownerNpc.TakeHit(2f, (-tr.transform.right * 6.5f + Vector3.up * 3.8f), false);
                        ownerNpc.SayHindi(OwnerCryLines[Random.Range(0, OwnerCryLines.Length)], 0.5f);
                        targetVeh = HomeTownStory.World.TrafficManager.ConvertToDrivable(tr, this);
                        HomeTownStory.Systems.WantedSystem.Instance?.AddHeat(0.75f);
                    }
                    else if (targetVeh != null && targetVeh.displayName.Contains("Police"))
                    {
                        HomeTownStory.Systems.WantedSystem.Instance?.AddHeat(1.5f);
                    }
                    _pendingStealVehicle = null;
                    if (targetVeh != null) EnterVehicle(targetVeh);
                }
                return;
            }

            if (IsInVehicle)
            {
                if (TouchControlsUI.ConsumeEnterExitPressed())
                    ExitVehicle();
                return;
            }

            AudioManager.Instance?.UpdateEngine(false, false, 0f);

            if (TouchControlsUI.ConsumeEnterExitPressed())
            {
                if (NearbyTraffic != null)
                {
                    StartCarjack(null, NearbyTraffic);
                    return;
                }
                if (NearbyVehicle != null)
                {
                    StartCarjack(NearbyVehicle, null);
                    return;
                }
            }

            CheckWaterBounds();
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
                _airTime = 0f;
                _coyoteTimer = 0.14f;
                if (_velocity.y < 0f) _velocity.y = -2f;
                if (!_wasGrounded)
                {
                    _squashTimer = 0.14f;
                    AudioManager.Instance?.PlayLand();
                    if (_velocity.y < -8f)
                        HomeTownStory.Systems.WeaponSystem.SpawnComicBurst(transform.position + Vector3.up * 0.1f, Palette.GroundDust, 3);
                }
            }
            else
            {
                _airTime += Time.deltaTime;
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
                float targetY = _waterSurfaceY - 0.85f;
                float dy = (targetY - transform.position.y) * 5f;
                if (TouchControlsUI.IsJumpingHeld) dy = 2.6f; // Climb/bob up out of pond easily
                _velocity.y = Mathf.Clamp(dy, -2.5f, 3.5f);
                if (moveDir.sqrMagnitude > 0.08f)
                {
                    _swimSplashTimer -= Time.deltaTime;
                    if (_swimSplashTimer <= 0f)
                    {
                        _swimSplashTimer = sprinting ? 0.35f : 0.55f;
                        AudioManager.Instance?.PlaySplash();
                        HomeTownStory.Systems.WeaponSystem.SpawnComicBurst(
                            new Vector3(transform.position.x, _waterSurfaceY + 0.05f, transform.position.z), Palette.WaterPond, 2);
                    }
                }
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

            if (_actionTimer > 0f && _actionAnim != ActionAnim.Busted)
            {
                _actionTimer -= Time.deltaTime;
                if (_actionTimer <= 0f) _actionAnim = ActionAnim.None;
            }

            if (speedN > 0.05f && (_controller.isGrounded || IsSwimming))
                _gaitPhase += Time.deltaTime * stepFrequency * (IsSwimming ? 1.15f : Mathf.Lerp(0.7f, 1.3f, speedN)) * Mathf.PI * 2f;

            float sin = Mathf.Sin(_gaitPhase);
            float swing = sin * limbSwingAngle * _gaitBlend;
            float bob = Mathf.Abs(sin) * bobAmplitude * _gaitBlend;
            float idleBreathe = Mathf.Sin(_idleTime * 2.1f) * 0.018f * (1f - _gaitBlend);

            // Base root tilt: horizontal prone body when swimming!
            Quaternion rootRot = IsSwimming
                ? Quaternion.Euler(Mathf.Lerp(25f, 76f, _gaitBlend), 0f, Mathf.Sin(_gaitPhase * 0.5f) * 8f)
                : Quaternion.identity;
            CharacterVisual.VisualRoot.localRotation = Quaternion.Slerp(CharacterVisual.VisualRoot.localRotation, rootRot, Time.deltaTime * 10f);

            if (IsSwimming)
            {
                // Freestyle swimming arm strokes + flutter leg kicks!
                float strokeL = _gaitPhase;
                float strokeR = _gaitPhase + Mathf.PI;
                if (CharacterVisual.TorsoPivot != null)
                {
                    CharacterVisual.TorsoPivot.localPosition = new Vector3(0f, 0.72f, 0f);
                    CharacterVisual.TorsoPivot.localRotation = Quaternion.Euler(0f, Mathf.Sin(_gaitPhase) * 14f, 0f);
                }
                if (CharacterVisual.LeftArmPivot != null) CharacterVisual.LeftArmPivot.localRotation = Quaternion.Euler(-95f + Mathf.Sin(strokeL) * 75f, 0f, 18f);
                if (CharacterVisual.RightArmPivot != null) CharacterVisual.RightArmPivot.localRotation = Quaternion.Euler(-95f + Mathf.Sin(strokeR) * 75f, 0f, -18f);
                if (CharacterVisual.LeftLegPivot != null) CharacterVisual.LeftLegPivot.localRotation = Quaternion.Euler(Mathf.Sin(_gaitPhase * 2f) * 28f, 0f, 0f);
                if (CharacterVisual.RightLegPivot != null) CharacterVisual.RightLegPivot.localRotation = Quaternion.Euler(-Mathf.Sin(_gaitPhase * 2f) * 28f, 0f, 0f);
                return;
            }

            float slerpDt = Time.deltaTime * 12f;
            bool isRealFalling = _airTime > 0.22f && !IsSwimming && _actionAnim == ActionAnim.None && _velocity.y < -2.8f;
            if (isRealFalling)
            {
                // Smooth braced falling pose (NO ground-seam flicker or hard snapping!)
                float flail = Mathf.Sin(Time.time * 10f) * 16f;
                if (CharacterVisual.TorsoPivot != null)
                {
                    CharacterVisual.TorsoPivot.localPosition = Vector3.Lerp(CharacterVisual.TorsoPivot.localPosition, new Vector3(0f, 0.78f, 0f), slerpDt);
                    CharacterVisual.TorsoPivot.localRotation = Quaternion.Slerp(CharacterVisual.TorsoPivot.localRotation, Quaternion.Euler(-12f, 0f, flail * 0.16f), slerpDt);
                }
                if (CharacterVisual.HeadPivot != null)
                    CharacterVisual.HeadPivot.localRotation = Quaternion.Slerp(CharacterVisual.HeadPivot.localRotation, Quaternion.Euler(14f, 0f, 0f), slerpDt);
                if (CharacterVisual.LeftArmPivot != null)
                    CharacterVisual.LeftArmPivot.localRotation = Quaternion.Slerp(CharacterVisual.LeftArmPivot.localRotation, Quaternion.Euler(-118f + flail, 0f, 36f), slerpDt);
                if (CharacterVisual.RightArmPivot != null && !CharacterVisual.HasWeaponEquipped)
                    CharacterVisual.RightArmPivot.localRotation = Quaternion.Slerp(CharacterVisual.RightArmPivot.localRotation, Quaternion.Euler(-118f - flail, 0f, -36f), slerpDt);
                if (CharacterVisual.LeftLegPivot != null)
                    CharacterVisual.LeftLegPivot.localRotation = Quaternion.Slerp(CharacterVisual.LeftLegPivot.localRotation, Quaternion.Euler(-24f, 0f, 6f), slerpDt);
                if (CharacterVisual.RightLegPivot != null)
                    CharacterVisual.RightLegPivot.localRotation = Quaternion.Slerp(CharacterVisual.RightLegPivot.localRotation, Quaternion.Euler(16f, 0f, -6f), slerpDt);
            }
            else
            {
                // Smooth full-body gait across ALL 6 pivots (stride, bounce, counter-twist, head stabilization!)
                if (CharacterVisual.TorsoPivot != null)
                {
                    CharacterVisual.TorsoPivot.localPosition = Vector3.Lerp(CharacterVisual.TorsoPivot.localPosition, new Vector3(0f, 0.76f + bob + idleBreathe, 0f), slerpDt);
                    CharacterVisual.TorsoPivot.localRotation = Quaternion.Slerp(CharacterVisual.TorsoPivot.localRotation, Quaternion.Euler(speedN * 10f, -sin * 8f * _gaitBlend, sin * 3.0f * _gaitBlend), slerpDt);
                }
                if (CharacterVisual.HeadPivot != null)
                    CharacterVisual.HeadPivot.localRotation = Quaternion.Slerp(CharacterVisual.HeadPivot.localRotation, Quaternion.Euler(-speedN * 5f, sin * 5f * _gaitBlend, -sin * 2f * _gaitBlend), slerpDt);
                if (CharacterVisual.LeftLegPivot != null)
                    CharacterVisual.LeftLegPivot.localRotation = Quaternion.Slerp(CharacterVisual.LeftLegPivot.localRotation, Quaternion.Euler(swing, 0f, 0f), slerpDt);
                if (CharacterVisual.RightLegPivot != null)
                    CharacterVisual.RightLegPivot.localRotation = Quaternion.Slerp(CharacterVisual.RightLegPivot.localRotation, Quaternion.Euler(-swing, 0f, 0f), slerpDt);
                if (CharacterVisual.LeftArmPivot != null)
                    CharacterVisual.LeftArmPivot.localRotation = Quaternion.Slerp(CharacterVisual.LeftArmPivot.localRotation, Quaternion.Euler(-swing * 0.85f, 0f, 5f), slerpDt);
                if (CharacterVisual.RightArmPivot != null)
                {
                    Quaternion rTarget = CharacterVisual.HasWeaponEquipped ? Quaternion.Euler(-82f, 0f, -4f) : Quaternion.Euler(swing * 0.85f, 0f, -5f);
                    CharacterVisual.RightArmPivot.localRotation = Quaternion.Slerp(CharacterVisual.RightArmPivot.localRotation, rTarget, slerpDt);
                }
            }

            // Overlay Action Animations (Punch Combo, Shoot Recoil, Throw, Hit, Busted!)
            if (_actionAnim != ActionAnim.None)
            {
                float t = 1f - Mathf.Clamp01(_actionTimer / Mathf.Max(0.01f, _actionDuration));
                float punchCurve = Mathf.Sin(t * Mathf.PI); // Smooth wind -> snap strike -> return
                switch (_actionAnim)
                {
                    case ActionAnim.PunchR:
                        if (CharacterVisual.TorsoPivot != null) CharacterVisual.TorsoPivot.localRotation = Quaternion.Euler(14f * punchCurve, -28f * punchCurve, 0f);
                        if (CharacterVisual.RightArmPivot != null) CharacterVisual.RightArmPivot.localRotation = Quaternion.Euler(-105f * punchCurve, 12f * punchCurve, 0f);
                        if (CharacterVisual.LeftArmPivot != null) CharacterVisual.LeftArmPivot.localRotation = Quaternion.Euler(-42f * punchCurve, 0f, 18f);
                        break;
                    case ActionAnim.PunchL:
                        if (CharacterVisual.TorsoPivot != null) CharacterVisual.TorsoPivot.localRotation = Quaternion.Euler(14f * punchCurve, 28f * punchCurve, 0f);
                        if (CharacterVisual.LeftArmPivot != null) CharacterVisual.LeftArmPivot.localRotation = Quaternion.Euler(-105f * punchCurve, -12f * punchCurve, 0f);
                        if (CharacterVisual.RightArmPivot != null) CharacterVisual.RightArmPivot.localRotation = Quaternion.Euler(-42f * punchCurve, 0f, -18f);
                        break;
                    case ActionAnim.Shoot:
                        if (CharacterVisual.RightArmPivot != null) CharacterVisual.RightArmPivot.localRotation = Quaternion.Euler(-82f - 28f * punchCurve, 0f, 0f);
                        if (CharacterVisual.TorsoPivot != null) CharacterVisual.TorsoPivot.localRotation = Quaternion.Euler(-8f * punchCurve, 0f, 0f);
                        break;
                    case ActionAnim.Throw:
                        if (CharacterVisual.RightArmPivot != null) CharacterVisual.RightArmPivot.localRotation = Quaternion.Euler(Mathf.Lerp(-165f, -35f, t), 0f, 0f);
                        if (CharacterVisual.TorsoPivot != null) CharacterVisual.TorsoPivot.localRotation = Quaternion.Euler(Mathf.Lerp(-18f, 20f, t), -18f * punchCurve, 0f);
                        break;
                    case ActionAnim.Hit:
                        if (CharacterVisual.TorsoPivot != null) CharacterVisual.TorsoPivot.localRotation = Quaternion.Euler(-22f * punchCurve, 0f, 10f * punchCurve);
                        break;
                    case ActionAnim.Busted:
                        if (CharacterVisual.LeftArmPivot != null) CharacterVisual.LeftArmPivot.localRotation = Quaternion.Euler(-160f, 0f, 16f);
                        if (CharacterVisual.RightArmPivot != null) CharacterVisual.RightArmPivot.localRotation = Quaternion.Euler(-160f, 0f, -16f);
                        if (CharacterVisual.TorsoPivot != null) CharacterVisual.TorsoPivot.localRotation = Quaternion.Euler(-4f, 0f, 0f);
                        break;
                    case ActionAnim.Carjack:
                        // Wrench open door -> pull driver out -> step in!
                        if (CharacterVisual.RightArmPivot != null) CharacterVisual.RightArmPivot.localRotation = Quaternion.Euler(Mathf.Lerp(-40f, -110f, punchCurve), -28f * punchCurve, 0f);
                        if (CharacterVisual.LeftArmPivot != null) CharacterVisual.LeftArmPivot.localRotation = Quaternion.Euler(-85f * punchCurve, 22f * punchCurve, 0f);
                        if (CharacterVisual.TorsoPivot != null) CharacterVisual.TorsoPivot.localRotation = Quaternion.Euler(20f * punchCurve, -22f * punchCurve, 0f);
                        break;
                }
            }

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
                NearbyTraffic = null;
                return;
            }

            VehicleBase closest = null;
            float bestDist = 4.4f;
            var all = FindObjectsByType<VehicleBase>(FindObjectsSortMode.None);
            foreach (var v in all)
            {
                float d = Vector3.Distance(transform.position, v.transform.position);
                if (d < bestDist) { bestDist = d; closest = v; }
            }
            NearbyVehicle = closest;

            HomeTownStory.World.TrafficAgent closestTr = null;
            float bestTr = 4.8f;
            var trAll = FindObjectsByType<HomeTownStory.World.TrafficAgent>(FindObjectsSortMode.None);
            foreach (var t in trAll)
            {
                if (t.isHijacked) continue;
                float d = Vector3.Distance(transform.position, t.transform.position);
                if (d < bestTr) { bestTr = d; closestTr = t; }
            }
            NearbyTraffic = (closestTr != null && (closest == null || bestTr < bestDist)) ? closestTr : null;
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

        private Vector3 FindSafeVehicleExitPosition(VehicleBase v)
        {
            Vector3[] candidates = {
                v.transform.position - v.transform.right * 2.4f + Vector3.up * 0.6f,
                v.transform.position + v.transform.right * 2.4f + Vector3.up * 0.6f,
                v.transform.position - v.transform.forward * 3.4f + Vector3.up * 0.6f,
                v.transform.position + Vector3.up * 2.6f
            };
            foreach (var c in candidates)
            {
                if (!Physics.CheckSphere(c + Vector3.up * 0.5f, 0.42f))
                    return c;
            }
            return candidates[candidates.Length - 1];
        }

        public void ExitVehicle()
        {
            if (CurrentVehicle == null) return;
            var v = CurrentVehicle;
            float speedKmh = v.CurrentSpeedKmh;
            Vector3 vehVel = v.transform.forward * (speedKmh / 3.6f);

            // GTA V Dive-Out Bail Physics when jumping out of a fast-moving vehicle (> 36 km/h)!
            if (speedKmh > 36f)
            {
                AudioManager.Instance?.PlayCrash(0.42f);
                Vector3 side = -v.transform.right * 3.8f + Vector3.up * 3.2f + vehVel * 0.65f;
                KnockOffVehicle(side, 8f);
                HomeTownStory.Systems.WeaponSystem.SpawnComicBurst(transform.position, Palette.GroundDust, 4);
                return;
            }

            v.SetDriver(null);
            transform.SetParent(null, true);
            if (CharacterVisual != null && CharacterVisual.VisualRoot != null)
            {
                CharacterVisual.VisualRoot.gameObject.SetActive(true);
                CharacterVisual.VisualRoot.localRotation = Quaternion.identity;
            }
            Vector3 exitPos = FindSafeVehicleExitPosition(v);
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
            if (GodMode || _actionAnim == ActionAnim.Busted) return;
            TriggerHitAnim();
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
