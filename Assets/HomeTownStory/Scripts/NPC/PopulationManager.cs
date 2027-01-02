using System.Collections.Generic;
using UnityEngine;
using HomeTownStory.Core;
using HomeTownStory.World;

namespace HomeTownStory.NPC
{
    /// <summary>
    /// Simulates all citizens as lightweight data structs when far away and
    /// materializes pooled NpcActor rigs strictly near the player (never popping in camera view).
    /// </summary>
    public class PopulationManager : MonoBehaviour
    {
        public static PopulationManager Instance { get; private set; }

        [SerializeField] private NpcConfig config;
        [SerializeField] private Transform playerTransform;
        [SerializeField] private Camera mainCamera;
        [SerializeField] private Material sharedNpcMaterial;

        private struct CitizenRecord
        {
            public string Name;
            public NpcRole Role;
            public Color ShirtColor;
            public Color PantsColor;
            public Vector3 HomePos;
            public Vector3 WorkPos;
            public Vector3 MarketPos;
            public Vector3 SimPos;
            public bool IsMaterialized;
            public NpcActor ActiveActor;
        }

        private readonly List<CitizenRecord> _citizens = new List<CitizenRecord>(64);
        private ObjectPool<NpcActor> _pool;
        private int _maxActive = 26;
        private int _currentActive;
        private float _tickTimer;
        private Plane[] _frustumPlanes = new Plane[6];

        private static readonly string[] FictionalNames =
        {
            "Mahesh", "Sunita", "Raju", "Kavita", "Gopal", "Meena", "Dinesh", "Rekha",
            "Suresh", "Pooja", "Bhola", "Lata", "Prakash", "Savitri", "Narayan", "Kiran",
            "Shankar", "Anita", "Vikram", "Seema", "Kailash", "Geeta", "Harish", "Neha"
        };

        public void Configure(NpcConfig cfg, Transform player, Camera cam, Material npcMat)
        {
            config = cfg;
            playerTransform = player;
            mainCamera = cam;
            sharedNpcMaterial = npcMat;
        }

        private void Awake()
        {
            if (Instance != null && Instance != this) { Destroy(gameObject); return; }
            Instance = this;
        }

        private void OnEnable()
        {
            EventBus.Subscribe<QualityChangedEvent>(OnQualityChanged);
            EventBus.Subscribe<RegionChangedEvent>(OnRegionChanged);
        }

        private void OnDisable()
        {
            EventBus.Unsubscribe<QualityChangedEvent>(OnQualityChanged);
            EventBus.Unsubscribe<RegionChangedEvent>(OnRegionChanged);
        }

        private void Start()
        {
            if (config == null) config = ScriptableObject.CreateInstance<NpcConfig>();
            if (mainCamera == null) mainCamera = Camera.main;
            if (QualityAndPerformanceManager.Instance != null)
                _maxActive = config.GetMaxActive(QualityAndPerformanceManager.Instance.CurrentPreset);

            BuildPool();
            SeedCitizensForActiveRegion();
        }

        private void BuildPool()
        {
            var prefabGo = BuildNpcPrototype();
            var prefab = prefabGo.GetComponent<NpcActor>();
            _pool = new ObjectPool<NpcActor>(prefab, Mathf.Min(16, _maxActive), transform);
            prefabGo.SetActive(false);
        }

        private GameObject BuildNpcPrototype()
        {
            var root = new GameObject("NPC_Prototype");
            root.transform.SetParent(transform, false);
            var col = root.AddComponent<CapsuleCollider>();
            col.height = 1.78f; col.radius = 0.36f; col.center = new Vector3(0f, 0.89f, 0f);

            var vis = new GameObject("Visual").transform;
            vis.SetParent(root.transform, false);

            var torso = MakePart("Torso", vis, new Vector3(0f, 1.15f, 0f), new Vector3(0.52f, 0.54f, 0.28f));
            MakePart("Head", vis, new Vector3(0f, 1.62f, 0f), new Vector3(0.35f, 0.35f, 0.35f));
            var lLeg = MakePivot("LegL", vis, new Vector3(-0.14f, 0.88f, 0f));
            var legLMesh = MakePart("LegLMesh", lLeg, new Vector3(0f, -0.44f, 0f), new Vector3(0.22f, 0.88f, 0.22f));
            var rLeg = MakePivot("LegR", vis, new Vector3(0.14f, 0.88f, 0f));
            MakePart("LegRMesh", rLeg, new Vector3(0f, -0.44f, 0f), new Vector3(0.22f, 0.88f, 0.22f));
            var lArm = MakePivot("ArmL", vis, new Vector3(-0.37f, 1.40f, 0f));
            MakePart("ArmLMesh", lArm, new Vector3(0f, -0.32f, 0f), new Vector3(0.18f, 0.64f, 0.18f));
            var rArm = MakePivot("ArmR", vis, new Vector3(0.37f, 1.40f, 0f));
            MakePart("ArmRMesh", rArm, new Vector3(0f, -0.32f, 0f), new Vector3(0.18f, 0.64f, 0.18f));

            var actor = root.AddComponent<NpcActor>();
            actor.WireRig(vis, lLeg, rLeg, lArm, rArm, torso, legLMesh);
            return root;
        }

        private Transform MakePivot(string name, Transform parent, Vector3 localPos)
        {
            var t = new GameObject(name).transform;
            t.SetParent(parent, false);
            t.localPosition = localPos;
            return t;
        }

        private Renderer MakePart(string name, Transform parent, Vector3 localPos, Vector3 scale)
        {
            var go = GameObject.CreatePrimitive(PrimitiveType.Cube);
            go.name = name;
            Destroy(go.GetComponent<Collider>());
            go.transform.SetParent(parent, false);
            go.transform.localPosition = localPos;
            go.transform.localScale = scale;
            var r = go.GetComponent<Renderer>();
            if (sharedNpcMaterial != null) r.sharedMaterial = sharedNpcMaterial;
            return r;
        }

        private void SeedCitizensForActiveRegion()
        {
            RecycleAll();
            _citizens.Clear();

            var region = WorldChunkStreamer.Instance != null ? WorldChunkStreamer.Instance.ActiveRegion : null;
            if (region == null) return;

            var rng = new System.Random(202704);
            int total = config.totalSimulatedCitizens;
            for (int i = 0; i < total; i++)
            {
                var role = (NpcRole)(i % 12);
                Vector2 homeXZ = new Vector2(Mathf.Lerp(-320f, 320f, (float)rng.NextDouble()), Mathf.Lerp(-280f, 280f, (float)rng.NextDouble()));
                Vector2 workXZ = new Vector2(Mathf.Lerp(-220f, 220f, (float)rng.NextDouble()), Mathf.Lerp(-200f, 220f, (float)rng.NextDouble()));
                Vector2 marketXZ = new Vector2(Mathf.Lerp(-95f, 95f, (float)rng.NextDouble()), Mathf.Lerp(-70f, 70f, (float)rng.NextDouble()));

                Color shirt = role == NpcRole.Police
                    ? new Color(0.76f, 0.68f, 0.48f)
                    : role == NpcRole.Doctor
                        ? new Color(0.94f, 0.96f, 0.98f)
                        : Color.HSVToRGB((float)rng.NextDouble(), 0.58f, 0.84f);
                Color pants = role == NpcRole.Police
                    ? new Color(0.58f, 0.50f, 0.34f)
                    : new Color(0.18f, 0.22f, 0.30f);

                Vector3 home = new Vector3(homeXZ.x, region.SampleHeight(homeXZ.x, homeXZ.y), homeXZ.y);
                Vector3 work = new Vector3(workXZ.x, region.SampleHeight(workXZ.x, workXZ.y), workXZ.y);
                Vector3 market = new Vector3(marketXZ.x, region.SampleHeight(marketXZ.x, marketXZ.y), marketXZ.y);

                _citizens.Add(new CitizenRecord
                {
                    Name = $"{FictionalNames[i % FictionalNames.Length]} ({role})",
                    Role = role,
                    ShirtColor = shirt,
                    PantsColor = pants,
                    HomePos = home,
                    WorkPos = work,
                    MarketPos = market,
                    SimPos = market,
                    IsMaterialized = false,
                    ActiveActor = null
                });
            }
        }

        private void Update()
        {
            if (config == null || playerTransform == null || _pool == null) return;
            if (QualityAndPerformanceManager.Instance != null && QualityAndPerformanceManager.Instance.IsPaused)
                return;

            _tickTimer += Time.deltaTime;
            if (_tickTimer < config.routineTickInterval) return;
            _tickTimer = 0f;

            var region = WorldChunkStreamer.Instance != null ? WorldChunkStreamer.Instance.ActiveRegion : null;
            if (region == null) return;

            if (mainCamera != null) GeometryUtility.CalculateFrustumPlanes(mainCamera, _frustumPlanes);
            Vector3 pPos = playerTransform.position;
            float despawnSq = config.despawnDistance * config.despawnDistance;
            float spawnMaxSq = config.spawnMaxDistance * config.spawnMaxDistance;

            for (int i = 0; i < _citizens.Count; i++)
            {
                var c = _citizens[i];
                if (c.IsMaterialized && c.ActiveActor != null)
                {
                    c.SimPos = c.ActiveActor.transform.position;
                    float dSq = (c.SimPos - pPos).sqrMagnitude;
                    if (dSq > despawnSq && !IsVisibleOnCamera(c.SimPos))
                    {
                        _pool.Release(c.ActiveActor);
                        c.ActiveActor = null;
                        c.IsMaterialized = false;
                        _currentActive--;
                    }
                }
                else if (_currentActive < _maxActive)
                {
                    float dSq = (c.SimPos - pPos).sqrMagnitude;
                    if (dSq <= spawnMaxSq && !IsVisibleOnCamera(c.SimPos))
                    {
                        var actor = _pool.Get(c.SimPos, Quaternion.identity);
                        if (actor != null)
                        {
                            actor.ActivateCitizen(i, c.Name, c.Role, c.ShirtColor, c.PantsColor, c.HomePos, c.WorkPos, c.MarketPos, c.SimPos, config, region);
                            c.ActiveActor = actor;
                            c.IsMaterialized = true;
                            _currentActive++;
                        }
                    }
                }
                _citizens[i] = c;
            }
        }

        private bool IsVisibleOnCamera(Vector3 worldPos)
        {
            if (mainCamera == null) return false;
            var b = new Bounds(worldPos + Vector3.up, new Vector3(1.5f, 2f, 1.5f));
            return GeometryUtility.TestPlanesAABB(_frustumPlanes, b);
        }

        private void RecycleAll()
        {
            for (int i = 0; i < _citizens.Count; i++)
            {
                var c = _citizens[i];
                if (c.IsMaterialized && c.ActiveActor != null && _pool != null)
                    _pool.Release(c.ActiveActor);
                c.ActiveActor = null;
                c.IsMaterialized = false;
                _citizens[i] = c;
            }
            _currentActive = 0;
        }

        private void OnQualityChanged(QualityChangedEvent e)
        {
            if (config != null) _maxActive = config.GetMaxActive(e.Preset);
        }

        private void OnRegionChanged(RegionChangedEvent _) => SeedCitizensForActiveRegion();

        private void OnDestroy()
        {
            if (Instance == this) Instance = null;
        }
    }
}
