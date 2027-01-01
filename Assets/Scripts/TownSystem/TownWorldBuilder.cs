using System.Collections.Generic;
using HomeTownStory.Core;
using UnityEngine;

namespace HomeTownStory.TownSystem
{
    /// <summary>
    /// Procedurally constructs the blocky voxel/low-poly town geometry from any TownPackData.
    /// Zero hard-coded town names or positions; uses shared Palette materials for Android performance.
    /// </summary>
    public class TownWorldBuilder : MonoBehaviour
    {
        private Transform _worldRoot;
        private readonly Dictionary<Color, Material> _matCache = new Dictionary<Color, Material>();

        public Transform BuildWorld(TownPackData pack)
        {
            if (_worldRoot != null)
                Destroy(_worldRoot.gameObject);

            _worldRoot = new GameObject($"TownWorld_{pack.townId}").transform;
            _worldRoot.SetParent(transform, false);

            SetupLightingAndSky();
            BuildGround(pack);
            BuildRoads(pack);
            BuildWaterBodies(pack);
            BuildBuildings(pack);
            BuildTrees(pack);

            return _worldRoot;
        }

        private Material GetMat(Color color, float smoothness = 0.12f, bool emissive = false)
        {
            if (!emissive && _matCache.TryGetValue(color, out Material existing))
                return existing;
            var mat = Palette.CreateMaterial(color, smoothness, 0f, emissive);
            if (!emissive) _matCache[color] = mat;
            return mat;
        }

        private void SetupLightingAndSky()
        {
            RenderSettings.skybox = Palette.CreateSkyMaterial();
            RenderSettings.ambientMode = UnityEngine.Rendering.AmbientMode.Trilight;
            RenderSettings.ambientSkyColor = Palette.SkyTop * 0.85f;
            RenderSettings.ambientEquatorColor = Palette.SkyHorizon * 0.8f;
            RenderSettings.ambientGroundColor = Palette.ShadowSlate * 0.65f;
            RenderSettings.fog = true;
            RenderSettings.fogMode = FogMode.Linear;
            RenderSettings.fogColor = Palette.SkyHorizon;
            RenderSettings.fogStartDistance = 65f;
            RenderSettings.fogEndDistance = 180f;

            var sunGo = GameObject.Find("SunLight_Directional");
            if (sunGo == null)
            {
                sunGo = new GameObject("SunLight_Directional");
                var light = sunGo.AddComponent<Light>();
                light.type = LightType.Directional;
                light.color = Palette.SunWarm;
                light.intensity = 1.35f;
                light.shadows = LightShadows.Soft;
                sunGo.transform.rotation = Quaternion.Euler(42f, -35f, 0f);
            }
        }

        private void BuildGround(TownPackData pack)
        {
            float sx = Mathf.Max(80f, pack.groundSizeXZ.x);
            float sz = Mathf.Max(80f, pack.groundSizeXZ.y);

            var ground = GameObject.CreatePrimitive(PrimitiveType.Cube);
            ground.name = "Ground_Base";
            ground.transform.SetParent(_worldRoot, false);
            ground.transform.position = new Vector3(0f, -0.5f, 0f);
            ground.transform.localScale = new Vector3(sx, 1f, sz);
            ground.GetComponent<Renderer>().sharedMaterial = GetMat(Palette.GroundDust, 0.05f);
            ground.isStatic = true;

            // Subtle grass courtyard pads near town edge for colour break
            for (int i = 0; i < 4; i++)
            {
                var patch = GameObject.CreatePrimitive(PrimitiveType.Cube);
                patch.name = $"GrassPatch_{i}";
                patch.transform.SetParent(_worldRoot, false);
                float ox = (i % 2 == 0 ? -1f : 1f) * (sx * 0.28f);
                float oz = (i < 2 ? -1f : 1f) * (sz * 0.28f);
                patch.transform.position = new Vector3(ox, 0.01f, oz);
                patch.transform.localScale = new Vector3(26f, 0.04f, 22f);
                patch.GetComponent<Renderer>().sharedMaterial = GetMat(Palette.GrassPatch, 0.05f);
                Destroy(patch.GetComponent<Collider>());
                patch.isStatic = true;
            }
        }

        private void BuildRoads(TownPackData pack)
        {
            var roadsParent = new GameObject("Roads").transform;
            roadsParent.SetParent(_worldRoot, false);

            Material asphaltMat = GetMat(Palette.RoadAsphalt, 0.1f);
            Material stripeMat = GetMat(Palette.RoadStripe, 0.2f);
            Material curbMat = GetMat(Palette.SidewalkStone, 0.08f);

            int rIdx = 0;
            foreach (var road in pack.roads)
            {
                if (road.pointsXZ == null || road.pointsXZ.Count < 2) continue;

                for (int i = 0; i < road.pointsXZ.Count - 1; i++)
                {
                    Vector2 a = road.pointsXZ[i];
                    Vector2 b = road.pointsXZ[i + 1];
                    Vector2 diff = b - a;
                    float len = diff.magnitude;
                    if (len < 0.5f) continue;

                    Vector3 mid = new Vector3((a.x + b.x) * 0.5f, 0.04f, (a.y + b.y) * 0.5f);
                    float angleY = Mathf.Atan2(diff.x, diff.y) * Mathf.Rad2Deg;

                    var seg = GameObject.CreatePrimitive(PrimitiveType.Cube);
                    seg.name = $"Road_{rIdx}_{i}_{road.roadName}";
                    seg.transform.SetParent(roadsParent, false);
                    seg.transform.position = mid;
                    seg.transform.rotation = Quaternion.Euler(0f, angleY, 0f);
                    seg.transform.localScale = new Vector3(road.width, 0.08f, len + road.width * 0.4f);
                    seg.GetComponent<Renderer>().sharedMaterial = asphaltMat;
                    seg.isStatic = true;

                    // Sidewalk curb bed slightly wider underneath
                    var curb = GameObject.CreatePrimitive(PrimitiveType.Cube);
                    curb.name = $"Curb_{rIdx}_{i}";
                    curb.transform.SetParent(roadsParent, false);
                    curb.transform.position = new Vector3(mid.x, 0.02f, mid.z);
                    curb.transform.rotation = seg.transform.rotation;
                    curb.transform.localScale = new Vector3(road.width + 2.2f, 0.05f, len + road.width * 0.55f);
                    curb.GetComponent<Renderer>().sharedMaterial = curbMat;
                    Destroy(curb.GetComponent<Collider>());
                    curb.isStatic = true;

                    // Dashed lane stripe for main roads
                    if (road.isMainRoad && len >= 4f)
                    {
                        int dashes = Mathf.Max(1, Mathf.FloorToInt(len / 5f));
                        for (int d = 0; d < dashes; d++)
                        {
                            float t = (d + 0.5f) / dashes;
                            Vector2 p = Vector2.Lerp(a, b, t);
                            var dash = GameObject.CreatePrimitive(PrimitiveType.Cube);
                            dash.name = "Stripe";
                            dash.transform.SetParent(roadsParent, false);
                            dash.transform.position = new Vector3(p.x, 0.095f, p.y);
                            dash.transform.rotation = seg.transform.rotation;
                            dash.transform.localScale = new Vector3(0.28f, 0.02f, 2.2f);
                            dash.GetComponent<Renderer>().sharedMaterial = stripeMat;
                            Destroy(dash.GetComponent<Collider>());
                            dash.isStatic = true;
                        }
                    }
                }
                rIdx++;
            }
        }

        private void BuildWaterBodies(TownPackData pack)
        {
            if (pack.waterBodies == null || pack.waterBodies.Count == 0) return;
            var waterParent = new GameObject("WaterBodies").transform;
            waterParent.SetParent(_worldRoot, false);
            Material waterMat = GetMat(Palette.WaterPond, 0.72f);

            foreach (var wb in pack.waterBodies)
            {
                Vector2 center = wb.centerXZ;
                Vector2 size = wb.fallbackSizeXZ;

                if (wb.polygonXZ != null && wb.polygonXZ.Count >= 3)
                {
                    float minX = float.MaxValue, maxX = float.MinValue, minZ = float.MaxValue, maxZ = float.MinValue;
                    foreach (var p in wb.polygonXZ)
                    {
                        if (p.x < minX) minX = p.x;
                        if (p.x > maxX) maxX = p.x;
                        if (p.y < minZ) minZ = p.y;
                        if (p.y > maxZ) maxZ = p.y;
                    }
                    center = new Vector2((minX + maxX) * 0.5f, (minZ + maxZ) * 0.5f);
                    size = new Vector2(Mathf.Max(8f, maxX - minX), Mathf.Max(8f, maxZ - minZ));
                }

                var pond = GameObject.CreatePrimitive(PrimitiveType.Cube);
                pond.name = $"Water_{wb.name}";
                pond.transform.SetParent(waterParent, false);
                pond.transform.position = new Vector3(center.x, 0.06f, center.y);
                pond.transform.localScale = new Vector3(size.x, 0.12f, size.y);
                pond.GetComponent<Renderer>().sharedMaterial = waterMat;
                var col = pond.GetComponent<BoxCollider>();
                col.isTrigger = true;
                pond.tag = "Untagged";

                // Stone ghat / rim around pond
                var rim = GameObject.CreatePrimitive(PrimitiveType.Cube);
                rim.name = $"WaterRim_{wb.name}";
                rim.transform.SetParent(waterParent, false);
                rim.transform.position = new Vector3(center.x, 0.02f, center.y);
                rim.transform.localScale = new Vector3(size.x + 2.4f, 0.10f, size.y + 2.4f);
                rim.GetComponent<Renderer>().sharedMaterial = GetMat(Palette.SidewalkStone, 0.08f);
                Destroy(rim.GetComponent<Collider>());
                rim.isStatic = true;
            }
        }

        private void BuildBuildings(TownPackData pack)
        {
            var bldParent = new GameObject("Buildings").transform;
            bldParent.SetParent(_worldRoot, false);

            Material roofMat = GetMat(Palette.RoofSlate, 0.12f);
            Material doorMat = GetMat(Palette.DoorWood, 0.18f);
            Material winMat = GetMat(Palette.WindowGlass, 0.65f);
            Material signMat = GetMat(Palette.AccentMarigold, 0.25f, false);
            Material safeSignMat = GetMat(Palette.SafehouseGreen, 0.30f, false);

            foreach (var b in pack.buildings)
            {
                var root = new GameObject($"Bld_{b.id}_{b.displayName}").transform;
                root.SetParent(bldParent, false);
                root.position = new Vector3(b.centerXZ.x, 0f, b.centerXZ.y);
                root.rotation = Quaternion.Euler(0f, b.rotationY, 0f);

                // Main block
                Color wallColor = Palette.GetBuildingWallColor(b.colorIndex);
                if (b.category == BuildingCategory.Safehouse) wallColor = Palette.WallCream;
                else if (b.category == BuildingCategory.Fort) wallColor = Palette.WallSandstone;
                else if (b.category == BuildingCategory.Hospital) wallColor = Palette.WallCream;
                else if (b.category == BuildingCategory.PoliceStation) wallColor = Palette.WallIndigo;

                var body = GameObject.CreatePrimitive(PrimitiveType.Cube);
                body.name = "Body";
                body.transform.SetParent(root, false);
                body.transform.localPosition = new Vector3(0f, b.height * 0.5f, 0f);
                body.transform.localScale = new Vector3(b.sizeXZ.x, b.height, b.sizeXZ.y);
                body.GetComponent<Renderer>().sharedMaterial = GetMat(wallColor, 0.1f);
                body.isStatic = true;

                // Rajasthani-style flat parapet / cornice roof trim
                var roof = GameObject.CreatePrimitive(PrimitiveType.Cube);
                roof.name = "RoofTrim";
                roof.transform.SetParent(root, false);
                roof.transform.localPosition = new Vector3(0f, b.height + 0.25f, 0f);
                roof.transform.localScale = new Vector3(b.sizeXZ.x + 0.5f, 0.5f, b.sizeXZ.y + 0.5f);
                roof.GetComponent<Renderer>().sharedMaterial = b.category == BuildingCategory.Safehouse ? safeSignMat : roofMat;
                Destroy(roof.GetComponent<Collider>());
                roof.isStatic = true;

                // Doorway
                var door = GameObject.CreatePrimitive(PrimitiveType.Cube);
                door.name = "Door";
                door.transform.SetParent(root, false);
                door.transform.localPosition = new Vector3(0f, 1.25f, -b.sizeXZ.y * 0.5f - 0.06f);
                door.transform.localScale = new Vector3(1.8f, 2.5f, 0.14f);
                door.GetComponent<Renderer>().sharedMaterial = doorMat;
                Destroy(door.GetComponent<Collider>());

                // Simple front windows
                int winCount = Mathf.Clamp(Mathf.FloorToInt(b.sizeXZ.x / 3.8f), 1, 4);
                for (int w = 0; w < winCount; w++)
                {
                    float frac = winCount == 1 ? 0f : Mathf.Lerp(-0.35f, 0.35f, (float)w / (winCount - 1));
                    float wx = frac * b.sizeXZ.x;
                    if (Mathf.Abs(wx) < 1.3f && b.height < 6f) continue;

                    var win = GameObject.CreatePrimitive(PrimitiveType.Cube);
                    win.name = $"Window_{w}";
                    win.transform.SetParent(root, false);
                    float wy = b.height >= 6f ? 4.0f : 2.6f;
                    win.transform.localPosition = new Vector3(wx, wy, -b.sizeXZ.y * 0.5f - 0.05f);
                    win.transform.localScale = new Vector3(1.2f, 1.1f, 0.12f);
                    win.GetComponent<Renderer>().sharedMaterial = winMat;
                    Destroy(win.GetComponent<Collider>());
                }

                // Landmark signboard & floating label
                if (b.isEnterable || b.category == BuildingCategory.Fort || b.category == BuildingCategory.BusStand
                    || b.category == BuildingCategory.Market || b.category == BuildingCategory.Safehouse
                    || b.category == BuildingCategory.School || b.category == BuildingCategory.Hospital
                    || b.category == BuildingCategory.PoliceStation)
                {
                    var board = GameObject.CreatePrimitive(PrimitiveType.Cube);
                    board.name = "SignBoard";
                    board.transform.SetParent(root, false);
                    board.transform.localPosition = new Vector3(0f, Mathf.Min(3.2f, b.height - 0.4f), -b.sizeXZ.y * 0.5f - 0.18f);
                    board.transform.localScale = new Vector3(Mathf.Min(b.sizeXZ.x * 0.72f, 6.5f), 0.85f, 0.16f);
                    board.GetComponent<Renderer>().sharedMaterial = b.category == BuildingCategory.Safehouse ? safeSignMat : signMat;
                    Destroy(board.GetComponent<Collider>());

                    var labelGo = new GameObject("SignText");
                    labelGo.transform.SetParent(root, false);
                    labelGo.transform.localPosition = new Vector3(0f, b.height + 1.3f, 0f);
                    var tm = labelGo.AddComponent<TextMesh>();
                    tm.text = b.displayName;
                    tm.fontSize = 36;
                    tm.characterSize = 0.22f;
                    tm.anchor = TextAnchor.MiddleCenter;
                    tm.alignment = TextAlignment.Center;
                    tm.color = b.category == BuildingCategory.Safehouse ? Palette.SafehouseGreen : Palette.TextPrimary;
                }

                // Extra blocky turret corners for Fort/Palace landmarks
                if (b.category == BuildingCategory.Fort)
                {
                    for (int cx = -1; cx <= 1; cx += 2)
                    {
                        for (int cz = -1; cz <= 1; cz += 2)
                        {
                            var turret = GameObject.CreatePrimitive(PrimitiveType.Cube);
                            turret.name = "FortTurret";
                            turret.transform.SetParent(root, false);
                            turret.transform.localPosition = new Vector3(
                                cx * (b.sizeXZ.x * 0.48f),
                                b.height * 0.65f,
                                cz * (b.sizeXZ.y * 0.48f));
                            turret.transform.localScale = new Vector3(2.8f, b.height * 1.35f, 2.8f);
                            turret.GetComponent<Renderer>().sharedMaterial = GetMat(Palette.WallTerracotta, 0.1f);
                            turret.isStatic = true;
                        }
                    }
                }
            }
        }

        private void BuildTrees(TownPackData pack)
        {
            if (pack.trees == null || pack.trees.Count == 0) return;
            var treeParent = new GameObject("Trees").transform;
            treeParent.SetParent(_worldRoot, false);

            Material trunkMat = GetMat(Palette.TrunkBrown, 0.08f);
            Material leafMat = GetMat(Palette.FoliageNeem, 0.12f);

            int i = 0;
            foreach (var t in pack.trees)
            {
                var root = new GameObject($"NeemTree_{i++}").transform;
                root.SetParent(treeParent, false);
                root.position = new Vector3(t.positionXZ.x, 0f, t.positionXZ.y);
                root.localScale = Vector3.one * Mathf.Max(0.5f, t.scale);

                var trunk = GameObject.CreatePrimitive(PrimitiveType.Cube);
                trunk.transform.SetParent(root, false);
                trunk.transform.localPosition = new Vector3(0f, 1.4f, 0f);
                trunk.transform.localScale = new Vector3(0.55f, 2.8f, 0.55f);
                trunk.GetComponent<Renderer>().sharedMaterial = trunkMat;
                trunk.isStatic = true;

                // Voxel canopy tiers
                var c1 = GameObject.CreatePrimitive(PrimitiveType.Cube);
                c1.transform.SetParent(root, false);
                c1.transform.localPosition = new Vector3(0f, 3.3f, 0f);
                c1.transform.localScale = new Vector3(3.0f, 1.7f, 3.0f);
                c1.GetComponent<Renderer>().sharedMaterial = leafMat;
                Destroy(c1.GetComponent<Collider>());
                c1.isStatic = true;

                var c2 = GameObject.CreatePrimitive(PrimitiveType.Cube);
                c2.transform.SetParent(root, false);
                c2.transform.localPosition = new Vector3(0f, 4.4f, 0f);
                c2.transform.localScale = new Vector3(1.9f, 1.1f, 1.9f);
                c2.GetComponent<Renderer>().sharedMaterial = leafMat;
                Destroy(c2.GetComponent<Collider>());
                c2.isStatic = true;
            }
        }
    }
}
