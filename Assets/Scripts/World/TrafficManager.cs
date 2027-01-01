using System.Collections.Generic;
using HomeTownStory.Character;
using HomeTownStory.Core;
using UnityEngine;

namespace HomeTownStory.World
{
    public enum TrafficKind
    {
        AutoRickshaw,
        Car,
        Bike
    }

    /// <summary>
    /// Smoothly drives an NPC vehicle (Auto-Rickshaw, Car, or Bike) along wide town road lanes.
    /// Pauses safely when the player is directly ahead so traffic feels alive and fair.
    /// </summary>
    public class TrafficAgent : MonoBehaviour
    {
        public List<Vector3> loopPoints;
        public float speed = 9.5f;
        public int index;
        public PlayerController playerRef;

        private float _currentSpeed;

        private void Update()
        {
            if (loopPoints == null || loopPoints.Count < 2) return;

            Vector3 target = loopPoints[index % loopPoints.Count];
            Vector3 to = target - transform.position;
            to.y = 0f;
            float dist = to.magnitude;

            if (dist < 4.5f)
            {
                index = (index + 1) % loopPoints.Count;
                return;
            }

            Vector3 dir = to / dist;
            bool blocked = false;
            if (playerRef != null)
            {
                Vector3 toPlayer = playerRef.transform.position - transform.position;
                toPlayer.y = 0f;
                if (toPlayer.magnitude < 7.5f && Vector3.Dot(dir, toPlayer.normalized) > 0.65f)
                    blocked = true;
            }

            float targetSpd = blocked ? 0f : speed;
            _currentSpeed = Mathf.MoveTowards(_currentSpeed, targetSpd, Time.deltaTime * 10f);
            transform.position += dir * (_currentSpeed * Time.deltaTime);
            transform.rotation = Quaternion.Slerp(transform.rotation, Quaternion.LookRotation(dir), Time.deltaTime * 5f);
        }
    }

    public static class TrafficManager
    {
        public static Transform SpawnTraffic(Transform parent, PlayerController player)
        {
            var root = new GameObject("NPCTraffic").transform;
            root.SetParent(parent, false);

            // Wide rectangular central Kushalgarh driving loop + cross loop
            var outerLoop = new List<Vector3>
            {
                new Vector3(-72f, 0f, -4f),
                new Vector3(72f, 0f, -4f),
                new Vector3(72f, 0f, 68f),
                new Vector3(-72f, 0f, 68f)
            };
            var innerLoop = new List<Vector3>
            {
                new Vector3(4f, 0f, -72f),
                new Vector3(4f, 0f, 72f),
                new Vector3(-4f, 0f, 72f),
                new Vector3(-4f, 0f, -72f)
            };
            var marketLoop = new List<Vector3>
            {
                new Vector3(-110f, 0f, 4f),
                new Vector3(110f, 0f, 4f),
                new Vector3(110f, 0f, -72f),
                new Vector3(-110f, 0f, -72f)
            };

            List<Vector3>[] loops = { outerLoop, innerLoop, marketLoop };
            TrafficKind[] kinds =
            {
                TrafficKind.AutoRickshaw, TrafficKind.Car, TrafficKind.AutoRickshaw,
                TrafficKind.Bike, TrafficKind.Car, TrafficKind.AutoRickshaw,
                TrafficKind.Bike, TrafficKind.Car, TrafficKind.AutoRickshaw, TrafficKind.Bike
            };

            for (int i = 0; i < kinds.Length; i++)
            {
                var loop = loops[i % loops.Length];
                int startIdx = i % loop.Count;
                var go = BuildTrafficVisual(kinds[i], i, root);
                go.transform.position = loop[startIdx];

                var agent = go.AddComponent<TrafficAgent>();
                agent.loopPoints = loop;
                agent.index = (startIdx + 1) % loop.Count;
                agent.speed = kinds[i] == TrafficKind.Bike ? 11.5f : (kinds[i] == TrafficKind.AutoRickshaw ? 8.2f : 9.8f);
                agent.playerRef = player;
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
                // Iconic yellow-green Indian Auto-Rickshaw!
                col.size = new Vector3(1.5f, 1.7f, 2.7f); col.center = new Vector3(0f, 0.9f, 0f);
                Material greenMat = Palette.CreateMaterial(Palette.Hex("#1E7E45"), 0.3f);
                Material yellowMat = Palette.CreateMaterial(Palette.Hex("#F2C12E"), 0.35f);
                Block(go.transform, new Vector3(0f, 0.55f, 0f), new Vector3(1.42f, 0.70f, 2.55f), greenMat);
                Block(go.transform, new Vector3(0f, 1.25f, -0.18f), new Vector3(1.44f, 0.72f, 2.05f), yellowMat);
                Block(go.transform, new Vector3(0f, 1.66f, -0.18f), new Vector3(1.48f, 0.16f, 2.20f), Palette.CreateMaterial(Palette.TireDark, 0.15f));
                Block(go.transform, new Vector3(0f, 1.15f, 0.86f), new Vector3(1.22f, 0.45f, 0.10f), glassMat);
                Block(go.transform, new Vector3(0f, 0.55f, 1.30f), new Vector3(0.32f, 0.24f, 0.10f), lightMat);
                Block(go.transform, new Vector3(0f, 0.26f, 1.05f), new Vector3(0.24f, 0.52f, 0.52f), tireMat);
                Block(go.transform, new Vector3(-0.70f, 0.26f, -0.82f), new Vector3(0.24f, 0.52f, 0.52f), tireMat);
                Block(go.transform, new Vector3(0.70f, 0.26f, -0.82f), new Vector3(0.24f, 0.52f, 0.52f), tireMat);
            }
            else if (kind == TrafficKind.Bike)
            {
                col.size = new Vector3(0.8f, 1.3f, 2.1f); col.center = new Vector3(0f, 0.7f, 0f);
                Material bm = Palette.CreateMaterial(Palette.ClothingColors[seed % Palette.ClothingColors.Length], 0.35f);
                Block(go.transform, new Vector3(0f, 0.58f, 0f), new Vector3(0.42f, 0.42f, 1.45f), bm);
                Block(go.transform, new Vector3(0f, 0.92f, 0.65f), new Vector3(0.84f, 0.10f, 0.10f), Palette.CreateMaterial(Palette.ChromeSilver, 0.6f));
                Block(go.transform, new Vector3(0f, 0.85f, 0.84f), new Vector3(0.24f, 0.20f, 0.08f), lightMat);
                Block(go.transform, new Vector3(0f, 0.30f, 0.78f), new Vector3(0.22f, 0.60f, 0.60f), tireMat);
                Block(go.transform, new Vector3(0f, 0.30f, -0.78f), new Vector3(0.24f, 0.60f, 0.60f), tireMat);
                // Simple rider silhouette
                Block(go.transform, new Vector3(0f, 1.25f, -0.10f), new Vector3(0.44f, 0.54f, 0.30f), bm);
                Block(go.transform, new Vector3(0f, 1.72f, -0.08f), new Vector3(0.36f, 0.36f, 0.36f), Palette.CreateMaterial(Palette.SkinTones[seed % Palette.SkinTones.Length], 0.15f));
            }
            else
            {
                col.size = new Vector3(1.9f, 1.4f, 3.9f); col.center = new Vector3(0f, 0.75f, 0f);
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
