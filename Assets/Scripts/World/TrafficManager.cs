using System.Collections.Generic;
using HomeTownStory.Character;
using HomeTownStory.Core;
using UnityEngine;

namespace HomeTownStory.World
{
    public enum TrafficKind { AutoRickshaw, Car, Bike }

    /// <summary>
    /// Physics-enabled NPC traffic following STRICTLY the center lanes of the wide
    /// town road grid (never drives through buildings or doors!).
    /// Reacts to crashes with sparks, metallic SFX, knockback, and damage!
    /// </summary>
    [RequireComponent(typeof(Rigidbody), typeof(BoxCollider))]
    public class TrafficAgent : MonoBehaviour
    {
        public List<Vector3> loopPoints;
        public float speed = 9.0f;
        public int index;
        public PlayerController playerRef;
        public float health = 100f;

        private Rigidbody _rb;
        private float _currentSpeed;
        private float _stunTimer;

        private void Awake()
        {
            _rb = GetComponent<Rigidbody>();
            _rb.mass = 950f;
            _rb.constraints = RigidbodyConstraints.FreezeRotationX | RigidbodyConstraints.FreezeRotationZ;
            _rb.interpolation = RigidbodyInterpolation.Interpolate;
        }

        public void TakeDamage(float dmg, Vector3 push)
        {
            health -= dmg;
            _stunTimer = 1.6f;
            _rb.constraints = RigidbodyConstraints.None;
#if UNITY_6000_0_OR_NEWER
            _rb.linearVelocity = push;
#else
            _rb.velocity = push;
#endif
            AudioManager.Instance?.PlayCrash(0.55f);
            if (health <= 0f)
            {
                // Cartoon explosion burst & respawn
                var mat = Palette.CreateMaterial(Palette.AccentMarigold, 0.5f, 0f, true);
                for (int i = 0; i < 8; i++)
                {
                    var sp = GameObject.CreatePrimitive(PrimitiveType.Cube);
                    sp.transform.position = transform.position + Vector3.up;
                    sp.transform.localScale = Vector3.one * 0.45f;
                    sp.GetComponent<Renderer>().sharedMaterial = mat;
                    var srb = sp.AddComponent<Rigidbody>();
#if UNITY_6000_0_OR_NEWER
                    srb.linearVelocity = new Vector3(Random.Range(-8f, 8f), Random.Range(5f, 11f), Random.Range(-8f, 8f));
#else
                    srb.velocity = new Vector3(Random.Range(-8f, 8f), Random.Range(5f, 11f), Random.Range(-8f, 8f));
#endif
                    Destroy(sp.GetComponent<Collider>());
                    Destroy(sp, 0.8f);
                }
                health = 100f;
                if (loopPoints != null && loopPoints.Count > 0)
                    transform.position = loopPoints[index % loopPoints.Count] + Vector3.up * 0.2f;
                _rb.constraints = RigidbodyConstraints.FreezeRotationX | RigidbodyConstraints.FreezeRotationZ;
            }
        }

        private void OnCollisionEnter(Collision collision)
        {
            if (collision.collider.name == "Ground_Base") return;
            float spd = collision.relativeVelocity.magnitude;
            if (spd > 6f)
            {
                AudioManager.Instance?.PlayCrash(Mathf.Clamp01(spd / 18f));
                _stunTimer = 0.7f;
            }
        }

        private void FixedUpdate()
        {
            if (_stunTimer > 0f)
            {
                _stunTimer -= Time.fixedDeltaTime;
                if (_stunTimer <= 0f)
                {
                    float y = transform.eulerAngles.y;
                    transform.rotation = Quaternion.Euler(0f, y, 0f);
                    _rb.constraints = RigidbodyConstraints.FreezeRotationX | RigidbodyConstraints.FreezeRotationZ;
                    _rb.angularVelocity = Vector3.zero;
                }
                return;
            }
            if (loopPoints == null || loopPoints.Count < 2) return;

            Vector3 target = loopPoints[index % loopPoints.Count];
            Vector3 to = target - transform.position; to.y = 0f;
            if (to.magnitude < 5.0f) { index = (index + 1) % loopPoints.Count; return; }

            Vector3 dir = to.normalized;
            bool blocked = false;
            if (playerRef != null)
            {
                Vector3 tp = playerRef.transform.position - transform.position; tp.y = 0f;
                if (tp.magnitude < 8.5f && Vector3.Dot(dir, tp.normalized) > 0.65f) blocked = true;
            }

            _currentSpeed = Mathf.MoveTowards(_currentSpeed, blocked ? 0f : speed, Time.fixedDeltaTime * 11f);
#if UNITY_6000_0_OR_NEWER
            _rb.linearVelocity = new Vector3(dir.x * _currentSpeed, _rb.linearVelocity.y, dir.z * _currentSpeed);
#else
            _rb.velocity = new Vector3(dir.x * _currentSpeed, _rb.velocity.y, dir.z * _currentSpeed);
#endif
            _rb.MoveRotation(Quaternion.Slerp(_rb.rotation, Quaternion.LookRotation(dir), Time.fixedDeltaTime * 5f));
        }
    }

    public static class TrafficManager
    {
        public static Transform SpawnTraffic(Transform parent, PlayerController player)
        {
            var root = new GameObject("NPCTraffic").transform;
            root.SetParent(parent, false);

            // Strictly centered inside the 10.5m–15m wide Kushalgarh Ring Roads (zero door/building collisions!)
            var ringCW = new List<Vector3>
            {
                new Vector3(-76f, 0.1f, 72f), new Vector3(76f, 0.1f, 72f),
                new Vector3(76f, 0.1f, -72f), new Vector3(-76f, 0.1f, -72f)
            };
            var ringCCW = new List<Vector3>
            {
                new Vector3(76f, 0.1f, 3.2f), new Vector3(-76f, 0.1f, 3.2f),
                new Vector3(-76f, 0.1f, 69f), new Vector3(76f, 0.1f, 69f)
            };

            TrafficKind[] kinds =
            {
                TrafficKind.AutoRickshaw, TrafficKind.Car, TrafficKind.Bike,
                TrafficKind.AutoRickshaw, TrafficKind.Car, TrafficKind.AutoRickshaw,
                TrafficKind.Bike, TrafficKind.Car
            };

            for (int i = 0; i < kinds.Length; i++)
            {
                var loop = (i % 2 == 0) ? ringCW : ringCCW;
                int startIdx = i % loop.Count;
                var go = BuildTrafficVisual(kinds[i], i, root);
                go.transform.position = loop[startIdx];
                var ag = go.AddComponent<TrafficAgent>();
                ag.loopPoints = loop;
                ag.index = (startIdx + 1) % loop.Count;
                ag.speed = kinds[i] == TrafficKind.Bike ? 11f : (kinds[i] == TrafficKind.AutoRickshaw ? 8f : 9.5f);
                ag.playerRef = player;
            }
            return root;
        }

        private static GameObject BuildTrafficVisual(TrafficKind kind, int seed, Transform parent)
        {
            var go = new GameObject($"Traffic_{kind}_{seed}");
            go.transform.SetParent(parent, false);
            var col = go.AddComponent<BoxCollider>();
            Material tireMat = Palette.CreateMaterial(Palette.TireDark, 0.1f);
            Material lightMat = Palette.CreateMaterial(Palette.HeadlightGlow, 0.5f, 0f, true);
            Material glassMat = Palette.CreateMaterial(Palette.WindowGlass, 0.7f);

            if (kind == TrafficKind.AutoRickshaw)
            {
                col.size = new Vector3(1.5f, 1.7f, 2.7f); col.center = new Vector3(0f, 0.85f, 0f);
                Block(go.transform, new Vector3(0f, 0.55f, 0f), new Vector3(1.42f, 0.70f, 2.55f), Palette.CreateMaterial(Palette.Hex("#1E7E45"), 0.3f));
                Block(go.transform, new Vector3(0f, 1.25f, -0.18f), new Vector3(1.44f, 0.72f, 2.05f), Palette.CreateMaterial(Palette.Hex("#F2C12E"), 0.35f));
                Block(go.transform, new Vector3(0f, 1.66f, -0.18f), new Vector3(1.48f, 0.16f, 2.20f), tireMat);
                Block(go.transform, new Vector3(0f, 1.15f, 0.86f), new Vector3(1.22f, 0.45f, 0.10f), glassMat);
                Block(go.transform, new Vector3(0f, 0.55f, 1.30f), new Vector3(0.32f, 0.24f, 0.10f), lightMat);
                Block(go.transform, new Vector3(0f, 0.26f, 1.05f), new Vector3(0.24f, 0.52f, 0.52f), tireMat);
                Block(go.transform, new Vector3(-0.70f, 0.26f, -0.82f), new Vector3(0.24f, 0.52f, 0.52f), tireMat);
                Block(go.transform, new Vector3(0.70f, 0.26f, -0.82f), new Vector3(0.24f, 0.52f, 0.52f), tireMat);
            }
            else if (kind == TrafficKind.Bike)
            {
                col.size = new Vector3(0.8f, 1.3f, 2.1f); col.center = new Vector3(0f, 0.65f, 0f);
                Material bm = Palette.CreateMaterial(Palette.ClothingColors[seed % Palette.ClothingColors.Length], 0.35f);
                Block(go.transform, new Vector3(0f, 0.58f, 0f), new Vector3(0.42f, 0.42f, 1.45f), bm);
                Block(go.transform, new Vector3(0f, 0.92f, 0.65f), new Vector3(0.84f, 0.10f, 0.10f), Palette.CreateMaterial(Palette.ChromeSilver, 0.6f));
                Block(go.transform, new Vector3(0f, 0.85f, 0.84f), new Vector3(0.24f, 0.20f, 0.08f), lightMat);
                Block(go.transform, new Vector3(0f, 0.30f, 0.78f), new Vector3(0.22f, 0.60f, 0.60f), tireMat);
                Block(go.transform, new Vector3(0f, 0.30f, -0.78f), new Vector3(0.24f, 0.60f, 0.60f), tireMat);
                Block(go.transform, new Vector3(0f, 1.25f, -0.10f), new Vector3(0.44f, 0.54f, 0.30f), bm);
                Block(go.transform, new Vector3(0f, 1.72f, -0.08f), new Vector3(0.36f, 0.36f, 0.36f), Palette.CreateMaterial(Palette.SkinTones[seed % Palette.SkinTones.Length], 0.15f));
            }
            else
            {
                col.size = new Vector3(1.9f, 1.4f, 3.9f); col.center = new Vector3(0f, 0.7f, 0f);
                Color[] carCols = { Palette.WallCream, Palette.CarRed, Palette.CarYellow, Palette.WallIndigo, Palette.BikeTeal };
                Material cm = Palette.CreateMaterial(carCols[seed % carCols.Length], 0.42f);
                Block(go.transform, new Vector3(0f, 0.62f, 0f), new Vector3(1.88f, 0.64f, 3.85f), cm);
                Block(go.transform, new Vector3(0f, 1.22f, -0.2f), new Vector3(1.66f, 0.62f, 2.15f), cm);
                Block(go.transform, new Vector3(0f, 1.22f, 0.88f), new Vector3(1.46f, 0.44f, 0.10f), glassMat);
                Block(go.transform, new Vector3(-0.62f, 0.66f, 1.94f), new Vector3(0.34f, 0.20f, 0.08f), lightMat);
                Block(go.transform, new Vector3(0.62f, 0.66f, 1.94f), new Vector3(0.34f, 0.20f, 0.08f), lightMat);
                Block(go.transform, new Vector3(-0.92f, 0.32f, 1.22f), new Vector3(0.28f, 0.64f, 0.64f), tireMat);
                Block(go.transform, new Vector3(0.92f, 0.32f, 1.22f), new Vector3(0.28f, 0.64f, 0.64f), tireMat);
                Block(go.transform, new Vector3(-0.92f, 0.32f, -1.22f), new Vector3(0.28f, 0.64f, 0.64f), tireMat);
                Block(go.transform, new Vector3(0.92f, 0.32f, -1.22f), new Vector3(0.28f, 0.64f, 0.64f), tireMat);
            }
            return go;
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
