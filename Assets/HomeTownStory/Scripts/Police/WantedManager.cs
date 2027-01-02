using System.Collections.Generic;
using UnityEngine;
using HomeTownStory.Core;
using HomeTownStory.Player;
using HomeTownStory.World;

namespace HomeTownStory.Police
{
    /// <summary>
    /// Orchestrates 5-star Wanted Level, witness-only crime reporting,
    /// line-of-sight escape timers (20-90s), pooled police responders (including 5-star heli),
    /// and arrest triggers feeding the fictional FIR & Court Case system.
    /// </summary>
    public class WantedManager : MonoBehaviour
    {
        public static WantedManager Instance { get; private set; }

        [SerializeField] private WantedConfig config;
        [SerializeField] private Transform playerTransform;
        [SerializeField] private PlayerController playerController;
        [SerializeField] private Material khakiUniformMat;
        [SerializeField] private Material darkAccentMat;

        public int Stars { get; private set; }
        public bool Frozen { get; set; }
        public bool InLineOfSight { get; private set; }
        public float EscapeRemaining { get; private set; }
        public WantedConfig Config => config;

        private readonly List<PoliceUnit> _activeUnits = new List<PoliceUnit>(8);
        private GameObject _heliPatrol;
        private ObjectPool<PoliceUnit> _unitPool;
        private Vector3 _lastKnownCrimePos;
        private string _lastOffense = "Public disturbance";
        private float _spawnTimer;
        private float _hudTimer;
        private bool _arrestCooldown;

        public void Configure(WantedConfig cfg, Transform player, PlayerController pc, Material khakiMat, Material darkMat)
        {
            config = cfg;
            playerTransform = player;
            playerController = pc;
            khakiUniformMat = khakiMat;
            darkAccentMat = darkMat;
        }

        private void Awake()
        {
            if (Instance != null && Instance != this) { Destroy(gameObject); return; }
            Instance = this;
        }

        private void OnEnable()
        {
            EventBus.Subscribe<CrimeReportedEvent>(OnCrimeReported);
        }

        private void OnDisable()
        {
            EventBus.Unsubscribe<CrimeReportedEvent>(OnCrimeReported);
        }

        private void Start()
        {
            if (config == null) config = ScriptableObject.CreateInstance<WantedConfig>();
            var proto = BuildPolicePrototype();
            _unitPool = new ObjectPool<PoliceUnit>(proto.GetComponent<PoliceUnit>(), 6, transform);
            proto.SetActive(false);
            PublishState();
        }

        private GameObject BuildPolicePrototype()
        {
            var root = new GameObject("Police_Prototype");
            root.transform.SetParent(transform, false);
            var col = root.AddComponent<CapsuleCollider>();
            col.height = 1.8f; col.radius = 0.38f; col.center = new Vector3(0f, 0.9f, 0f);

            MakeBox("Torso", root.transform, new Vector3(0f, 1.15f, 0f), new Vector3(0.56f, 0.56f, 0.30f), khakiUniformMat);
            MakeBox("Head", root.transform, new Vector3(0f, 1.64f, 0f), new Vector3(0.36f, 0.36f, 0.36f), khakiUniformMat);
            MakeBox("Cap", root.transform, new Vector3(0f, 1.88f, 0f), new Vector3(0.42f, 0.14f, 0.44f), darkAccentMat);
            MakeBox("Legs", root.transform, new Vector3(0f, 0.44f, 0f), new Vector3(0.44f, 0.88f, 0.24f), darkAccentMat);

            var beaconGo = new GameObject("BeaconLight");
            beaconGo.transform.SetParent(root.transform, false);
            beaconGo.transform.localPosition = new Vector3(0f, 2.25f, 0f);
            var beacon = beaconGo.AddComponent<Light>();
            beacon.type = LightType.Point; beacon.color = Color.red; beacon.range = 8f; beacon.intensity = 2.4f;

            var pu = root.AddComponent<PoliceUnit>();
            pu.Wire(beacon);
            return root;
        }

        private void MakeBox(string name, Transform parent, Vector3 pos, Vector3 scale, Material mat)
        {
            var go = GameObject.CreatePrimitive(PrimitiveType.Cube);
            go.name = name;
            Destroy(go.GetComponent<Collider>());
            go.transform.SetParent(parent, false);
            go.transform.localPosition = pos;
            go.transform.localScale = scale;
            if (mat != null) go.GetComponent<Renderer>().sharedMaterial = mat;
        }

        private void OnCrimeReported(CrimeReportedEvent e)
        {
            if (Frozen) return;
            _lastOffense = e.OffenseType;
            _lastKnownCrimePos = e.Position;
            int minStars = e.VictimIsPolice ? Mathf.Max(Stars, 4) : Mathf.Max(Stars, e.SeverityStars);
            SetStars(Mathf.Clamp(minStars, 0, 5));
        }

        public void AddStars(int delta)
        {
            if (Frozen && delta > 0) return;
            SetStars(Mathf.Clamp(Stars + delta, 0, 5));
        }

        public void ReduceStars(int delta)
        {
            SetStars(Mathf.Clamp(Stars - Mathf.Max(0, delta), 0, 5));
        }

        public void ClearWanted()
        {
            SetStars(0);
        }

        public void SetStars(int level)
        {
            int next = Mathf.Clamp(level, 0, 5);
            Stars = next;
            if (Stars == 0)
            {
                EscapeRemaining = 0f;
                InLineOfSight = false;
                DespawnAllUnits();
                UpdateHelicopter(false);
            }
            else
            {
                InLineOfSight = true;
                EscapeRemaining = config.GetEscapeSeconds(Stars);
                UpdateHelicopter(Stars >= 5);
            }
            PublishState();
        }

        private void Update()
        {
            if (Stars <= 0 || playerTransform == null) return;
            if (QualityAndPerformanceManager.Instance != null && QualityAndPerformanceManager.Instance.IsPaused)
                return;

            float dt = Time.deltaTime;
            bool anySees = false;
            float losSq = config.lineOfSightDistance * config.lineOfSightDistance;

            for (int i = _activeUnits.Count - 1; i >= 0; i--)
            {
                var u = _activeUnits[i];
                if (u == null || !u.IsAlive)
                {
                    if (u != null) _unitPool.Release(u);
                    _activeUnits.RemoveAt(i);
                    continue;
                }
                if ((u.transform.position - playerTransform.position).sqrMagnitude <= losSq)
                {
                    anySees = true;
                    _lastKnownCrimePos = playerTransform.position;
                }
            }

            float searchR = config.GetSearchRadius(Stars);
            float distFromCrime = Vector3.Distance(playerTransform.position, _lastKnownCrimePos);
            InLineOfSight = anySees || distFromCrime <= searchR * 0.45f;

            if (InLineOfSight)
                EscapeRemaining = config.GetEscapeSeconds(Stars);
            else
            {
                EscapeRemaining -= dt;
                if (EscapeRemaining <= 0f)
                {
                    ClearWanted();
                    return;
                }
            }

            _spawnTimer += dt;
            int maxUnits = config.GetMaxUnits(Stars);
            if (_spawnTimer >= 2.2f && _activeUnits.Count < maxUnits)
            {
                _spawnTimer = 0f;
                SpawnPoliceUnit();
            }

            if (_heliPatrol != null && _heliPatrol.activeSelf)
            {
                float ang = Time.time * 0.45f;
                Vector3 orbit = playerTransform.position + new Vector3(Mathf.Cos(ang) * 34f, 26f, Mathf.Sin(ang) * 34f);
                _heliPatrol.transform.position = Vector3.Lerp(_heliPatrol.transform.position, orbit, dt * 1.8f);
                _heliPatrol.transform.LookAt(playerTransform.position + Vector3.up * 12f);
            }

            _hudTimer += dt;
            if (_hudTimer >= 0.25f) { _hudTimer = 0f; PublishState(); }
        }

        private void SpawnPoliceUnit()
        {
            if (_unitPool == null || playerTransform == null) return;
            Vector2 dir = Random.insideUnitCircle.normalized;
            float dist = Random.Range(config.spawnMinDist, config.spawnMaxDist);
            Vector3 pos = playerTransform.position + new Vector3(dir.x * dist, 0f, dir.y * dist);
            var region = WorldChunkStreamer.Instance != null ? WorldChunkStreamer.Instance.ActiveRegion : null;
            if (region != null)
            {
                Vector2 c = region.ClampToBounds(pos.x, pos.z, 18f);
                pos = new Vector3(c.x, region.SampleHeight(c.x, c.y), c.y);
            }

            var unit = _unitPool.Get(pos, Quaternion.identity);
            if (unit != null)
            {
                unit.Activate(Stars, playerTransform, playerController, config, region);
                _activeUnits.Add(unit);
            }
        }

        public void TriggerArrest()
        {
            if (_arrestCooldown || Stars <= 0) return;
            _arrestCooldown = true;

            int s = Stars;
            string fir = $"FIR-{Random.Range(1000, 9999)}";
            string sec = s <= 1 ? "HTS-104 (Disturbance)" : s == 2 ? "HTS-209 (Assault/Theft)" : s == 3 ? "HTS-318 (Firing)" : "HTS-420 (Rampage)";
            int bail = config.GetBail(s);
            int fine = config.GetFine(s);

            ClearWanted();
            TeleportToPoliceStation();
            EventBus.Publish(new PlayerArrestedEvent(fir, sec, _lastOffense, bail, fine));
            Invoke(nameof(ResetArrestCooldown), 2.5f);
        }

        private void ResetArrestCooldown() => _arrestCooldown = false;

        public void TeleportToPoliceStation()
        {
            if (playerTransform == null) return;
            Vector3 dest = new Vector3(115f, 0.5f, 200f);
            var region = WorldChunkStreamer.Instance != null ? WorldChunkStreamer.Instance.ActiveRegion : null;
            if (region != null)
            {
                for (int i = 0; i < region.landmarks.Count; i++)
                {
                    if (region.landmarks[i].category == BuildingCategory.PoliceStation)
                    {
                        Vector2 xz = region.landmarks[i].positionXZ + new Vector2(0f, -22f);
                        dest = new Vector3(xz.x, region.SampleHeight(xz.x, xz.y) + 0.5f, xz.y);
                        break;
                    }
                }
            }
            var cc = playerTransform.GetComponent<CharacterController>();
            if (cc != null) cc.enabled = false;
            playerTransform.position = dest;
            if (cc != null) cc.enabled = true;
        }

        private void UpdateHelicopter(bool active)
        {
            if (active && _heliPatrol == null)
            {
                _heliPatrol = GameObject.CreatePrimitive(PrimitiveType.Cube);
                _heliPatrol.name = "PoliceHeli_5Star";
                Destroy(_heliPatrol.GetComponent<Collider>());
                _heliPatrol.transform.localScale = new Vector3(2.8f, 1.8f, 6.2f);
                var sp = new GameObject("SpotLight");
                sp.transform.SetParent(_heliPatrol.transform, false);
                var l = sp.AddComponent<Light>();
                l.type = LightType.Spot; l.color = new Color(1f, 0.96f, 0.85f);
                l.range = 65f; l.spotAngle = 48f; l.intensity = 5f;
                sp.transform.localRotation = Quaternion.Euler(70f, 0f, 0f);
            }
            if (_heliPatrol != null) _heliPatrol.SetActive(active);
        }

        private void DespawnAllUnits()
        {
            for (int i = 0; i < _activeUnits.Count; i++)
                if (_activeUnits[i] != null && _unitPool != null) _unitPool.Release(_activeUnits[i]);
            _activeUnits.Clear();
        }

        private void PublishState()
        {
            EventBus.Publish(new WantedLevelChangedEvent(
                Stars,
                InLineOfSight,
                EscapeRemaining,
                config != null ? config.GetSearchRadius(Stars) : 0f,
                WantedConfig.GetResponseLabel(Stars)));
        }

        private void OnDestroy()
        {
            if (Instance == this) Instance = null;
        }
    }
}
