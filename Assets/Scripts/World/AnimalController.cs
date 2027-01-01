using System.Collections.Generic;
using HomeTownStory.Character;
using HomeTownStory.Core;
using UnityEngine;

namespace HomeTownStory.World
{
    public enum AnimalKind { Cow, Goat, Dog }

    /// <summary>
    /// Physics-enabled farm & town animals (Cows, Goats, friendly Dogs).
    /// Reacts to player/vehicle bumps with real Rigidbody physics!
    /// </summary>
    [RequireComponent(typeof(Rigidbody), typeof(BoxCollider))]
    public class AnimalAgent : MonoBehaviour
    {
        public AnimalKind kind;
        public Vector3 homePosition;
        public float wanderRadius = 20f;
        public float moveSpeed = 1.8f;
        public Transform tailPivot;
        public PlayerController friendlyTarget;
        public bool isMissionGoat;

        private Rigidbody _rb;
        private Vector3 _target;
        private float _waitTimer;
        private float _phase;
        private float _stunTimer;
        private float _soundCooldown;

        private void Awake()
        {
            _rb = GetComponent<Rigidbody>();
            _rb.mass = kind == AnimalKind.Cow ? 320f : 42f;
            _rb.constraints = RigidbodyConstraints.FreezeRotationX | RigidbodyConstraints.FreezeRotationZ;
            var col = GetComponent<BoxCollider>();
            col.size = kind == AnimalKind.Cow ? new Vector3(0.9f, 1.3f, 1.9f) : new Vector3(0.55f, 0.85f, 1.1f);
            col.center = new Vector3(0f, col.size.y * 0.5f, 0f);
        }

        private void Start()
        {
            homePosition = transform.position;
            PickNextTarget();
        }

        public void Bump(Vector3 vel)
        {
            _stunTimer = 0.85f;
#if UNITY_6000_0_OR_NEWER
            _rb.linearVelocity = vel;
#else
            _rb.velocity = vel;
#endif
            AudioManager.Instance?.PlayCrash(0.22f);
            PlayAnimalSound();
        }

        private void PlayAnimalSound()
        {
            if (_soundCooldown > 0f) return;
            _soundCooldown = Random.Range(3.5f, 7.0f);
            if (kind == AnimalKind.Cow) AudioManager.Instance?.PlayCowMoo();
            else if (kind == AnimalKind.Dog) AudioManager.Instance?.PlayDogBark();
            else AudioManager.Instance?.PlayGoatBleat();
        }

        private void OnCollisionEnter(Collision collision)
        {
            var veh = collision.collider.GetComponentInParent<HomeTownStory.Vehicles.VehicleBase>();
            if (veh != null && veh.CurrentSpeedKmh > 12f)
            {
                Vector3 d = (transform.position - veh.transform.position).normalized + Vector3.up * 0.55f;
                Bump(d * Mathf.Clamp(veh.CurrentSpeedKmh * 0.2f, 4f, 10f));
            }
        }

        private void Update()
        {
            if (_soundCooldown > 0f) _soundCooldown -= Time.deltaTime;
            _phase += Time.deltaTime * 6f;
            if (tailPivot != null)
                tailPivot.localRotation = Quaternion.Euler(0f, Mathf.Sin(_phase * (kind == AnimalKind.Dog ? 2.4f : 0.7f)) * 22f, 0f);

            // Ambient animal vocalizations when player is nearby
            if (friendlyTarget != null && _soundCooldown <= 0f)
            {
                float distToPlayer = Vector3.Distance(transform.position, friendlyTarget.transform.position);
                if (distToPlayer < 22f && Random.value < 0.012f)
                    PlayAnimalSound();
            }

            if (_stunTimer > 0f) { _stunTimer -= Time.deltaTime; return; }

            if (isMissionGoat && friendlyTarget != null)
            {
                float d = Vector3.Distance(transform.position, friendlyTarget.transform.position);
                if (d < 2.6f)
                {
                    HomeTownStory.Systems.MissionManager.Instance?.NotifyGoatCaught();
                    isMissionGoat = false;
                }
                else if (d < 20f)
                {
                    Vector3 flee = (transform.position - friendlyTarget.transform.position); flee.y = 0f;
                    Move(flee.normalized, 4.9f);
                    return;
                }
            }

            if (kind == AnimalKind.Dog && friendlyTarget != null)
            {
                float dp = Vector3.Distance(transform.position, friendlyTarget.transform.position);
                if (dp > 3.2f && dp < 24f)
                {
                    Vector3 toP = friendlyTarget.transform.position - transform.position; toP.y = 0f;
                    Move(toP.normalized, 4.0f);
                    return;
                }
            }

            if (_waitTimer > 0f) { _waitTimer -= Time.deltaTime; return; }
            Vector3 to = _target - transform.position; to.y = 0f;
            if (to.magnitude < 1.5f) { _waitTimer = Random.Range(2f, 5f); PickNextTarget(); return; }
            Move(to.normalized, moveSpeed);
        }

        private void Move(Vector3 dir, float spd)
        {
#if UNITY_6000_0_OR_NEWER
            _rb.linearVelocity = new Vector3(dir.x * spd, _rb.linearVelocity.y, dir.z * spd);
#else
            _rb.velocity = new Vector3(dir.x * spd, _rb.velocity.y, dir.z * spd);
#endif
            transform.rotation = Quaternion.Slerp(transform.rotation, Quaternion.LookRotation(dir), Time.deltaTime * 5f);
        }

        private void PickNextTarget()
        {
            Vector2 r = Random.insideUnitCircle * wanderRadius;
            _target = homePosition + new Vector3(r.x, 0f, r.y);
        }
    }

    public static class AnimalSpawner
    {
        public static Transform SpawnAnimals(Transform parent, List<Vector3> spots, PlayerController player)
        {
            var root = new GameObject("TownAnimals").transform;
            root.SetParent(parent, false);
            AnimalKind[] order = { AnimalKind.Cow, AnimalKind.Dog, AnimalKind.Goat, AnimalKind.Cow, AnimalKind.Goat, AnimalKind.Dog, AnimalKind.Cow, AnimalKind.Goat, AnimalKind.Dog, AnimalKind.Goat };
            for (int i = 0; i < order.Length; i++)
            {
                Vector3 pos = spots.Count > 0
                    ? spots[i % spots.Count] + new Vector3(Random.Range(-10f, 10f), 0.1f, Random.Range(-10f, 10f))
                    : new Vector3(Random.Range(-30f, 30f), 0.1f, Random.Range(-30f, 30f));
                SpawnOne(root, order[i], pos, player, i);
            }
            return root;
        }

        public static AnimalAgent SpawnOne(Transform parent, AnimalKind kind, Vector3 pos, PlayerController player, int seed)
        {
            var go = new GameObject($"Animal_{kind}_{seed}");
            go.transform.SetParent(parent, false);
            go.transform.position = pos;
            var ag = go.AddComponent<AnimalAgent>();
            ag.kind = kind;
            ag.friendlyTarget = player;

            Material bodyMat, spotMat, darkMat = Palette.CreateMaterial(Palette.TireDark, 0.1f);
            if (kind == AnimalKind.Cow)
            {
                ag.moveSpeed = 1.2f; ag.wanderRadius = 16f;
                bodyMat = Palette.CreateMaterial(Palette.WallCream, 0.1f);
                spotMat = Palette.CreateMaterial(Palette.TrunkBrown, 0.1f);
                Block(go.transform, new Vector3(0f, 0.95f, 0f), new Vector3(0.85f, 0.80f, 1.75f), bodyMat);
                Block(go.transform, new Vector3(0.18f, 1.05f, 0.25f), new Vector3(0.55f, 0.45f, 0.65f), spotMat);
                Block(go.transform, new Vector3(0f, 1.15f, 1.05f), new Vector3(0.52f, 0.52f, 0.55f), bodyMat);
                Legs(go.transform, 0.28f, 0.58f, 0.30f, 0.62f, 0.18f, bodyMat);
                ag.tailPivot = Tail(go.transform, new Vector3(0f, 1.05f, -0.90f), new Vector3(0.08f, 0.55f, 0.08f), spotMat);
            }
            else if (kind == AnimalKind.Goat)
            {
                ag.moveSpeed = 2.1f; ag.wanderRadius = 22f;
                bodyMat = Palette.CreateMaterial(seed % 2 == 0 ? Palette.WallCream : Palette.ShadowSlate, 0.1f);
                Block(go.transform, new Vector3(0f, 0.58f, 0f), new Vector3(0.46f, 0.46f, 0.95f), bodyMat);
                Block(go.transform, new Vector3(0f, 0.78f, 0.58f), new Vector3(0.32f, 0.34f, 0.38f), bodyMat);
                Legs(go.transform, 0.16f, 0.34f, 0.19f, 0.40f, 0.10f, bodyMat);
                ag.tailPivot = Tail(go.transform, new Vector3(0f, 0.66f, -0.50f), new Vector3(0.08f, 0.20f, 0.08f), darkMat);
            }
            else
            {
                ag.moveSpeed = 2.6f; ag.wanderRadius = 20f;
                bodyMat = Palette.CreateMaterial(Palette.WallSandstone, 0.15f);
                Block(go.transform, new Vector3(0f, 0.48f, 0f), new Vector3(0.36f, 0.34f, 0.78f), bodyMat);
                Block(go.transform, new Vector3(0f, 0.66f, 0.46f), new Vector3(0.30f, 0.28f, 0.32f), bodyMat);
                Block(go.transform, new Vector3(0f, 0.60f, 0.66f), new Vector3(0.14f, 0.12f, 0.18f), darkMat);
                Legs(go.transform, 0.12f, 0.28f, 0.17f, 0.34f, 0.09f, bodyMat);
                ag.tailPivot = Tail(go.transform, new Vector3(0f, 0.56f, -0.42f), new Vector3(0.07f, 0.30f, 0.07f), bodyMat);
            }
            return ag;
        }

        private static void Legs(Transform p, float x, float z, float hHalf, float h, float w, Material m)
        {
            Block(p, new Vector3(-x, hHalf, z), new Vector3(w, h, w), m);
            Block(p, new Vector3(x, hHalf, z), new Vector3(w, h, w), m);
            Block(p, new Vector3(-x, hHalf, -z), new Vector3(w, h, w), m);
            Block(p, new Vector3(x, hHalf, -z), new Vector3(w, h, w), m);
        }

        private static Transform Tail(Transform p, Vector3 pos, Vector3 scale, Material m)
        {
            var pivot = new GameObject("Tail").transform;
            pivot.SetParent(p, false);
            pivot.localPosition = pos;
            Block(pivot, new Vector3(0f, -scale.y * 0.4f, -0.05f), scale, m);
            return pivot;
        }

        private static void Block(Transform parent, Vector3 pos, Vector3 scale, Material mat)
        {
            var c = GameObject.CreatePrimitive(PrimitiveType.Cube);
            c.transform.SetParent(parent, false);
            c.transform.localPosition = pos;
            c.transform.localScale = scale;
            c.GetComponent<Renderer>().sharedMaterial = mat;
            Object.Destroy(c.GetComponent<Collider>());
        }
    }
}
