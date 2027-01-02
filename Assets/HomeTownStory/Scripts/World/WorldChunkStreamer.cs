using System.Collections.Generic;
using UnityEngine;
using HomeTownStory.Core;

namespace HomeTownStory.World
{
    /// <summary>
    /// Streams 200m chunks around the player (max 1 chunk built per frame for zero hitching),
    /// tracks active TownRegionData (no town names hard-coded), updates FogOfWar,
    /// and owns the GPS waypoint + road-snapped route line.
    /// </summary>
    public class WorldChunkStreamer : MonoBehaviour
    {
        public static WorldChunkStreamer Instance { get; private set; }

        [Header("Data & Config")]
        [SerializeField] private TownRegionData activeRegion;
        [SerializeField] private WorldStreamingConfig config;
        [SerializeField] private Transform trackedTarget;
        [SerializeField] private WorldFogOfWar fogOfWar;

        [Header("Shared Persistent Materials (URP)")]
        [SerializeField] private Material terrainMaterial;
        [SerializeField] private Material asphaltMaterial;
        [SerializeField] private Material dirtMaterial;
        [SerializeField] private Material buildingMaterial;
        [SerializeField] private Material roofTrimMaterial;
        [SerializeField] private Material waterMaterial;

        public TownRegionData ActiveRegion => activeRegion;
        public WorldStreamingConfig Config => config;
        public WorldFogOfWar FogOfWar => fogOfWar;
        public bool HasWaypoint { get; private set; }
        public Vector3 WaypointWorldPos { get; private set; }
        public string WaypointLabel { get; private set; } = string.Empty;
        public float WaypointDistanceMeters { get; private set; }
        public IReadOnlyList<Vector2> ActiveRouteXZ => _routePathXZ;
        public int LoadedChunkCount => _loadedChunks.Count;

        private readonly Dictionary<Vector2Int, WorldChunk> _loadedChunks = new Dictionary<Vector2Int, WorldChunk>(49);
        private readonly List<Vector2Int> _toBuild = new List<Vector2Int>(25);
        private readonly List<Vector2Int> _toUnload = new List<Vector2Int>(25);
        private readonly List<Vector2> _routePathXZ = new List<Vector2>(64);
        private readonly GpsRouteSolver _routeSolver = new GpsRouteSolver();

        private WorldSharedMaterials _sharedMats;
        private Vector2Int _lastCenterChunk = new Vector2Int(-999, -999);
        private int _currentLoadRadius = 2;
        private float _streamTimer;
        private float _routeRefreshTimer;

        public void Configure(
            TownRegionData region,
            WorldStreamingConfig cfg,
            Transform target,
            WorldFogOfWar fog,
            Material terrainMat,
            Material asphaltMat,
            Material dirtMat,
            Material buildingMat,
            Material roofTrimMat,
            Material waterMat)
        {
            activeRegion = region;
            config = cfg;
            trackedTarget = target;
            fogOfWar = fog;
            terrainMaterial = terrainMat;
            asphaltMaterial = asphaltMat;
            dirtMaterial = dirtMat;
            buildingMaterial = buildingMat;
            roofTrimMaterial = roofTrimMat;
            waterMaterial = waterMat;
        }

        private void Awake()
        {
            if (Instance != null && Instance != this) { Destroy(gameObject); return; }
            Instance = this;
        }

        private void OnEnable()
        {
            EventBus.Subscribe<QualityChangedEvent>(OnQualityChanged);
        }

        private void OnDisable()
        {
            EventBus.Unsubscribe<QualityChangedEvent>(OnQualityChanged);
        }

        private void Start()
        {
            if (config == null) config = ScriptableObject.CreateInstance<WorldStreamingConfig>();
            _sharedMats = new WorldSharedMaterials
            {
                Terrain = terrainMaterial,
                Asphalt = asphaltMaterial,
                Dirt = dirtMaterial,
                Building = buildingMaterial,
                RoofTrim = roofTrimMaterial,
                Water = waterMaterial
            };

            if (QualityAndPerformanceManager.Instance != null)
                _currentLoadRadius = config.GetLoadRadius(QualityAndPerformanceManager.Instance.CurrentPreset);
            else
                _currentLoadRadius = config.highLoadRadiusChunks;

            if (activeRegion != null)
                LoadRegion(activeRegion);
        }

        public void LoadRegion(TownRegionData region)
        {
            if (region == null) return;
            ClearAllChunks();
            ClearWaypoint();

            activeRegion = region;
            _lastCenterChunk = new Vector2Int(-999, -999);
            _routeSolver.BuildGraph(region);

            if (fogOfWar != null)
                fogOfWar.Initialize(config.fogGridResolution);

            if (trackedTarget != null)
            {
                Vector2Int spawnChunk = region.WorldToChunkCoord(trackedTarget.position.x, trackedTarget.position.z);
                // Immediately build the immediate 3x3 ring around spawn so player never falls through empty air
                BuildImmediateRing(spawnChunk, 1);
                _lastCenterChunk = spawnChunk;
                if (fogOfWar != null)
                    fogOfWar.RevealAround(region, trackedTarget.position, config.fogRevealRadiusMeters);
            }

            EventBus.Publish(new RegionChangedEvent(region.regionId, region.displayName, region.attributionCredit));
            PublishStats();
        }

        private void BuildImmediateRing(Vector2Int center, int radius)
        {
            int maxIdx = activeRegion.ChunkCountPerAxis - 1;
            for (int dz = -radius; dz <= radius; dz++)
            {
                for (int dx = -radius; dx <= radius; dx++)
                {
                    int cx = center.x + dx;
                    int cz = center.y + dz;
                    if (cx < 0 || cx > maxIdx || cz < 0 || cz > maxIdx) continue;
                    var coord = new Vector2Int(cx, cz);
                    if (!_loadedChunks.ContainsKey(coord))
                        BuildSingleChunk(coord);
                }
            }
        }

        private void Update()
        {
            if (activeRegion == null || trackedTarget == null) return;
            float dt = Time.deltaTime;

            EnforceWorldBounds();

            _streamTimer += dt;
            if (_streamTimer >= config.streamCheckInterval)
            {
                _streamTimer = 0f;
                RefreshChunkQueue();
                if (fogOfWar != null)
                    fogOfWar.RevealAround(activeRegion, trackedTarget.position, config.fogRevealRadiusMeters);
            }

            // Build queued chunks smoothly (budgeted per frame to avoid streaming hitches)
            int builtThisFrame = 0;
            while (_toBuild.Count > 0 && builtThisFrame < config.maxChunksBuiltPerFrame)
            {
                Vector2Int next = _toBuild[0];
                _toBuild.RemoveAt(0);
                if (!_loadedChunks.ContainsKey(next))
                {
                    BuildSingleChunk(next);
                    builtThisFrame++;
                    PublishStats();
                }
            }

            // Refresh GPS route periodically while moving
            if (HasWaypoint)
            {
                _routeRefreshTimer += dt;
                if (_routeRefreshTimer >= 0.45f)
                {
                    _routeRefreshTimer = 0f;
                    float dist = _routeSolver.SolveRoute(trackedTarget.position, WaypointWorldPos, _routePathXZ);
                    WaypointDistanceMeters = dist;
                    float directDist = Vector2.Distance(
                        new Vector2(trackedTarget.position.x, trackedTarget.position.z),
                        new Vector2(WaypointWorldPos.x, WaypointWorldPos.z));
                    if (directDist <= config.waypointClearDistanceMeters)
                    {
                        ClearWaypoint();
                    }
                    else
                    {
                        EventBus.Publish(new WaypointChangedEvent(true, WaypointWorldPos, WaypointLabel, WaypointDistanceMeters));
                    }
                }
            }
        }

        private void EnforceWorldBounds()
        {
            Transform activeActor = trackedTarget.parent != null ? trackedTarget.root : trackedTarget;
            Vector3 p = activeActor.position;
            if (activeRegion.IsInsideBounds(p.x, p.z, config.outOfBoundsMargin)) return;

            Vector2 clamped = activeRegion.ClampToBounds(p.x, p.z, config.outOfBoundsMargin + 2f);
            float safeY = activeRegion.SampleHeight(clamped.x, clamped.y) + 1.2f;
            var rb = activeActor.GetComponent<Rigidbody>();
            if (rb != null)
            {
                rb.linearVelocity = Vector3.zero;
                rb.angularVelocity = Vector3.zero;
                activeActor.position = new Vector3(clamped.x, safeY, clamped.y);
            }
            else
            {
                var cc = activeActor.GetComponent<CharacterController>();
                if (cc != null) cc.enabled = false;
                activeActor.position = new Vector3(clamped.x, safeY, clamped.y);
                if (cc != null) cc.enabled = true;
            }
            EventBus.Publish(new PlayerSafeResetEvent("Reached town boundary."));
        }

        private void RefreshChunkQueue()
        {
            Vector2Int center = activeRegion.WorldToChunkCoord(trackedTarget.position.x, trackedTarget.position.z);
            int maxIdx = activeRegion.ChunkCountPerAxis - 1;
            int unloadRadius = _currentLoadRadius + config.unloadHysteresisChunks;

            if (center != _lastCenterChunk)
            {
                _lastCenterChunk = center;
                _toBuild.Clear();

                for (int dz = -_currentLoadRadius; dz <= _currentLoadRadius; dz++)
                {
                    for (int dx = -_currentLoadRadius; dx <= _currentLoadRadius; dx++)
                    {
                        int cx = center.x + dx;
                        int cz = center.y + dz;
                        if (cx < 0 || cx > maxIdx || cz < 0 || cz > maxIdx) continue;
                        var coord = new Vector2Int(cx, cz);
                        if (!_loadedChunks.ContainsKey(coord))
                            _toBuild.Add(coord);
                    }
                }

                // Build nearest chunks first
                _toBuild.Sort((a, b) =>
                {
                    int da = (a.x - center.x) * (a.x - center.x) + (a.y - center.y) * (a.y - center.y);
                    int db = (b.x - center.x) * (b.x - center.x) + (b.y - center.y) * (b.y - center.y);
                    return da.CompareTo(db);
                });
                PublishStats();
            }

            _toUnload.Clear();
            foreach (var kv in _loadedChunks)
            {
                int dx = Mathf.Abs(kv.Key.x - center.x);
                int dz = Mathf.Abs(kv.Key.y - center.y);
                if (dx > unloadRadius || dz > unloadRadius)
                    _toUnload.Add(kv.Key);
            }

            if (_toUnload.Count > 0)
            {
                for (int i = 0; i < _toUnload.Count; i++)
                {
                    var key = _toUnload[i];
                    if (_loadedChunks.TryGetValue(key, out var chunk) && chunk != null)
                        Destroy(chunk.gameObject);
                    _loadedChunks.Remove(key);
                }
                PublishStats();
            }
        }

        private void BuildSingleChunk(Vector2Int coord)
        {
            var go = new GameObject($"Chunk_{coord.x}_{coord.y}");
            go.transform.SetParent(transform, false);
            var chunk = go.AddComponent<WorldChunk>();
            chunk.Build(coord, activeRegion, config, in _sharedMats);
            _loadedChunks[coord] = chunk;
        }

        private void ClearAllChunks()
        {
            foreach (var kv in _loadedChunks)
            {
                if (kv.Value != null) Destroy(kv.Value.gameObject);
            }
            _loadedChunks.Clear();
            _toBuild.Clear();
            _toUnload.Clear();
        }

        public void SetWaypoint(Vector2 worldXZ, string label = "Waypoint")
        {
            if (activeRegion == null) return;
            Vector2 clamped = activeRegion.ClampToBounds(worldXZ.x, worldXZ.y, 4f);
            float y = activeRegion.SampleHeight(clamped.x, clamped.y);
            HasWaypoint = true;
            WaypointWorldPos = new Vector3(clamped.x, y, clamped.y);
            WaypointLabel = string.IsNullOrEmpty(label) ? "Waypoint" : label;

            if (trackedTarget != null)
                WaypointDistanceMeters = _routeSolver.SolveRoute(trackedTarget.position, WaypointWorldPos, _routePathXZ);
            else
                WaypointDistanceMeters = 0f;

            EventBus.Publish(new WaypointChangedEvent(true, WaypointWorldPos, WaypointLabel, WaypointDistanceMeters));
        }

        public void ClearWaypoint()
        {
            HasWaypoint = false;
            WaypointLabel = string.Empty;
            WaypointDistanceMeters = 0f;
            _routePathXZ.Clear();
            EventBus.Publish(new WaypointChangedEvent(false, Vector3.zero, string.Empty, 0f));
        }

        public void SetTrackedTarget(Transform target)
        {
            trackedTarget = target;
            if (activeRegion != null && target != null)
                _lastCenterChunk = new Vector2Int(-999, -999);
        }

        private void OnQualityChanged(QualityChangedEvent e)
        {
            if (config == null) return;
            _currentLoadRadius = config.GetLoadRadius(e.Preset);
            _lastCenterChunk = new Vector2Int(-999, -999);
        }

        private void PublishStats()
        {
            if (activeRegion == null) return;
            int total = activeRegion.ChunkCountPerAxis * activeRegion.ChunkCountPerAxis;
            EventBus.Publish(new ChunkStreamStatsEvent(_loadedChunks.Count, total, _lastCenterChunk.x, _lastCenterChunk.y));
        }
    }
}
