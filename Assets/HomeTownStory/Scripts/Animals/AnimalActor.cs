using UnityEngine;
using HomeTownStory.Combat;
using HomeTownStory.Core;
using HomeTownStory.Player;
using HomeTownStory.World;

namespace HomeTownStory.Animals
{
    /// <summary>
    /// Section 8 Animal AI:
    /// - Graze / Wander / Sleep / Alert / Flee / Stalk / Attack FSM
    /// - Herds/packs stay near their herdAnchor; predators turn active at night
    /// - Dogs & Cats can be adopted, fed, named, and toggled Follow / Stay
    /// - Zero reward & lowers respect for hitting animals; Forest-Dept case for protected wildlife
    /// </summary>
    [RequireComponent(typeof(CapsuleCollider))]
    public class AnimalActor : MonoBehaviour, IInteractable, IPoolable, IDamageable
    {
        public AnimalSpecies Species { get; private set; }
        public AnimalState CurrentState { get; private set; } = AnimalState.Wander;
        public bool IsAdoptedPet { get; private set; }
        public bool IsAlive => _health > 0f;
        public string PetName { get; private set; } = "Sheru";
        public string PromptText => IsAdoptedPet
            ? $"{PetName} ({(CurrentState == AnimalState.FollowOwner ? "STAY" : "FOLLOW")})"
            : AnimalConfig.IsAdoptablePet(Species) ? $"ADOPT {Species}" : $"PET {Species}";

        private static readonly int BaseColorId = Shader.PropertyToID("_BaseColor");
        private static readonly int ColorId = Shader.PropertyToID("_Color");
        private static readonly MaterialPropertyBlock PropBlock = new MaterialPropertyBlock();

        [SerializeField] private Renderer bodyRenderer;
        [SerializeField] private Transform visualRoot;

        private AnimalConfig _config;
        private TownRegionData _region;
        private Transform _player;
        private PlayerController _playerCtrl;
        private Vector3 _herdAnchor;
        private Vector3 _targetPos;
        private float _health = 60f;
        private float _stateTimer;
        private float _attackCooldown;
        private float _flightAlt;
        private float _animTime;
        private bool _isWater;
        private bool _isBird;

        public void Wire(Renderer body, Transform vis)
        {
            bodyRenderer = body;
            visualRoot = vis;
        }

        public void OnSpawnedFromPool()
        {
            _health = 60f;
            _stateTimer = 0f;
            _attackCooldown = 0f;
            IsAdoptedPet = false;
        }

        public void OnReturnedToPool()
        {
            _player = null;
            _playerCtrl = null;
            IsAdoptedPet = false;
        }

        public void Activate(AnimalSpecies species, Vector3 spawnPos, Vector3 herdAnchor, Transform player, PlayerController pc, AnimalConfig cfg, TownRegionData region)
        {
            Species = species;
            _herdAnchor = herdAnchor;
            _targetPos = spawnPos;
            _player = player;
            _playerCtrl = pc;
            _config = cfg;
            _region = region;
            _isBird = AnimalConfig.IsBird(species);
            _isWater = AnimalConfig.IsWaterSpecies(species);
            _flightAlt = _isBird ? Random.Range(7f, 16f) : 0f;
            _health = AnimalConfig.IsPredator(species) ? 95f : 55f;
            PetName = species == AnimalSpecies.Cat ? "Mithu" : "Sheru";

            transform.position = spawnPos + Vector3.up * _flightAlt;
            ApplySpeciesSilhouetteAndColor(species);
            CurrentState = AnimalConfig.IsPredator(species) ? AnimalState.Wander : AnimalState.Graze;
            _stateTimer = Random.Range(2f, 5f);
        }

        public void OnInteract(Transform actor)
        {
            if (AnimalConfig.IsAdoptablePet(Species))
            {
                if (!IsAdoptedPet)
                {
                    IsAdoptedPet = true;
                    CurrentState = AnimalState.FollowOwner;
                    PlayProceduralCall();
                    AudioManager.Instance?.PlayInteractionDialogue(PetName, $"{PetName} adopted! Follows and helps you now.", null);
                    EventBus.Publish(new PetStatusChangedEvent(true, PetName, Species.ToString(), true));
                }
                else
                {
                    bool nowFollow = CurrentState != AnimalState.FollowOwner;
                    CurrentState = nowFollow ? AnimalState.FollowOwner : AnimalState.StayOwner;
                    PlayProceduralCall();
                    AudioManager.Instance?.PlayInteractionDialogue(PetName, nowFollow ? $"{PetName} is following!" : $"{PetName} will stay here.", null);
                    EventBus.Publish(new PetStatusChangedEvent(true, PetName, Species.ToString(), nowFollow));
                }
            }
            else
            {
                PlayProceduralCall();
                AudioManager.Instance?.PlayInteractionDialogue(Species.ToString(), AnimalConfig.IsPredator(Species) ? "Back away slowly!" : "Gentle pat — looks happy.", null);
            }
        }

        public void ApplyDamage(in DamageInfo info)
        {
            if (_health <= 0f) return;
            _health = Mathf.Max(0f, _health - info.Amount);

            // Section 8 rule: ZERO reward & Forest-Dept case for protected wildlife
            if (AnimalConfig.IsProtectedWildlife(Species))
            {
                EventBus.Publish(new CrimeReportedEvent($"Forest Dept Case ({Species})", _config.forestDeptWantedStars, transform.position, false));
            }
            else if (AnimalConfig.IsPredator(Species))
            {
                CurrentState = AnimalState.Attack;
            }
            else
            {
                CurrentState = AnimalState.Flee;
                Vector3 away = transform.position - info.HitPoint; away.y = 0f;
                if (away.sqrMagnitude > 0.01f) _targetPos = transform.position + away.normalized * 22f;
                _stateTimer = 5f;
            }
            PlayProceduralCall();
        }

        private void Update()
        {
            if (!IsAlive || _config == null) return;
            if (QualityAndPerformanceManager.Instance != null && QualityAndPerformanceManager.Instance.IsPaused)
                return;

            float dt = Time.deltaTime;
            _animTime += dt;
            if (_attackCooldown > 0f) _attackCooldown -= dt;

            bool isNight = TimeManager.Instance != null && TimeManager.Instance.IsNight;
            float distToPlayer = _player != null ? Vector3.Distance(transform.position, _player.position) : 999f;

            // Adopted pet logic
            if (IsAdoptedPet && _player != null)
            {
                if (CurrentState == AnimalState.FollowOwner && distToPlayer > _config.petFollowDistance)
                    MoveToward(_player.position, 5.2f, dt);
                SnapHeight();
                AnimateBob(dt);
                return;
            }

            // Predator aggro (stronger/more active at night per Section 8)
            if (AnimalConfig.IsPredator(Species) && !_isWater && _player != null)
            {
                float triggerR = isNight ? _config.alertRadiusMeters * _config.predatorNightBoost : _config.alertRadiusMeters * 0.7f;
                if (distToPlayer <= 3.0f && _attackCooldown <= 0f)
                {
                    CurrentState = AnimalState.Attack;
                    _attackCooldown = 1.6f;
                    _playerCtrl?.ApplyDamage(_config.attackDamage);
                    PlayProceduralCall();
                }
                else if (distToPlayer <= triggerR)
                {
                    CurrentState = distToPlayer < 10f ? AnimalState.Attack : AnimalState.Stalk;
                    MoveToward(_player.position, isNight ? 5.6f : 4.2f, dt);
                    SnapHeight();
                    AnimateBob(dt);
                    return;
                }
            }

            if (CurrentState == AnimalState.Flee)
            {
                _stateTimer -= dt;
                MoveToward(_targetPos, 6.2f, dt);
                if (_stateTimer <= 0f) CurrentState = AnimalState.Graze;
            }
            else if (CurrentState == AnimalState.Wander || _isBird || _isWater)
            {
                if (Vector2.Distance(new Vector2(transform.position.x, transform.position.z), new Vector2(_targetPos.x, _targetPos.z)) < 2.2f || _stateTimer <= 0f)
                {
                    Vector2 j = Random.insideUnitCircle * (_isBird ? 45f : 18f);
                    _targetPos = _herdAnchor + new Vector3(j.x, 0f, j.y);
                    _stateTimer = Random.Range(4f, 9f);
                }
                _stateTimer -= dt;
                MoveToward(_targetPos, _isBird ? 6.5f : (Species == AnimalSpecies.Cow ? 1.1f : 2.4f), dt);
            }
            else
            {
                _stateTimer -= dt;
                if (_stateTimer <= 0f)
                {
                    CurrentState = Random.value > 0.35f ? AnimalState.Wander : AnimalState.Sleep;
                    _stateTimer = Random.Range(4f, 8f);
                }
            }

            SnapHeight();
            AnimateBob(dt);
        }

        private void MoveToward(Vector3 dest, float speed, float dt)
        {
            Vector3 d = dest - transform.position; d.y = 0f;
            if (d.sqrMagnitude < 0.04f) return;
            Vector3 n = d.normalized;
            transform.position += n * (speed * dt);
            transform.rotation = Quaternion.Slerp(transform.rotation, Quaternion.LookRotation(n, Vector3.up), dt * 6f);
        }

        private void SnapHeight()
        {
            if (_region == null) return;
            Vector3 p = transform.position;
            float gy = _region.SampleHeight(p.x, p.z);
            p.y = _isBird ? gy + _flightAlt : (_isWater ? -0.35f : gy);
            transform.position = p;
        }

        private void AnimateBob(float dt)
        {
            if (visualRoot == null) return;
            float bob = CurrentState == AnimalState.Sleep ? -0.15f : Mathf.Abs(Mathf.Sin(_animTime * (_isBird ? 12f : 6f))) * (_isBird ? 0.25f : 0.08f);
            visualRoot.localPosition = Vector3.Lerp(visualRoot.localPosition, new Vector3(0f, bob, 0f), dt * 10f);
        }

        private void ApplySpeciesSilhouetteAndColor(AnimalSpecies s)
        {
            if (visualRoot == null) return;
            Vector3 sc = new Vector3(0.75f, 0.75f, 1.35f);
            Color col = new Color(0.84f, 0.78f, 0.68f);

            switch (s)
            {
                case AnimalSpecies.Cow:       sc = new Vector3(0.95f, 1.15f, 1.9f); col = new Color(0.94f, 0.90f, 0.84f); break;
                case AnimalSpecies.Buffalo:   sc = new Vector3(1.1f, 1.2f, 2.0f);   col = new Color(0.20f, 0.20f, 0.22f); break;
                case AnimalSpecies.StreetDog: sc = new Vector3(0.45f, 0.55f, 0.95f);col = new Color(0.72f, 0.48f, 0.26f); break;
                case AnimalSpecies.Cat:       sc = new Vector3(0.32f, 0.36f, 0.64f);col = new Color(0.88f, 0.70f, 0.42f); break;
                case AnimalSpecies.Goat:      sc = new Vector3(0.48f, 0.66f, 0.98f);col = new Color(0.86f, 0.82f, 0.76f); break;
                case AnimalSpecies.Camel:     sc = new Vector3(0.95f, 1.95f, 2.2f); col = new Color(0.82f, 0.64f, 0.40f); break;
                case AnimalSpecies.Horse:     sc = new Vector3(0.80f, 1.50f, 2.1f); col = new Color(0.48f, 0.30f, 0.18f); break;
                case AnimalSpecies.Monkey:
                case AnimalSpecies.Langur:    sc = new Vector3(0.42f, 0.68f, 0.62f);col = s == AnimalSpecies.Langur ? new Color(0.78f, 0.78f, 0.76f) : new Color(0.62f, 0.42f, 0.26f); break;
                case AnimalSpecies.Leopard:
                case AnimalSpecies.TigerBoss: sc = new Vector3(0.82f, 0.98f, 1.85f);col = new Color(0.90f, 0.66f, 0.22f); break;
                case AnimalSpecies.Nilgai:    sc = new Vector3(0.85f, 1.35f, 1.85f);col = new Color(0.44f, 0.48f, 0.56f); break;
                case AnimalSpecies.SlothBear: sc = new Vector3(0.95f, 1.15f, 1.65f);col = new Color(0.14f, 0.14f, 0.16f); break;
                case AnimalSpecies.Crocodile: sc = new Vector3(0.68f, 0.35f, 2.6f); col = new Color(0.26f, 0.38f, 0.22f); break;
                case AnimalSpecies.Peacock:   sc = new Vector3(0.46f, 0.72f, 1.15f);col = new Color(0.12f, 0.56f, 0.64f); break;
                case AnimalSpecies.Parrot:    sc = new Vector3(0.28f, 0.22f, 0.44f);col = new Color(0.24f, 0.82f, 0.32f); break;
                case AnimalSpecies.Pigeon:    sc = new Vector3(0.26f, 0.22f, 0.40f);col = new Color(0.62f, 0.66f, 0.72f); break;
                case AnimalSpecies.Fish:      sc = new Vector3(0.24f, 0.26f, 0.56f);col = new Color(0.94f, 0.64f, 0.22f); break;
            }
            visualRoot.localScale = sc;
            if (bodyRenderer != null)
            {
                PropBlock.Clear();
                PropBlock.SetColor(BaseColorId, col);
                PropBlock.SetColor(ColorId, col);
                bodyRenderer.SetPropertyBlock(PropBlock);
            }
        }

        private void PlayProceduralCall()
        {
            if (AudioManager.Instance == null) return;
            float freq = _isBird ? 1280f : (Species == AnimalSpecies.Cow || Species == AnimalSpecies.Buffalo ? 145f : (AnimalConfig.IsPredator(Species) ? 110f : 380f));
            int sr = 16000;
            int len = sr / 3;
            var data = new float[len];
            for (int i = 0; i < len; i++)
            {
                float t = i / (float)sr;
                float u = i / (float)len;
                data[i] = Mathf.Sin(2f * Mathf.PI * (freq * (1f - u * 0.2f)) * t) * Mathf.Sin(u * Mathf.PI) * 0.35f;
            }
            var clip = AudioClip.Create($"Call_{Species}", len, 1, sr, false);
            clip.SetData(data, 0);
            AudioManager.Instance.PlayOneShot3D(clip, transform.position, 0.7f, 1f);
        }
    }
}
