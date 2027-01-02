using System.Collections.Generic;
using UnityEngine;
using HomeTownStory.Core;
using HomeTownStory.World;

namespace HomeTownStory.Traffic
{
    /// <summary>
    /// Pools lightweight keep-left road traffic directly from TownRegionData.roads.
    /// Spawns and recycles strictly off-camera so vehicles never pop in front of the player.
    /// </summary>
    public class TrafficManager : MonoBehaviour
    {
        public static TrafficManager Instance { get; private set; }

        [SerializeField] private TrafficConfig config;
        [SerializeField] private Transform playerTransform;
        [SerializeField] private Camera mainCamera;
        [SerializeField] private Material sharedBodyMaterial;
        [SerializeField] private Material sharedDarkMaterial;

        private ObjectPool<TrafficVehicle> _pool;
        private readonly List<TrafficVehicle> _active = new List<TrafficVehicle>(24);
        private int _maxActive = 10;
        private float _spawnTimer;
        private readonly Plane[] _frustumPlanes = new Plane[6];

        private static readonly Color[] Palette =
        {
            new Color(0.88f, 0.24f, 0.24f), // Hatchback Red
            new Color(0.95f, 0.72f, 0.14f), // Auto Yellow
            new Color(0.16f, 0.62f, 0.34f), // Auto Green / Taxi
            new Color(0.94f, 0.95f, 0.96f), // White Sedan
            new Color(0.22f, 0.44f, 0.80f), // Blue Van
            new Color(0.92f, 0.48f, 0.18f)  // Saffron Pickup
        };

        public void Configure(TrafficConfig cfg, Transform player, Camera cam, Material bodyMat, Material darkMat)
        {
            config = cfg;
            playerTransform = player;
            mainCamera = cam;
            sharedBodyMaterial = bodyMat;
            sharedDarkMaterial = darkMat;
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
            if (config == null) config = ScriptableObject.CreateInstance<TrafficConfig>();
            if (mainCamera == null) mainCamera = Camera.main;
            if (QualityAndPerformanceManager.Instance != null)
                _maxActive = config.GetMaxVehicles(QualityAndPerformanceManager.Instance.CurrentPreset);

            var protoGo = BuildTrafficPrototype();
            _pool = new ObjectPool<TrafficVehicle>(protoGo.GetComponent<TrafficVehicle>(), Mathf.Min(8, _maxActive), transform);
            protoGo.SetActive(false);
        }

        private GameObject BuildTrafficPrototype()
        {
            var root = new GameObject("TrafficCar_Prototype");
            root.transform.SetParent(transform, false);
            var col = root.AddComponent<BoxCollider>();
            col.center = new Vector3(0f, 0.72f, 0f);
            col.size = new Vector3(1.75f, 1.35f, 3.65f);

            var body = MakePart("Chassis", root.transform, new Vector3(0f, 0.56f, 0f), new Vector3(1.72f, 0.62f, 3.55f), sharedBodyMaterial);
            MakePart("Cabin", root.transform, new Vector3(0f, 1.12f, -0.2f), new Vector3(1.50f, 0.52f, 1.90f), sharedBodyMaterial);
            MakePart("Wheels", root.transform, new Vector3(0f, 0.28f, 1.1f), new Vector3(1.80f, 0.52f, 0.56f), sharedDarkMaterial);
            MakePart("WheelsR", root.transform, new Vector3(0f, 0.28f, -1.1f), new Vector3(1.80f, 0.52f, 0.56f), sharedDarkMaterial);

            var hl = MakeHeadlight(root.transform, new Vector3(-0.56f, 0.62f, 1.84f));
            var hr = MakeHeadlight(root.transform, new Vector3(0.56f, 0.62f, 1.84f));

            var tv = root.AddComponent<TrafficVehicle>();
            tv.Wire(body, new[] { hl, hr });
            return root;
        }

        private Renderer MakePart(string name, Transform parent, Vector3 localPos, Vector3 scale, Material mat)
        {
            var go = GameObject.CreatePrimitive(PrimitiveType.Cube);
            go.name = name;
            Destroy(go.GetComponent<Collider>());
            go.transform.SetParent(parent, false);
            go.transform.localPosition = localPos;
            go.transform.localScale = scale;
            var r = go.GetComponent<Renderer>();
            if (mat != null) r.sharedMaterial = mat;
            return r;
        }

        private Light MakeHeadlight(Transform parent, Vector3 localPos)
        {
            var go = new GameObject("HL");
            go.transform.SetParent(parent, false);
            go.transform.localPosition = localPos;
            var l = go.AddComponent<Light>();
            l.type = LightType.Point; l.color = new Color(1f, 0.94f, 0.78f);
            l.range = 10f; l.intensity = 1.6f; l.enabled = false;
            return l;
        }

        private void Update()
        {
            if (config == null || playerTransform == null || _pool == null) return;
            if (QualityAndPerformanceManager.Instance != null && QualityAndPerformanceManager.Instance.IsPaused)
                return;

            var region = WorldChunkStreamer.Instance != null ? WorldChunkStreamer.Instance.ActiveRegion : null;
            if (region == null || region.roads == null || region.roads.Count == 0) return;

            if (mainCamera != null) GeometryUtility.CalculateFrustumPlanes(mainCamera, _frustumPlanes);
            Vector3 pPos = playerTransform.position;
            float despawnSq = config.despawnDistance * config.despawnDistance;

            // Recycle distant or permanently stuck vehicles off-camera
            for (int i = _active.Count - 1; i >= 0; i--)
            {
                var v = _active[i];
                if (v == null) { _active.RemoveAt(i); continue; }
                bool tooFar = (v.transform.position - pPos).sqrMagnitude > despawnSq;
                if ((tooFar || v.NeedsRecycle) && !IsVisibleOnCamera(v.transform.position))
                {
                    _pool.Release(v);
                    _active.RemoveAt(i);
                }
            }

            _spawnTimer += Time.deltaTime;
            if (_spawnTimer >= 1.1f && _active.Count < _maxActive)
            {
                _spawnTimer = 0f;
                TrySpawnOneOffCamera(region, pPos);
            }
        }

        private void TrySpawnOneOffCamera(TownRegionData region, Vector3 playerPos)
        {
            int roadIdx = Random.Range(0, region.roads.Count);
            var road = region.roads[roadIdx];
            if (road.points == null || road.points.Length < 2) return;

            int ptIdx = Random.Range(0, road.points.Length - 1);
            Vector2 xz = road.points[ptIdx];
            Vector3 pos = new Vector3(xz.x, region.SampleHeight(xz.x, xz.y) + 0.1f, xz.y);
            float dist = Vector3.Distance(pos, playerPos);
            if (dist < config.spawnMinDistance || dist > config.spawnMaxDistance) return;
            if (IsVisibleOnCamera(pos)) return;

            var tv = _pool.Get(pos, Quaternion.identity);
            if (tv == null) return;

            int dir = Random.value > 0.5f ? 1 : -1;
            float speed = road.tier == RoadTier.Highway ? config.highwaySpeedMps : config.cruiseSpeedMps;
            Color tint = Palette[Random.Range(0, Palette.Length)];
            tv.Launch(road.points, ptIdx, dir, speed, tint, config, region);
            _active.Add(tv);
        }

        private bool IsVisibleOnCamera(Vector3 worldPos)
        {
            if (mainCamera == null) return false;
            var b = new Bounds(worldPos + Vector3.up * 0.8f, new Vector3(2.4f, 2f, 4.2f));
            return GeometryUtility.TestPlanesAABB(_frustumPlanes, b);
        }

        private void ClearAll()
        {
            for (int i = 0; i < _active.Count; i++)
                if (_active[i] != null && _pool != null) _pool.Release(_active[i]);
            _active.Clear();
        }

        private void OnQualityChanged(QualityChangedEvent e)
        {
            if (config != null) _maxActive = config.GetMaxVehicles(e.Preset);
        }

        private void OnRegionChanged(RegionChangedEvent _) => ClearAll();

        private void OnDestroy()
        {
            if (Instance == this) Instance = null;
        }
    }
}
