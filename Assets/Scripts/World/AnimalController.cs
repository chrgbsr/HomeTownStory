using System.Collections.Generic;
using HomeTownStory.Character;
using HomeTownStory.Core;
using UnityEngine;

namespace HomeTownStory.World
{
    public enum AnimalKind
    {
        Cow,
        Goat,
        Dog
    }

    public class AnimalAgent : MonoBehaviour
    {
        public AnimalKind kind;
        public Vector3 homePosition;
        public float wanderRadius = 18f;
        public float moveSpeed = 1.6f;
        public Transform tailPivot;
        public PlayerController friendlyTarget;

        private Vector3 _target;
        private float _waitTimer;
        private float _phase;

        private void Start()
        {
            homePosition = transform.position;
            PickNextTarget();
        }

        private void Update()
        {
            _phase += Time.deltaTime * 6f;
            if (tailPivot != null)
                tailPivot.localRotation = Quaternion.Euler(0f, Mathf.Sin(_phase * (kind == AnimalKind.Dog ? 2.1f : 0.7f)) * 22f, 0f);

            // Friendly dog gently follows player when nearby!
            if (kind == AnimalKind.Dog && friendlyTarget != null)
            {
                float dp = Vector3.Distance(transform.position, friendlyTarget.transform.position);
                if (dp > 3.2f && dp < 20f)
                {
                    Vector3 toP = friendlyTarget.transform.position - transform.position; toP.y = 0f;
                    transform.position += toP.normalized * (3.6f * Time.deltaTime);
                    transform.rotation = Quaternion.Slerp(transform.rotation, Quaternion.LookRotation(toP), Time.deltaTime * 7f);
                    return;
                }
            }

            if (_waitTimer > 0f)
            {
                _waitTimer -= Time.deltaTime;
                return;
            }

            Vector3 to = _target - transform.position; to.y = 0f;
            if (to.magnitude < 1.2f)
            {
                _waitTimer = Random.Range(2f, 5f);
                PickNextTarget();
                return;
            }

            transform.position += to.normalized * (moveSpeed * Time.deltaTime);
            transform.rotation = Quaternion.Slerp(transform.rotation, Quaternion.LookRotation(to), Time.deltaTime * 4f);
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

            AnimalKind[] order = { AnimalKind.Cow, AnimalKind.Dog, AnimalKind.Goat, AnimalKind.Cow, AnimalKind.Goat, AnimalKind.Dog, AnimalKind.Cow, AnimalKind.Goat, AnimalKind.Goat, AnimalKind.Dog };
            for (int i = 0; i < order.Length; i++)
            {
                Vector3 pos = spots.Count > 0
                    ? spots[i % spots.Count] + new Vector3(Random.Range(-10f, 10f), 0f, Random.Range(-10f, 10f))
                    : new Vector3(Random.Range(-30f, 30f), 0f, Random.Range(-30f, 30f));

                var go = BuildAnimal(order[i], i, root);
                go.transform.position = pos;
                var ag = go.GetComponent<AnimalAgent>();
                ag.friendlyTarget = player;
            }
            return root;
        }

        private static GameObject BuildAnimal(AnimalKind kind, int seed, Transform parent)
        {
            var go = new GameObject($"Animal_{kind}_{seed}");
            go.transform.SetParent(parent, false);
            var ag = go.AddComponent<AnimalAgent>();
            ag.kind = kind;

            Material bodyMat, spotMat, darkMat = Palette.CreateMaterial(Palette.TireDark, 0.1f);

            if (kind == AnimalKind.Cow)
            {
                ag.moveSpeed = 1.15f; ag.wanderRadius = 16f;
                bodyMat = Palette.CreateMaterial(Palette.WallCream, 0.1f);
                spotMat = Palette.CreateMaterial(Palette.TrunkBrown, 0.1f);
                Block(go.transform, new Vector3(0f, 0.95f, 0f), new Vector3(0.85f, 0.80f, 1.75f), bodyMat);
                Block(go.transform, new Vector3(0.18f, 1.05f, 0.25f), new Vector3(0.55f, 0.45f, 0.65f), spotMat);
                Block(go.transform, new Vector3(0f, 1.15f, 1.05f), new Vector3(0.52f, 0.52f, 0.55f), bodyMat);
                Block(go.transform, new Vector3(-0.28f, 1.42f, 1.0f), new Vector3(0.10f, 0.24f, 0.10f), darkMat);
                Block(go.transform, new Vector3(0.28f, 1.42f, 1.0f), new Vector3(0.10f, 0.24f, 0.10f), darkMat);
                Legs(go.transform, 0.28f, 0.58f, 0.30f, 0.62f, 0.18f, bodyMat);
                ag.tailPivot = Tail(go.transform, new Vector3(0f, 1.05f, -0.90f), new Vector3(0.08f, 0.55f, 0.08f), spotMat);
            }
            else if (kind == AnimalKind.Goat)
            {
                ag.moveSpeed = 2.0f; ag.wanderRadius = 22f;
                bodyMat = Palette.CreateMaterial(seed % 2 == 0 ? Palette.WallCream : Palette.ShadowSlate, 0.1f);
                Block(go.transform, new Vector3(0f, 0.58f, 0f), new Vector3(0.46f, 0.46f, 0.95f), bodyMat);
                Block(go.transform, new Vector3(0f, 0.78f, 0.58f), new Vector3(0.32f, 0.34f, 0.38f), bodyMat);
                Legs(go.transform, 0.16f, 0.34f, 0.19f, 0.40f, 0.10f, bodyMat);
                ag.tailPivot = Tail(go.transform, new Vector3(0f, 0.66f, -0.50f), new Vector3(0.08f, 0.20f, 0.08f), darkMat);
            }
            else // Friendly town Dog
            {
                ag.moveSpeed = 2.5f; ag.wanderRadius = 20f;
                bodyMat = Palette.CreateMaterial(Palette.WallSandstone, 0.15f);
                Block(go.transform, new Vector3(0f, 0.48f, 0f), new Vector3(0.36f, 0.34f, 0.78f), bodyMat);
                Block(go.transform, new Vector3(0f, 0.66f, 0.46f), new Vector3(0.30f, 0.28f, 0.32f), bodyMat);
                Block(go.transform, new Vector3(0f, 0.60f, 0.66f), new Vector3(0.14f, 0.12f, 0.18f), darkMat);
                Legs(go.transform, 0.12f, 0.28f, 0.17f, 0.34f, 0.09f, bodyMat);
                ag.tailPivot = Tail(go.transform, new Vector3(0f, 0.56f, -0.42f), new Vector3(0.07f, 0.30f, 0.07f), bodyMat);
            }
            return go;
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
