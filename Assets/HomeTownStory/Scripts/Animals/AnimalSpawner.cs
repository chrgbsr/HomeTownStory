using System.Collections.Generic;
using UnityEngine;
using HomeTownStory.Core;
using HomeTownStory.Player;
using HomeTownStory.World;

namespace HomeTownStory.Animals
{
    /// <summary>
    /// Pools and spawns Section 8 city, jungle, water, and bird fauna strictly by biome distance
    /// around the player (never spawning inside view).
    /// </summary>
    public class AnimalSpawner : MonoBehaviour
    {
        public static AnimalSpawner Instance { get; private set; }

        [SerializeField] private AnimalConfig config;
        [SerializeField] private Transform playerTransform;
        [SerializeField] private PlayerController playerController;
        [SerializeField] private Material sharedAnimalMaterial;

        private ObjectPool<AnimalActor> _pool;
        private readonly List<AnimalActor> _active = new List<AnimalActor>(48);
        private int _maxActive = 24;
        private float _spawnTimer;

        private static readonly AnimalSpecies[] CitySpecies = { AnimalSpecies.StreetDog, AnimalSpecies.Cow, AnimalSpecies.Buffalo, AnimalSpecies.Goat, AnimalSpecies.Cat, AnimalSpecies.Monkey, AnimalSpecies.Camel, AnimalSpecies.Horse, AnimalSpecies.Pigeon, AnimalSpecies.Pig };
        private static readonly AnimalSpecies[] JungleSpecies = { AnimalSpecies.Leopard, AnimalSpecies.Hyena, AnimalSpecies.Jackal, AnimalSpecies.WildBoar, AnimalSpecies.Nilgai, AnimalSpecies.Langur, AnimalSpecies.SlothBear, AnimalSpecies.Peacock, AnimalSpecies.Parrot, AnimalSpecies.Snake };
        private static readonly AnimalSpecies[] WaterSpecies = { AnimalSpecies.Crocodile, AnimalSpecies.Fish };

        public void Configure(AnimalConfig cfg, Transform player, PlayerController pc, Material mat)
        {
            config = cfg; playerTransform = player; playerController = pc; sharedAnimalMaterial = mat;
        }

        private void Awake()
        {
            if (Instance != null && Instance != this) { Destroy(gameObject); return; }
            Instance = this;
        }

        private void OnEnable() => EventBus.Subscribe<QualityChangedEvent>(OnQualityChanged);
        private void OnDisable() => EventBus.Unsubscribe<QualityChangedEvent>(OnQualityChanged);

        private void Start()
        {
            if (config == null) config = ScriptableObject.CreateInstance<AnimalConfig>();
            if (QualityAndPerformanceManager.Instance != null)
                _maxActive = config.GetMaxActive(QualityAndPerformanceManager.Instance.CurrentPreset);

            var proto = new GameObject("Animal_Prototype");
            proto.transform.SetParent(transform, false);
            var col = proto.AddComponent<CapsuleCollider>();
            col.height = 1.2f; col.radius = 0.45f; col.center = new Vector3(0f, 0.6f, 0f);
            var vis = new GameObject("Visual").transform;
            vis.SetParent(proto.transform, false);
            var body = GameObject.CreatePrimitive(PrimitiveType.Cube);
            Destroy(body.GetComponent<Collider>());
            body.transform.SetParent(vis, false);
            body.transform.localPosition = new Vector3(0f, 0.5f, 0f);
            var mr = body.GetComponent<Renderer>();
            if (sharedAnimalMaterial != null) mr.sharedMaterial = sharedAnimalMaterial;

            proto.AddComponent<AnimalActor>().Wire(mr, vis);
            _pool = new ObjectPool<AnimalActor>(proto.GetComponent<AnimalActor>(), Mathf.Min(14, _maxActive), transform);
            proto.SetActive(false);
        }

        private void Update()
        {
            if (playerTransform == null || _pool == null || config == null) return;
            if (QualityAndPerformanceManager.Instance != null && QualityAndPerformanceManager.Instance.IsPaused) return;

            var region = WorldChunkStreamer.Instance != null ? WorldChunkStreamer.Instance.ActiveRegion : null;
            if (region == null) return;

            Vector3 pPos = playerTransform.position;
            float despawnSq = config.despawnDistance * config.despawnDistance;
            for (int i = _active.Count - 1; i >= 0; i--)
            {
                var a = _active[i];
                if (a == null || !a.IsAlive || (!a.IsAdoptedPet && (a.transform.position - pPos).sqrMagnitude > despawnSq))
                {
                    if (a != null) _pool.Release(a);
                    _active.RemoveAt(i);
                }
            }

            _spawnTimer += Time.deltaTime;
            if (_spawnTimer >= 1.5f && _active.Count < _maxActive)
            {
                _spawnTimer = 0f;
                SpawnOne(region, pPos);
            }
        }

        private void SpawnOne(TownRegionData region, Vector3 playerPos)
        {
            Vector2 rnd = Random.insideUnitCircle.normalized * Random.Range(config.spawnMinDistance, config.spawnMaxDistance);
            Vector2 xz = region.ClampToBounds(playerPos.x + rnd.x, playerPos.z + rnd.y, 24f);
            float distFromOrigin = xz.magnitude;
            bool nearWater = false;
            for (int i = 0; i < region.waterPatches.Count; i++)
            {
                if (Vector2.Distance(xz, region.waterPatches[i].centerXZ) < Mathf.Max(region.waterPatches[i].sizeXZ.x, region.waterPatches[i].sizeXZ.y) * 0.65f)
                {
                    nearWater = true; break;
                }
            }

            AnimalSpecies sp;
            if (nearWater) sp = WaterSpecies[Random.Range(0, WaterSpecies.Length)];
            else if (distFromOrigin > region.flatTownCoreRadiusMeters) sp = JungleSpecies[Random.Range(0, JungleSpecies.Length)];
            else sp = CitySpecies[Random.Range(0, CitySpecies.Length)];

            Vector3 pos = new Vector3(xz.x, region.SampleHeight(xz.x, xz.y), xz.y);
            var actor = _pool.Get(pos, Quaternion.identity);
            if (actor != null)
            {
                actor.Activate(sp, pos, pos, playerTransform, playerController, config, region);
                _active.Add(actor);
            }
        }

        private void OnQualityChanged(QualityChangedEvent e)
        {
            if (config != null) _maxActive = config.GetMaxActive(e.Preset);
        }

        private void OnDestroy()
        {
            if (Instance == this) Instance = null;
        }
    }
}
