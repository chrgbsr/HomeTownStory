#if UNITY_EDITOR
using System.IO;
using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;
using UnityEngine.UI;
using HomeTownStory.UI;
using HomeTownStory.Vehicles;

namespace HomeTownStory.Editor
{
    public static class Phase2SetupWizard
    {
        private const string RootDir = "Assets/HomeTownStory";
        private const string ConfigDir = RootDir + "/Config";
        private const string MatDir = RootDir + "/Materials";
        private const string ScenePath = RootDir + "/Scenes/Phase1_TestGround.unity";

        [MenuItem("HomeTown Story/Phase 2/Add Car, Bike & Surface Strips")]
        public static void BuildPhase2Content()
        {
            if (!File.Exists(ScenePath))
            {
                if (!Application.isBatchMode) EditorUtility.DisplayDialog("Phase 1 Required", "Run 'HomeTown Story > Phase 1 > Build Complete Test Ground Scene' first.", "OK");
                return;
            }

            if (!Directory.Exists(ConfigDir)) Directory.CreateDirectory(ConfigDir);
            if (!Directory.Exists(MatDir)) Directory.CreateDirectory(MatDir);

            EditorSceneManager.OpenScene(ScenePath, OpenSceneMode.Single);

            // Create ScriptableObject Configs per Section 5
            var carCfg = LoadOrCreate<VehicleConfig>(ConfigDir + "/HatchbackConfig.asset");
            carCfg.displayName = "Vayu Hatch";
            carCfg.vehicleType = VehicleType.HatchbackCar;
            carCfg.isTwoWheeler = false;
            carCfg.massKg = 900f;
            carCfg.topSpeedKmh = 150f;
            carCfg.motorTorque = 1750f;
            carCfg.hornFrequencyHz = 415f;
            EditorUtility.SetDirty(carCfg);

            var bikeCfg = LoadOrCreate<VehicleConfig>(ConfigDir + "/CommuterBikeConfig.asset");
            bikeCfg.displayName = "Shoor 125";
            bikeCfg.vehicleType = VehicleType.CommuterBike;
            bikeCfg.isTwoWheeler = true;
            bikeCfg.massKg = 120f;
            bikeCfg.topSpeedKmh = 100f;
            bikeCfg.motorTorque = 620f;
            bikeCfg.centerOfMassOffset = new Vector3(0f, -0.35f, 0f);
            bikeCfg.hornFrequencyHz = 690f;
            EditorUtility.SetDirty(bikeCfg);

            // Surface Grip Test Strips (Asphalt 1.0, Dirt 0.7, Mud 0.5, Wet 0.75)
            MakeSurfaceStrip("Strip_Asphalt", new Vector3(-20f, 0.02f, -20f), new Vector3(10f, 0.05f, 26f), SurfaceType.Asphalt, new Color(0.20f, 0.22f, 0.25f));
            MakeSurfaceStrip("Strip_Dirt", new Vector3(-8f, 0.02f, -20f), new Vector3(10f, 0.05f, 26f), SurfaceType.Dirt, new Color(0.56f, 0.42f, 0.27f));
            MakeSurfaceStrip("Strip_Mud", new Vector3(4f, 0.02f, -20f), new Vector3(10f, 0.05f, 26f), SurfaceType.Mud, new Color(0.32f, 0.24f, 0.16f));
            MakeSurfaceStrip("Strip_Wet", new Vector3(16f, 0.02f, -20f), new Vector3(10f, 0.05f, 26f), SurfaceType.WetAsphalt, new Color(0.14f, 0.18f, 0.24f));

            // Concrete Crash Test Wall
            var crashWall = GameObject.CreatePrimitive(PrimitiveType.Cube);
            crashWall.name = "CrashTestWall";
            crashWall.transform.position = new Vector3(-20f, 1.5f, -38f);
            crashWall.transform.localScale = new Vector3(14f, 3f, 1.5f);
            crashWall.GetComponent<Renderer>().sharedMaterial = MakeMat("CrashWallMat", new Color(0.76f, 0.24f, 0.22f), 0.75f);

            // Build Hatchback Car (Vayu Hatch)
            BuildHatchback(carCfg, new Vector3(-6f, 0.8f, -2f));

            // Build Commuter Bike (Shoor 125)
            BuildCommuterBike(bikeCfg, new Vector3(-10f, 0.8f, -2f));

            // Wire Vehicle HUD Strip cleanly inside existing Phase 1 Canvas
            WireVehicleHud();

            AssetDatabase.SaveAssets();
            EditorSceneManager.SaveScene(EditorSceneManager.GetActiveScene(), ScenePath);
            if (!Application.isBatchMode) EditorUtility.DisplayDialog("HomeTown Story", "Phase 2 Car, Bike, Surface Strips & Driving HUD added!\nScene: " + ScenePath, "OK");
        }

        private static void BuildHatchback(VehicleConfig cfg, Vector3 pos)
        {
            var old = GameObject.Find("Car_VayuHatch");
            if (old != null) Object.DestroyImmediate(old);

            var root = new GameObject("Car_VayuHatch");
            root.transform.position = pos;
            var rb = root.AddComponent<Rigidbody>();
            rb.mass = cfg.massKg;
            root.AddComponent<VehicleAudioController>();

            var bodyMat = MakeMat("VayuHatchBody", new Color(0.86f, 0.23f, 0.24f), 0.30f);
            var glassMat = MakeMat("VehicleGlass", new Color(0.45f, 0.74f, 0.86f), 0.12f);
            var tyreMat = MakeMat("VehicleTyre", new Color(0.10f, 0.11f, 0.13f), 0.82f);

            MakeBox("Chassis", root.transform, new Vector3(0f, 0.55f, 0f), new Vector3(1.85f, 0.65f, 3.85f), bodyMat, true);
            MakeBox("Cabin", root.transform, new Vector3(0f, 1.15f, -0.25f), new Vector3(1.62f, 0.58f, 2.05f), bodyMat, false);
            MakeBox("Windshield", root.transform, new Vector3(0f, 1.15f, 0.82f), new Vector3(1.44f, 0.44f, 0.08f), glassMat, false);

            var fl = MakeWheel(root.transform, "FL", new Vector3(-0.92f, 0.36f, 1.25f), 0.36f, 0.24f, tyreMat);
            var fr = MakeWheel(root.transform, "FR", new Vector3(0.92f, 0.36f, 1.25f), 0.36f, 0.24f, tyreMat);
            var rl = MakeWheel(root.transform, "RL", new Vector3(-0.92f, 0.36f, -1.25f), 0.36f, 0.24f, tyreMat);
            var rr = MakeWheel(root.transform, "RR", new Vector3(0.92f, 0.36f, -1.25f), 0.36f, 0.24f, tyreMat);

            var hl = MakeLight(root.transform, "HeadLight_L", new Vector3(-0.62f, 0.68f, 1.96f), Color.white, LightType.Spot, 24f, 3f);
            var hr = MakeLight(root.transform, "HeadLight_R", new Vector3(0.62f, 0.68f, 1.96f), Color.white, LightType.Spot, 24f, 3f);
            var bl = MakeLight(root.transform, "BrakeLight", new Vector3(0f, 0.68f, -2.0f), Color.red, LightType.Point, 5f, 1.6f);

            var smoke = MakeParticle(root.transform, "SmokeFX", new Vector3(0f, 0.95f, 1.6f), new Color(0.35f, 0.38f, 0.42f, 0.7f), 0.7f, true);
            var fire = MakeParticle(root.transform, "FireFX", new Vector3(0f, 1.0f, 1.6f), new Color(1f, 0.45f, 0.05f, 0.95f), 0.55f, true);
            var boom = MakeParticle(root.transform, "ExplosionFX", new Vector3(0f, 1.0f, 0f), new Color(1f, 0.6f, 0.1f, 1f), 2.2f, false);

            var seat = new GameObject("Seat").transform; seat.SetParent(root.transform, false); seat.localPosition = new Vector3(-0.4f, 0.9f, 0f);
            root.AddComponent<VehicleController>().Wire(
                cfg,
                new[] { fl.col, fr.col }, new[] { rl.col, rr.col },
                new[] { fl.mesh, fr.mesh }, new[] { rl.mesh, rr.mesh },
                new[] { hl, hr }, new[] { bl },
                smoke, fire, boom, seat);
        }

        private static void BuildCommuterBike(VehicleConfig cfg, Vector3 pos)
        {
            var old = GameObject.Find("Bike_Shoor125");
            if (old != null) Object.DestroyImmediate(old);

            var root = new GameObject("Bike_Shoor125");
            root.transform.position = pos;
            var rb = root.AddComponent<Rigidbody>();
            rb.mass = cfg.massKg;
            root.AddComponent<VehicleAudioController>();

            var bodyMat = MakeMat("Shoor125Body", new Color(0.11f, 0.65f, 0.85f), 0.32f);
            var tyreMat = MakeMat("VehicleTyre", new Color(0.10f, 0.11f, 0.13f), 0.82f);

            MakeBox("Frame", root.transform, new Vector3(0f, 0.68f, 0f), new Vector3(0.36f, 0.48f, 1.65f), bodyMat, true);
            MakeBox("Handle", root.transform, new Vector3(0f, 1.12f, 0.62f), new Vector3(0.84f, 0.08f, 0.10f), tyreMat, false);

            var fw = MakeWheel(root.transform, "Front", new Vector3(0f, 0.32f, 0.78f), 0.32f, 0.14f, tyreMat);
            var rw = MakeWheel(root.transform, "Rear", new Vector3(0f, 0.32f, -0.78f), 0.32f, 0.16f, tyreMat);

            var hl = MakeLight(root.transform, "HeadLight", new Vector3(0f, 0.96f, 0.88f), Color.white, LightType.Spot, 18f, 2.5f);
            var bl = MakeLight(root.transform, "BrakeLight", new Vector3(0f, 0.82f, -0.92f), Color.red, LightType.Point, 4f, 1.2f);
            var smoke = MakeParticle(root.transform, "SmokeFX", new Vector3(0f, 0.8f, 0.4f), new Color(0.4f, 0.42f, 0.45f, 0.65f), 0.45f, true);
            var fire = MakeParticle(root.transform, "FireFX", new Vector3(0f, 0.85f, 0.4f), new Color(1f, 0.45f, 0.05f, 0.9f), 0.4f, true);
            var boom = MakeParticle(root.transform, "ExplosionFX", new Vector3(0f, 0.8f, 0f), new Color(1f, 0.6f, 0.1f, 1f), 1.6f, false);

            var seat = new GameObject("Seat").transform; seat.SetParent(root.transform, false); seat.localPosition = new Vector3(0f, 0.42f, -0.15f);
            root.AddComponent<VehicleController>().Wire(
                cfg,
                new[] { fw.col }, new[] { rw.col },
                new[] { fw.mesh }, new[] { rw.mesh },
                new[] { hl }, new[] { bl },
                smoke, fire, boom, seat);
        }

        private static (WheelCollider col, Transform mesh) MakeWheel(Transform parent, string name, Vector3 pos, float r, float w, Material mat)
        {
            var colGo = new GameObject("WC_" + name);
            colGo.transform.SetParent(parent, false);
            colGo.transform.localPosition = pos;
            var wc = colGo.AddComponent<WheelCollider>();
            wc.radius = r;

            var vis = GameObject.CreatePrimitive(PrimitiveType.Cylinder);
            vis.name = "WheelMesh_" + name;
            Object.DestroyImmediate(vis.GetComponent<Collider>());
            vis.transform.SetParent(parent, false);
            vis.transform.localPosition = pos;
            vis.transform.localRotation = Quaternion.Euler(0f, 0f, 90f);
            vis.transform.localScale = new Vector3(r * 2f, w * 0.5f, r * 2f);
            vis.GetComponent<Renderer>().sharedMaterial = mat;
            return (wc, vis.transform);
        }

        private static void WireVehicleHud()
        {
            var hud = Object.FindFirstObjectByType<MobileHUDController>();
            if (hud == null) return;
            var safe = hud.transform.Find("SafeArea");
            if (safe == null) return;

            var existing = safe.Find("VehicleHUD");
            if (existing != null) Object.DestroyImmediate(existing.gameObject);

            var panel = new GameObject("VehicleHUD", typeof(RectTransform), typeof(Image));
            panel.transform.SetParent(safe, false);
            var prt = panel.GetComponent<RectTransform>();
            prt.anchorMin = new Vector2(0.5f, 1f); prt.anchorMax = new Vector2(0.5f, 1f);
            prt.anchoredPosition = new Vector2(0f, -44f); prt.sizeDelta = new Vector2(640f, 46f);
            panel.GetComponent<Image>().color = new Color(0.05f, 0.08f, 0.13f, 0.88f);

            var txtGo = new GameObject("StatsText", typeof(RectTransform), typeof(Text));
            txtGo.transform.SetParent(panel.transform, false);
            var trt = txtGo.GetComponent<RectTransform>();
            trt.anchorMin = Vector2.zero; trt.anchorMax = Vector2.one; trt.offsetMin = Vector2.zero; trt.offsetMax = Vector2.zero;
            var t = txtGo.GetComponent<Text>();
            t.font = Resources.GetBuiltinResource<Font>("LegacyRuntime.ttf");
            t.fontSize = 16; t.color = new Color(0.96f, 0.73f, 0.26f); t.alignment = TextAnchor.MiddleCenter; t.fontStyle = FontStyle.Bold;

            var flip = MakeHudBtn("FLIP", panel.transform, new Vector2(0f, -54f), new Color(0.92f, 0.25f, 0.26f), hud.OnFlipTap);
            MakeHudBtn("HORN", panel.transform, new Vector2(-110f, -54f), new Color(0.96f, 0.73f, 0.26f), hud.OnHornTap);
            MakeHudBtn("LIGHTS", panel.transform, new Vector2(110f, -54f), new Color(0.18f, 0.45f, 0.85f), hud.OnLightsTap);
            MakeHudBtn("EXIT", panel.transform, new Vector2(220f, -54f), new Color(0.32f, 0.36f, 0.44f), hud.OnExitVehicleTap);

            flip.SetActive(false);
            panel.SetActive(false);
            hud.BindVehicleHud(panel, t, flip);
        }

        private static GameObject MakeHudBtn(string label, Transform parent, Vector2 pos, Color col, UnityEngine.Events.UnityAction onClick)
        {
            var go = new GameObject("Btn_" + label, typeof(RectTransform), typeof(Image), typeof(Button));
            go.transform.SetParent(parent, false);
            var rt = go.GetComponent<RectTransform>();
            rt.anchorMin = new Vector2(0.5f, 0.5f); rt.anchorMax = new Vector2(0.5f, 0.5f);
            rt.anchoredPosition = pos; rt.sizeDelta = new Vector2(96f, 38f);
            go.GetComponent<Image>().color = col;
            go.GetComponent<Button>().onClick.AddListener(onClick);

            var lgo = new GameObject("Label", typeof(RectTransform), typeof(Text));
            lgo.transform.SetParent(go.transform, false);
            var lrt = lgo.GetComponent<RectTransform>();
            lrt.anchorMin = Vector2.zero; lrt.anchorMax = Vector2.one; lrt.offsetMin = Vector2.zero; lrt.offsetMax = Vector2.zero;
            var t = lgo.GetComponent<Text>();
            t.font = Resources.GetBuiltinResource<Font>("LegacyRuntime.ttf");
            t.fontSize = 14; t.color = Color.white; t.alignment = TextAnchor.MiddleCenter; t.fontStyle = FontStyle.Bold; t.text = label;
            return go;
        }

        private static void MakeSurfaceStrip(string name, Vector3 pos, Vector3 scale, SurfaceType surface, Color col)
        {
            var old = GameObject.Find(name);
            if (old != null) Object.DestroyImmediate(old);
            var go = GameObject.CreatePrimitive(PrimitiveType.Cube);
            go.name = name;
            go.transform.position = pos;
            go.transform.localScale = scale;
            go.GetComponent<Renderer>().sharedMaterial = MakeMat(name + "_Mat", col, surface == SurfaceType.WetAsphalt ? 0.25f : 0.85f);
            go.AddComponent<SurfaceTag>().SetSurface(surface);
        }

        private static void MakeBox(string name, Transform parent, Vector3 pos, Vector3 scale, Material mat, bool keepCollider)
        {
            var go = GameObject.CreatePrimitive(PrimitiveType.Cube);
            go.name = name;
            if (!keepCollider) Object.DestroyImmediate(go.GetComponent<Collider>());
            go.transform.SetParent(parent, false);
            go.transform.localPosition = pos;
            go.transform.localScale = scale;
            go.GetComponent<Renderer>().sharedMaterial = mat;
        }

        private static Light MakeLight(Transform parent, string name, Vector3 pos, Color col, LightType type, float range, float intensity)
        {
            var go = new GameObject(name);
            go.transform.SetParent(parent, false);
            go.transform.localPosition = pos;
            var l = go.AddComponent<Light>();
            l.type = type; l.color = col; l.range = range; l.intensity = intensity; l.enabled = false;
            return l;
        }

        private static ParticleSystem MakeParticle(Transform parent, string name, Vector3 pos, Color col, float size, bool loop)
        {
            var go = new GameObject(name);
            go.transform.SetParent(parent, false);
            go.transform.localPosition = pos;
            var ps = go.AddComponent<ParticleSystem>();
            var main = ps.main;
            main.playOnAwake = false;
            main.loop = loop;
            main.startColor = col;
            main.startSize = size;
            main.startLifetime = loop ? 1.1f : 0.7f;
            main.startSpeed = loop ? 1.6f : 7.5f;
            var em = ps.emission;
            em.rateOverTime = loop ? 14f : 0f;
            if (!loop) em.SetBursts(new[] { new ParticleSystem.Burst(0f, 36) });
            return ps;
        }

        private static T LoadOrCreate<T>(string path) where T : ScriptableObject
        {
            var asset = AssetDatabase.LoadAssetAtPath<T>(path);
            if (asset != null) return asset;
            asset = ScriptableObject.CreateInstance<T>();
            AssetDatabase.CreateAsset(asset, path);
            return asset;
        }

        private static Material MakeMat(string name, Color col, float rough)
        {
            string path = $"{MatDir}/{name}.mat";
            var existing = AssetDatabase.LoadAssetAtPath<Material>(path);
            if (existing != null) return existing;
            var shader = Shader.Find("Universal Render Pipeline/Lit") ?? Shader.Find("Standard");
            var m = new Material(shader) { name = name, color = col };
            if (m.HasProperty("_BaseColor")) m.SetColor("_BaseColor", col);
            if (m.HasProperty("_Smoothness")) m.SetFloat("_Smoothness", 1f - rough);
            AssetDatabase.CreateAsset(m, path);
            return m;
        }
    }
}
#endif
