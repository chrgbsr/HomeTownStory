using UnityEngine;
using HomeTownStory.Combat;
using HomeTownStory.Core;
using HomeTownStory.World;

namespace HomeTownStory.NPC
{
    /// <summary>
    /// Pooled adult NPC citizen with an explicit Section 7 finite state machine,
    /// daily routine (home/work/market/home), 60-degree sight cone, hearing/horn reaction,
    /// rain hurry behavior, anti-glitch stuck timers, and interaction-only Hindi/Vagdi/English lines.
    /// </summary>
    [RequireComponent(typeof(CapsuleCollider))]
    public class NpcActor : MonoBehaviour, IInteractable, IPoolable, IDamageable
    {
        [Header("Identity")]
        [SerializeField] private string displayName = "Townsperson";
        [SerializeField] private NpcRole role = NpcRole.Villager;
        [SerializeField] private AudioClip optionalVoiceClip;

        [Header("Blocky Rig Parts")]
        [SerializeField] private Transform visualRoot;
        [SerializeField] private Transform leftLeg;
        [SerializeField] private Transform rightLeg;
        [SerializeField] private Transform leftArm;
        [SerializeField] private Transform rightArm;
        [SerializeField] private Renderer torsoRenderer;
        [SerializeField] private Renderer legsRenderer;

        public NpcState CurrentState { get; private set; } = NpcState.Idle;
        public NpcRole Role => role;
        public int CitizenIndex { get; private set; } = -1;
        public string PromptText => $"TALK ({displayName})";
        public bool IsAlive => _health > 0f;
        public float Health => _health;

        private float _health = 100f;

        private static readonly int BaseColorId = Shader.PropertyToID("_BaseColor");
        private static readonly int ColorId = Shader.PropertyToID("_Color");
        private static readonly MaterialPropertyBlock PropBlock = new MaterialPropertyBlock();

        private NpcConfig _config;
        private TownRegionData _region;
        private Vector3 _homePos;
        private Vector3 _workPos;
        private Vector3 _marketPos;
        private Vector3 _targetPos;
        private Vector3 _lastMovedPos;
        private float _stuckTimer;
        private float _stateTimer;
        private float _memoryTimer;
        private float _animTime;
        private float _bumpCooldown;
        private bool _remembersPlayer;
        private bool _isRaining;
        private int _lineCursor;

        private static readonly string[] BazaarLines =
        {
            "Arre bhai! Garam chai peelo, dhandha tight hai aaj.",
            "Chalo chalo, sabzi bilkul taaza hai — bhaav sahi lagayenge!",
            "Oye hero, gaadi zara dheere chalao, haat ka din hai!",
            "Kya baat hai Veer bhai, computer shop kab khulegi?",
            "Monsoon aa gaya re! Chhatri laaye ho kya?",
            "Kushalgarh mein aisa jaam pehli baar dekha hai bhai!"
        };

        private static readonly string[] HornLines =
        {
            "Arre horn mat baja bhai, kaan phat jaayenge!",
            "Hatt raha hoon re bhai, udd ke thodi na jaaunga!",
            "Side lele side! Road tere papa ka nahi hai!"
        };

        private static readonly string[] PoliceLines =
        {
            "Sab theek chal raha hai? Helmet aur kagaz saath rakhna.",
            "Shanti banaye rakho, Thana yahin paas mein hai."
        };

        public void WireRig(Transform vis, Transform lLeg, Transform rLeg, Transform lArm, Transform rArm, Renderer torso, Renderer legs)
        {
            visualRoot = vis; leftLeg = lLeg; rightLeg = rLeg;
            leftArm = lArm; rightArm = rArm; torsoRenderer = torso; legsRenderer = legs;
        }

        public void ActivateCitizen(
            int index,
            string citizenName,
            NpcRole citizenRole,
            Color shirtColor,
            Color pantsColor,
            Vector3 home,
            Vector3 work,
            Vector3 market,
            Vector3 spawnPos,
            NpcConfig cfg,
            TownRegionData region)
        {
            CitizenIndex = index;
            displayName = citizenName;
            role = citizenRole;
            _homePos = home;
            _workPos = work;
            _marketPos = market;
            _config = cfg;
            _region = region;
            _lastMovedPos = spawnPos;
            _stuckTimer = 0f;
            _memoryTimer = 0f;
            _remembersPlayer = false;
            _isRaining = WeatherManager.Instance != null && WeatherManager.Instance.IsRaining;
            _lineCursor = Mathf.Abs(index);
            _health = 100f;

            transform.position = spawnPos;
            ApplyTint(torsoRenderer, shirtColor);
            ApplyTint(legsRenderer, pantsColor);
            SetState(NpcState.Walk);
            PickRoutineTarget();
        }

        public void OnSpawnedFromPool()
        {
            _stuckTimer = 0f;
            _stateTimer = 0f;
        }

        public void OnReturnedToPool()
        {
            _remembersPlayer = false;
            _memoryTimer = 0f;
            CitizenIndex = -1;
        }

        private void OnEnable()
        {
            EventBus.Subscribe<NoiseEvent>(OnNoiseHeard);
            EventBus.Subscribe<WeatherChangedEvent>(OnWeatherChanged);
        }

        private void OnDisable()
        {
            EventBus.Unsubscribe<NoiseEvent>(OnNoiseHeard);
            EventBus.Unsubscribe<WeatherChangedEvent>(OnWeatherChanged);
        }

        public void OnInteract(Transform actor)
        {
            if (actor == null) return;
            Vector3 look = actor.position - transform.position;
            look.y = 0f;
            if (look.sqrMagnitude > 0.01f)
                transform.rotation = Quaternion.LookRotation(look.normalized, Vector3.up);

            SetState(NpcState.Talk);
            _stateTimer = 3.2f;

            string line = role == NpcRole.Police
                ? PoliceLines[_lineCursor++ % PoliceLines.Length]
                : BazaarLines[_lineCursor++ % BazaarLines.Length];
            AudioManager.Instance?.PlayInteractionDialogue(displayName, line, optionalVoiceClip);
        }

        private void OnNoiseHeard(NoiseEvent e)
        {
            if (_config == null || CurrentState == NpcState.Injured) return;
            float d = Vector3.Distance(transform.position, e.Position);
            if (d > Mathf.Min(e.Radius, _config.hearingRangeMeters)) return;

            if (e.Kind == "horn")
            {
                _remembersPlayer = true;
                _memoryTimer = _config.memorySeconds;
                Vector3 away = (transform.position - e.Position);
                away.y = 0f;
                if (away.sqrMagnitude > 0.01f)
                    _targetPos = transform.position + away.normalized * 8f;
                SetState(NpcState.Flee);
                _stateTimer = 2.6f;

                if (d < 8f && AudioManager.Instance != null && !AudioManager.Instance.IsVoicePlaying)
                    AudioManager.Instance.PlayInteractionDialogue(displayName, HornLines[_lineCursor++ % HornLines.Length], null);
            }
            else if (e.Kind == "crash" || e.Kind == "gun")
            {
                _remembersPlayer = true;
                _memoryTimer = _config.memorySeconds;
                SetState(role == NpcRole.Police ? NpcState.CallPolice : NpcState.Cower);
                _stateTimer = 4.0f;
                if (role == NpcRole.Police && e.Kind == "gun")
                    EventBus.Publish(new CrimeReportedEvent("Public gunfire", 3, e.Position, false));
            }
        }

        private void OnWeatherChanged(WeatherChangedEvent e)
        {
            _isRaining = e.IsRaining;
            if (_isRaining && CurrentState == NpcState.Idle)
            {
                SetState(NpcState.Walk);
                _targetPos = _homePos;
            }
        }

        public void ApplyDamage(in DamageInfo info)
        {
            if (_health <= 0f) return;
            _health = Mathf.Max(0f, _health - info.Amount);
            _remembersPlayer = true;
            _memoryTimer = _config != null ? _config.memorySeconds : 60f;

            if (_health <= 0f)
            {
                SetState(NpcState.Injured);
                _stateTimer = 8.0f;
                EventBus.Publish(new CrimeReportedEvent(role == NpcRole.Police ? "Police officer attacked" : "Serious assault", role == NpcRole.Police ? 4 : 2, transform.position, role == NpcRole.Police));
            }
            else if (info.Knockdown)
            {
                SetState(NpcState.Injured);
                _stateTimer = 2.8f;
                EventBus.Publish(new CrimeReportedEvent("Street assault", role == NpcRole.Police ? 4 : 1, transform.position, role == NpcRole.Police));
            }
            else if (role == NpcRole.Police)
            {
                SetState(NpcState.CallPolice);
                _stateTimer = 3.0f;
                EventBus.Publish(new CrimeReportedEvent("Police attacked", 4, transform.position, true));
            }
            else
            {
                Vector3 away = transform.position - (info.Attacker != null ? info.Attacker.position : info.HitPoint);
                away.y = 0f;
                if (away.sqrMagnitude > 0.01f)
                    _targetPos = transform.position + away.normalized * 16f;
                SetState(NpcState.Flee);
                _stateTimer = 5.0f;
                EventBus.Publish(new CrimeReportedEvent("Assault reported", 1, transform.position, false));
            }
        }

        private void OnCollisionEnter(Collision col)
        {
            if (_bumpCooldown > 0f) return;
            _bumpCooldown = 1.5f;
            float spd = col.relativeVelocity.magnitude;
            if (spd > 5f)
            {
                SetState(NpcState.Injured);
                _stateTimer = 3.0f;
            }
            else if (spd > 1.2f)
            {
                SetState(NpcState.Cower);
                _stateTimer = 1.6f;
            }
        }

        private void Update()
        {
            if (_config == null || (QualityAndPerformanceManager.Instance != null && QualityAndPerformanceManager.Instance.IsPaused))
                return;

            float dt = Time.deltaTime;
            if (_bumpCooldown > 0f) _bumpCooldown -= dt;
            if (_remembersPlayer)
            {
                _memoryTimer -= dt;
                if (_memoryTimer <= 0f) _remembersPlayer = false;
            }

            switch (CurrentState)
            {
                case NpcState.Idle:
                case NpcState.Work:
                case NpcState.Talk:
                case NpcState.Cower:
                case NpcState.CallPolice:
                case NpcState.Injured:
                    _stateTimer -= dt;
                    if (_stateTimer <= 0f)
                    {
                        if (CurrentState == NpcState.Injured) SetState(NpcState.Recover);
                        else { SetState(NpcState.Walk); PickRoutineTarget(); }
                        _stateTimer = 1.5f;
                    }
                    break;

                case NpcState.Recover:
                    _stateTimer -= dt;
                    if (_stateTimer <= 0f) { SetState(NpcState.Walk); PickRoutineTarget(); }
                    break;

                case NpcState.Walk:
                case NpcState.Flee:
                    MoveTowardTarget(dt);
                    break;
            }

            UpdateGroundSnap();
            UpdateProceduralAnimation(dt);
        }

        private void MoveTowardTarget(float dt)
        {
            Vector3 toTarget = _targetPos - transform.position;
            toTarget.y = 0f;
            float dist = toTarget.magnitude;

            if (dist < 1.8f)
            {
                if (CurrentState == NpcState.Flee)
                {
                    SetState(NpcState.Walk);
                    PickRoutineTarget();
                }
                else
                {
                    SetState(_isRaining ? NpcState.Work : NpcState.Idle);
                    _stateTimer = Random.Range(2.5f, 6.0f);
                }
                return;
            }

            float speed = CurrentState == NpcState.Flee
                ? _config.fleeSpeed
                : (_isRaining ? _config.rainWalkSpeed : _config.walkSpeed);

            Vector3 dir = toTarget / dist;
            transform.position += dir * (speed * dt);
            transform.rotation = Quaternion.Slerp(transform.rotation, Quaternion.LookRotation(dir, Vector3.up), dt * 8f);

            // Anti-glitch stuck timer: repath after 5s
            if ((transform.position - _lastMovedPos).sqrMagnitude > 0.35f)
            {
                _lastMovedPos = transform.position;
                _stuckTimer = 0f;
            }
            else
            {
                _stuckTimer += dt;
                if (_stuckTimer >= _config.stuckRepathSeconds)
                {
                    _stuckTimer = 0f;
                    PickRoutineTarget();
                }
            }

            if (CurrentState == NpcState.Flee)
            {
                _stateTimer -= dt;
                if (_stateTimer <= 0f) { SetState(NpcState.Walk); PickRoutineTarget(); }
            }
        }

        private void PickRoutineTarget()
        {
            float hour = TimeManager.Instance != null ? TimeManager.Instance.Hour24 : 10f;
            Vector3 anchor;
            if (_isRaining || hour < 6.5f || hour >= 21f) anchor = _homePos;
            else if (hour >= 8f && hour < 13f) anchor = _workPos;
            else if (hour >= 16f && hour < 20f) anchor = _marketPos;
            else anchor = _workPos;

            Vector2 jitter = Random.insideUnitCircle * 18f;
            Vector3 dest = anchor + new Vector3(jitter.x, 0f, jitter.y);
            if (_region != null)
            {
                Vector2 c = _region.ClampToBounds(dest.x, dest.z, 18f);
                dest = new Vector3(c.x, _region.SampleHeight(c.x, c.y), c.y);
            }
            _targetPos = dest;
        }

        private void UpdateGroundSnap()
        {
            if (_region == null) return;
            float gy = _region.SampleHeight(transform.position.x, transform.position.z);
            Vector3 p = transform.position;
            p.y = gy;
            transform.position = p;
        }

        private void SetState(NpcState next) => CurrentState = next;

        private void UpdateProceduralAnimation(float dt)
        {
            if (visualRoot == null) return;
            _animTime += dt;
            float amp = 0f, freq = 0f, offsetY = 0f;
            if (CurrentState == NpcState.Walk) { amp = _isRaining ? 34f : 22f; freq = _isRaining ? 9f : 6f; }
            else if (CurrentState == NpcState.Flee) { amp = 48f; freq = 12f; }
            else if (CurrentState == NpcState.Cower) { offsetY = -0.35f; }
            else if (CurrentState == NpcState.Injured) { offsetY = -0.6f; }

            float swing = freq > 0f ? Mathf.Sin(_animTime * freq) * amp : 0f;
            float k = Mathf.Clamp01(dt * 12f);
            if (leftLeg != null) leftLeg.localRotation = Quaternion.Slerp(leftLeg.localRotation, Quaternion.Euler(swing, 0f, 0f), k);
            if (rightLeg != null) rightLeg.localRotation = Quaternion.Slerp(rightLeg.localRotation, Quaternion.Euler(-swing, 0f, 0f), k);
            if (leftArm != null) leftArm.localRotation = Quaternion.Slerp(leftArm.localRotation, Quaternion.Euler(-swing * 0.7f, 0f, 0f), k);
            if (rightArm != null) rightArm.localRotation = Quaternion.Slerp(rightArm.localRotation, Quaternion.Euler(swing * 0.7f, 0f, 0f), k);
            Vector3 lp = visualRoot.localPosition;
            lp.y = Mathf.Lerp(lp.y, offsetY, k);
            visualRoot.localPosition = lp;
        }

        private static void ApplyTint(Renderer r, Color col)
        {
            if (r == null) return;
            PropBlock.Clear();
            PropBlock.SetColor(BaseColorId, col);
            PropBlock.SetColor(ColorId, col);
            r.SetPropertyBlock(PropBlock);
        }
    }
}
