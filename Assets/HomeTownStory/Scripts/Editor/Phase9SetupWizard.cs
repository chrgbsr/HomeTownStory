#if UNITY_EDITOR
using System.Collections.Generic;
using System.IO;
using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;
using HomeTownStory.Vehicles;

namespace HomeTownStory.Editor
{
    public static class Phase9SetupWizard
    {
        private const string RootDir = "Assets/HomeTownStory";
        private const string ConfigDir = RootDir + "/Config/Vehicles";
        private const string MatDir = RootDir + "/Materials";
        private const string Phase3ScenePath = RootDir + "/Scenes/Phase3_KushalgarhGreybox.unity";

        [MenuItem("HomeTown Story/Phase 9/Add Full Vehicle Fleet, Boat & Aircraft")]
        public static void BuildPhase9Fleet()
        {
            if (!File.Exists(Phase3ScenePath))
            {
                if (!Application.isBatchMode) EditorUtility.DisplayDialog("Phase 3 Required", "Run Phases 3–8 first.", "OK");
                return;
            }

            Directory.CreateDirectory(ConfigDir);
            Directory.CreateDirectory(MatDir);
            EditorSceneManager.OpenScene(Phase3ScenePath, OpenSceneMode.Single);

            // Create ALL remaining Section 5 ScriptableObject configs
            var configs = new List<VehicleConfig>
            {
                MakeCfg("Bicycle",      "Cycle 21",     VehicleType.Bicycle,      true,  15f,    30f,  180f,  850f),
                MakeCfg("Scooter",      "Chetak Flow",  VehicleType.Scooter,      true,  110f,   80f,  460f,  620f),
                MakeCfg("CruiserBike",  "Aravalli 350", VehicleType.CruiserBike,  true,  200f,   130f, 780f,  310f),
                MakeCfg("Superbike",    "Garud RR",     VehicleType.Superbike,    true,  210f,   280f, 1280f, 520f),
                MakeCfg("AutoRickshaw", "Kushal Auto",  VehicleType.AutoRickshaw, false, 350f,   60f,  850f,  580f),
                MakeCfg("SuvJeep",      "Vagdi 4x4",    VehicleType.SuvJeep,      false, 1800f,  160f, 2400f, 360f),
                MakeCfg("Supercar",     "Vayu GT",      VehicleType.Supercar,     false, 1400f,  320f, 3600f, 440f),
                MakeCfg("Pickup",       "Mandi Pickup", VehicleType.Pickup,       false, 1700f,  130f, 2100f, 340f),
                MakeCfg("Tractor",      "Kisan 45HP",   VehicleType.Tractor,      false, 2500f,  35f,  3800f, 240f),
                MakeCfg("Bus",          "State Express",VehicleType.Bus,          false, 9000f,  90f,  5200f, 195f),
                MakeCfg("Truck",        "Aravalli Cargo",VehicleType.Truck,       false, 12000f, 85f,  6000f, 165f),
                MakeCfg("PoliceJeep",   "Thana Jeep",   VehicleType.PoliceJeep,   false, 1800f,  170f, 2600f, 520f),
                MakeCfg("Ambulance",    "Jeevan Van",   VehicleType.Ambulance,    false, 2200f,  140f, 2500f, 640f),
                MakeCfg("FireTruck",    "Agni Force",   VehicleType.FireTruck,    false, 10000f, 90f,  5800f, 185f),
                MakeCfg("JCB",          "Digger Pro",   VehicleType.JCB,          false, 7500f,  40f,  4800f, 210f),
                MakeCfg("Boat",         "Mahi Boat",    VehicleType.Boat,         false, 300f,   40f,  600f,  260f),
                MakeCfg("Speedboat",    "Mahi Jet",     VehicleType.Speedboat,    false, 900f,   110f, 1400f, 310f),
                MakeCfg("Helicopter",   "UdanKhatola",  VehicleType.Helicopter,   false, 2000f,  220f, 2800f, 140f),
                MakeCfg("SmallPlane",   "Skylark 172",  VehicleType.SmallPlane,   false, 1100f,  250f, 2200f, 180f),
                MakeCfg("Jetpack",      "Vayu Pack",    VehicleType.Jetpack,      false, 25f,    90f,  1000f, 700f)
            };

            var fleetRoot = GameObject.Find("_VehicleFleet");
            if (fleetRoot != null) Object.DestroyImmediate(fleetRoot);
            fleetRoot = new GameObject("_VehicleFleet");
            var templates = new List<GameObject>();

            // Place Showcase Ground Vehicles + Helipad / Airstrip / Dock / Jetpack
            var supercar = SpawnSimpleCar("Supercar_VayuGT", configs.Find(c => c.vehicleType == VehicleType.Supercar), new Vector3(28f, 1f, -6f), new Vector3(2.0f, 0.58f, 4.3f), new Color(0.98f, 0.42f, 0.12f));
            var auto = SpawnSimpleCar("Auto_KushalAuto", configs.Find(c => c.vehicleType == VehicleType.AutoRickshaw), new Vector3(-24f, 1f, 8f), new Vector3(1.4f, 0.72f, 2.6f), new Color(0.96f, 0.78f, 0.14f));
            var tractor = SpawnSimpleCar("Tractor_Kisan45", configs.Find(c => c.vehicleType == VehicleType.Tractor), new Vector3(-34f, 1f, -14f), new Vector3(2.0f, 1.15f, 3.6f), new Color(0.18f, 0.56f, 0.24f));
            var policeJeep = SpawnSimpleCar("PoliceJeep_Thana", configs.Find(c => c.vehicleType == VehicleType.PoliceJeep), new Vector3(105f, 1f, 200f), new Vector3(1.95f, 0.85f, 4.2f), new Color(0.84f, 0.86f, 0.90f));
            var boat = SpawnBoat("Speedboat_MahiJet", configs.Find(c => c.vehicleType == VehicleType.Speedboat), new Vector3(450f, 0.5f, -430f), new Color(0.14f, 0.62f, 0.88f));
            var heli = SpawnAircraft("Helicopter_UdanKhatola", configs.Find(c => c.vehicleType == VehicleType.Helicopter), new Vector3(58f, 1.2f, -38f), new Color(0.20f, 0.42f, 0.78f));
            var plane = SpawnAircraft("Plane_Skylark172", configs.Find(c => c.vehicleType == VehicleType.SmallPlane), new Vector3(120f, 1.2f, -260f), new Color(0.94f, 0.94f, 0.96f));
            var jetpack = SpawnAircraft("Jetpack_VayuPack", configs.Find(c => c.vehicleType == VehicleType.Jetpack), new Vector3(12f, 1.0f, -14f), new Color(0.96f, 0.72f, 0.20f));

            templates.Add(supercar); templates.Add(auto); templates.Add(tractor); templates.Add(policeJeep);
            templates.Add(boat); templates.Add(heli); templates.Add(plane); templates.Add(jetpack);
            fleetRoot.AddComponent<VehicleFleetManager>().RegisterTemplates(templates);

            AssetDatabase.SaveAssets();
            EditorSceneManager.SaveScene(EditorSceneManager.GetActiveScene(), Phase3ScenePath);
            if (!Application.isBatchMode) EditorUtility.DisplayDialog(
                "HomeTown Story — Phase 9 Ready",
                $"Added 20 new VehicleConfigs + world spawns to {Phase3ScenePath}:\n• Supercar (Vayu GT), Auto-Rickshaw, Tractor, Police Jeep\n• Speedboat at Talab Pond\n• Helicopter (Helipad near Safehouse), Small Plane (Airstrip)\n• Jetpack right outside Shreenath Tech Hub\n• VehicleFleetManager ready for Phase 11 cheats!",
                "OK");
        }

        private static GameObject SpawnSimpleCar(string name, VehicleConfig cfg, Vector3 pos, Vector3 size, Color col)
        {
            var old = GameObject.Find(name); if (old != null) Object.DestroyImmediate(old);
            var root = new GameObject(name); root.transform.position = pos;
            var rb = root.AddComponent<Rigidbody>(); rb.mass = cfg.massKg;
            root.AddComponent<VehicleAudioController>();
            var mat = MakeMat(name + "_Mat", col, 0.35f);
            var tyreMat = MakeMat("VehicleTyre", new Color(0.1f, 0.11f, 0.13f), 0.85f);

            var body = GameObject.CreatePrimitive(PrimitiveType.Cube);
            body.name = "Body"; body.transform.SetParent(root.transform, false);
            body.transform.localPosition = new Vector3(0f, size.y * 0.5f + 0.3f, 0f);
            body.transform.localScale = size;
            body.GetComponent<Renderer>().sharedMaterial = mat;

            float wx = size.x * 0.48f, wz = size.z * 0.34f;
            var fl = MakeWheel(root.transform, "FL", new Vector3(-wx, 0.36f, wz), 0.36f, tyreMat);
            var fr = MakeWheel(root.transform, "FR", new Vector3(wx, 0.36f, wz), 0.36f, tyreMat);
            var rl = MakeWheel(root.transform, "RL", new Vector3(-wx, 0.36f, -wz), 0.36f, tyreMat);
            var rr = MakeWheel(root.transform, "RR", new Vector3(wx, 0.36f, -wz), 0.36f, tyreMat);

            var seat = new GameObject("Seat").transform; seat.SetParent(root.transform, false); seat.localPosition = new Vector3(-0.35f, 0.9f, 0f);
            root.AddComponent<VehicleController>().Wire(cfg, new[] { fl.c, fr.c }, new[] { rl.c, rr.c }, new[] { fl.m, fr.m }, new[] { rl.m, rr.m }, new Light[0], new Light[0], null, null, null, seat);
            return root;
        }

        private static GameObject SpawnBoat(string name, VehicleConfig cfg, Vector3 pos, Color col)
        {
            var old = GameObject.Find(name); if (old != null) Object.DestroyImmediate(old);
            var root = new GameObject(name); root.transform.position = pos;
            var rb = root.AddComponent<Rigidbody>(); rb.mass = cfg.massKg;
            root.AddComponent<VehicleAudioController>();
            var hull = GameObject.CreatePrimitive(PrimitiveType.Cube);
            hull.transform.SetParent(root.transform, false);
            hull.transform.localScale = new Vector3(2.2f, 0.85f, 4.8f);
            hull.GetComponent<Renderer>().sharedMaterial = MakeMat(name + "_Mat", col, 0.38f);
            var seat = new GameObject("Seat").transform; seat.SetParent(root.transform, false); seat.localPosition = new Vector3(0f, 0.8f, -0.4f);
            root.AddComponent<BoatController>().Wire(cfg, seat);
            return root;
        }

        private static GameObject SpawnAircraft(string name, VehicleConfig cfg, Vector3 pos, Color col)
        {
            var old = GameObject.Find(name); if (old != null) Object.DestroyImmediate(old);
            var root = new GameObject(name); root.transform.position = pos;
            var rb = root.AddComponent<Rigidbody>(); rb.mass = cfg.massKg;
            root.AddComponent<VehicleAudioController>();
            var body = GameObject.CreatePrimitive(PrimitiveType.Cube);
            body.transform.SetParent(root.transform, false);
            body.transform.localScale = cfg.vehicleType == VehicleType.Jetpack ? new Vector3(0.55f, 0.72f, 0.36f)
                : cfg.vehicleType == VehicleType.SmallPlane ? new Vector3(1.8f, 1.3f, 5.2f) : new Vector3(2.2f, 1.7f, 4.6f);
            body.GetComponent<Renderer>().sharedMaterial = MakeMat(name + "_Mat", col, 0.35f);

            Transform rotor = null, tail = null;
            if (cfg.vehicleType == VehicleType.Helicopter)
            {
                var rGo = GameObject.CreatePrimitive(PrimitiveType.Cube);
                Object.DestroyImmediate(rGo.GetComponent<Collider>());
                rGo.transform.SetParent(root.transform, false);
                rGo.transform.localPosition = new Vector3(0f, 1.3f, 0f);
                rGo.transform.localScale = new Vector3(7.4f, 0.12f, 0.35f);
                rotor = rGo.transform;
                var tGo = GameObject.CreatePrimitive(PrimitiveType.Cube);
                Object.DestroyImmediate(tGo.GetComponent<Collider>());
                tGo.transform.SetParent(root.transform, false);
                tGo.transform.localPosition = new Vector3(0f, 0.4f, -2.6f);
                tGo.transform.localScale = new Vector3(0.1f, 1.3f, 0.25f);
                tail = tGo.transform;
            }
            var seat = new GameObject("Seat").transform; seat.SetParent(root.transform, false); seat.localPosition = new Vector3(0f, 0.4f, 0f);
            root.AddComponent<AircraftController>().Wire(cfg, seat, rotor, tail);
            return root;
        }

        private static (WheelCollider c, Transform m) MakeWheel(Transform parent, string n, Vector3 pos, float r, Material mat)
        {
            var cg = new GameObject("WC_" + n); cg.transform.SetParent(parent, false); cg.transform.localPosition = pos;
            var wc = cg.AddComponent<WheelCollider>(); wc.radius = r;
            var vis = GameObject.CreatePrimitive(PrimitiveType.Cylinder); Object.DestroyImmediate(vis.GetComponent<Collider>());
            vis.transform.SetParent(parent, false); vis.transform.localPosition = pos;
            vis.transform.localRotation = Quaternion.Euler(0, 0, 90); vis.transform.localScale = new Vector3(r * 2f, 0.14f, r * 2f);
            vis.GetComponent<Renderer>().sharedMaterial = mat;
            return (wc, vis.transform);
        }

        private static VehicleConfig MakeCfg(string id, string name, VehicleType type, bool twoWheel, float mass, float topKmh, float torque, float hornHz)
        {
            var c = LoadOrCreate<VehicleConfig>($"{ConfigDir}/{id}Config.asset");
            c.displayName = name; c.vehicleType = type; c.isTwoWheeler = twoWheel;
            c.massKg = mass; c.topSpeedKmh = topKmh; c.motorTorque = torque; c.hornFrequencyHz = hornHz;
            EditorUtility.SetDirty(c);
            return c;
        }

        private static T LoadOrCreate<T>(string path) where T : ScriptableObject
        {
            var e = AssetDatabase.LoadAssetAtPath<T>(path);
            if (e != null) return e;
            var a = ScriptableObject.CreateInstance<T>();
            AssetDatabase.CreateAsset(a, path);
            return a;
        }

        private static Material MakeMat(string name, Color col, float rough)
        {
            string p = $"{MatDir}/{name}.mat";
            var e = AssetDatabase.LoadAssetAtPath<Material>(p);
            if (e != null) return e;
            var sh = Shader.Find("Universal Render Pipeline/Lit") ?? Shader.Find("Standard");
            var m = new Material(sh) { name = name, color = col };
            if (m.HasProperty("_BaseColor")) m.SetColor("_BaseColor", col);
            if (m.HasProperty("_Smoothness")) m.SetFloat("_Smoothness", 1f - rough);
            AssetDatabase.CreateAsset(m, p);
            return m;
        }
    }
}
#endif
