using System.Collections.Generic;
using UnityEngine;
using HomeTownStory.Core;
using HomeTownStory.World;

namespace HomeTownStory.World
{
    /// <summary>
    /// Lightweight distance-based scattering of Teak/Bamboo trees and Aravalli rocks
    /// strictly outside town roads, water bodies, and building pads.
    /// Zero per-frame allocation after initialization.
    /// </summary>
    public class WorldPropScattering : MonoBehaviour
    {
        [SerializeField] private Transform playerTransform;
        [SerializeField] private Material trunkMat;
        [SerializeField] private Material leafMat;
        [SerializeField] private Material rockMat;
        [SerializeField] private int treeCount = 120;
        [SerializeField] private int rockCount = 60;

        private readonly List<GameObject> _props = new List<GameObject>(180);
        private string _builtRegionId = string.Empty;

        public void Configure(Transform player, Material trunk, Material leaf, Material rock)
        {
            playerTransform = player;
            trunkMat = trunk;
            leafMat = leaf;
            rockMat = rock;
        }

        private void OnEnable() => EventBus.Subscribe<RegionChangedEvent>(OnRegionChanged);
        private void OnDisable() => EventBus.Unsubscribe<RegionChangedEvent>(OnRegionChanged);

        private void Start()
        {
            RebuildForActiveRegion();
        }

        private void OnRegionChanged(RegionChangedEvent _) => RebuildForActiveRegion();

        private void RebuildForActiveRegion()
        {
            var region = WorldChunkStreamer.Instance != null ? WorldChunkStreamer.Instance.ActiveRegion : null;
            if (region == null || _builtRegionId == region.regionId) return;

            ClearProps();
            _builtRegionId = region.regionId;
            var rng = new System.Random(region.regionId.GetHashCode() ^ 7445);
            float half = region.HalfWorldSize - 80f;

            for (int i = 0; i < treeCount; i++)
            {
                float x = Mathf.Lerp(-half, half, (float)rng.NextDouble());
                float z = Mathf.Lerp(-half, half, (float)rng.NextDouble());
                if (IsBlocked(region, x, z, 18f)) continue;
                float y = region.SampleHeight(x, z);
                var t = BuildTree(new Vector3(x, y, z), Mathf.Lerp(0.8f, 1.55f, (float)rng.NextDouble()));
                _props.Add(t);
            }

            for (int i = 0; i < rockCount; i++)
            {
                float x = Mathf.Lerp(-half, half, (float)rng.NextDouble());
                float z = Mathf.Lerp(-half, half, (float)rng.NextDouble());
                if (IsBlocked(region, x, z, 12f)) continue;
                float y = region.SampleHeight(x, z);
                var r = BuildRock(new Vector3(x, y, z), Mathf.Lerp(1.1f, 3.2f, (float)rng.NextDouble()));
                _props.Add(r);
            }
        }

        private static bool IsBlocked(TownRegionData r, float x, float z, float pad)
        {
            Vector2 xz = new Vector2(x, z);
            // Keep town cores clean
            if (xz.magnitude < 240f) return true;
            for (int i = 0; i < r.waterPatches.Count; i++)
            {
                var wp = r.waterPatches[i];
                if (Mathf.Abs(x - wp.centerXZ.x) < wp.sizeXZ.x * 0.55f + pad &&
                    Mathf.Abs(z - wp.centerXZ.y) < wp.sizeXZ.y * 0.55f + pad)
                    return true;
            }
            for (int i = 0; i < r.buildings.Count; i++)
            {
                var b = r.buildings[i];
                if (Mathf.Abs(x - b.centerXZ.x) < b.sizeMeters.x * 0.5f + pad &&
                    Mathf.Abs(z - b.centerXZ.y) < b.sizeMeters.z * 0.5f + pad)
                    return true;
            }
            for (int i = 0; i < r.roads.Count; i++)
            {
                var pts = r.roads[i].points;
                if (pts == null) continue;
                for (int k = 0; k < pts.Length; k++)
                {
                    if ((pts[k] - xz).sqrMagnitude < (r.roads[i].widthMeters + pad) * (r.roads[i].widthMeters + pad))
                        return true;
                }
            }
            return false;
        }

        private GameObject BuildTree(Vector3 pos, float scale)
        {
            var root = new GameObject("TeakTree");
            root.transform.SetParent(transform, false);
            root.transform.position = pos;
            root.transform.localScale = Vector3.one * scale;

            var trunk = GameObject.CreatePrimitive(PrimitiveType.Cylinder);
            Destroy(trunk.GetComponent<Collider>());
            trunk.transform.SetParent(root.transform, false);
            trunk.transform.localPosition = new Vector3(0f, 2.2f, 0f);
            trunk.transform.localScale = new Vector3(0.45f, 2.2f, 0.45f);
            if (trunkMat != null) trunk.GetComponent<Renderer>().sharedMaterial = trunkMat;
            trunk.GetComponent<Renderer>().shadowCastingMode = UnityEngine.Rendering.ShadowCastingMode.Off;

            var crown = GameObject.CreatePrimitive(PrimitiveType.Sphere);
            Destroy(crown.GetComponent<Collider>());
            crown.transform.SetParent(root.transform, false);
            crown.transform.localPosition = new Vector3(0f, 5.2f, 0f);
            crown.transform.localScale = new Vector3(3.6f, 3.0f, 3.6f);
            if (leafMat != null) crown.GetComponent<Renderer>().sharedMaterial = leafMat;
            crown.GetComponent<Renderer>().shadowCastingMode = UnityEngine.Rendering.ShadowCastingMode.Off;
            return root;
        }

        private GameObject BuildRock(Vector3 pos, float scale)
        {
            var rock = GameObject.CreatePrimitive(PrimitiveType.Cube);
            rock.name = "AravalliRock";
            Destroy(rock.GetComponent<Collider>());
            rock.transform.SetParent(transform, false);
            rock.transform.position = pos + Vector3.up * (scale * 0.25f);
            rock.transform.rotation = Quaternion.Euler(Random.Range(-15f, 15f), Random.Range(0f, 360f), Random.Range(-15f, 15f));
            rock.transform.localScale = new Vector3(scale, scale * 0.6f, scale * 0.85f);
            if (rockMat != null) rock.GetComponent<Renderer>().sharedMaterial = rockMat;
            rock.GetComponent<Renderer>().shadowCastingMode = UnityEngine.Rendering.ShadowCastingMode.Off;
            return rock;
        }

        private void ClearProps()
        {
            for (int i = 0; i < _props.Count; i++)
                if (_props[i] != null) Destroy(_props[i]);
            _props.Clear();
        }
    }
}
