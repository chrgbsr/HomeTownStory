#if UNITY_EDITOR
using System.Collections.Generic;
using System.IO;
using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;
using HomeTownStory.Building;
using HomeTownStory.Economy;
using HomeTownStory.Missions;
using HomeTownStory.World;

namespace HomeTownStory.Editor
{
    public static class Phase10SetupWizard
    {
        private const string RootDir = "Assets/HomeTownStory";
        private const string MissionsDir = RootDir + "/Config/Missions";
        private const string MatDir = RootDir + "/Materials";
        private const string Phase3ScenePath = RootDir + "/Scenes/Phase3_KushalgarhGreybox.unity";

        [MenuItem("HomeTown Story/Phase 10/Add Missions 5-11, Side Jobs, Power-Ups & Building")]
        public static void BuildPhase10()
        {
            if (!File.Exists(Phase3ScenePath))
            {
                if (!Application.isBatchMode) EditorUtility.DisplayDialog("Phase 3 Required", "Run Phases 3–9 first.", "OK");
                return;
            }

            Directory.CreateDirectory(MissionsDir);
            Directory.CreateDirectory(MatDir);
            EditorSceneManager.OpenScene(Phase3ScenePath, OpenSceneMode.Single);

            // 1. Author Section 10 Missions 5–11
            var extraMissions = new List<MissionDefinition>
            {
                MakeMission("m5_haat_chase", "Haat Day Chase", "Ramesh", "Tail the courier through Weekly Haat Ground.", 4500, 30, 180f,
                    new List<MissionObjective> { Obj("Intercept courier at Weekly Haat Shed", new Vector3(-255, 0, -155), 16f) }),
                MakeMission("m6_road_banswara", "Road to Banswara", "Veer", "Survive the highway drive north and unlock Banswara City.", 6000, 40, 0f,
                    new List<MissionObjective> { Obj("Drive north to Banswara City", new Vector3(0, 0, 1460), 22f) }),
                MakeMission("m7_jungle_witness", "Jungle Witness", "Forest Guard", "Rescue the witness deep inside the Teak Jungle at night.", 7500, 50, 0f,
                    new List<MissionObjective> { Obj("Reach the witness in Teak Jungle", new Vector3(-640, 0, 720), 18f, true, WeatherType.Fog) }),
                MakeMission("m8_island_ledger", "Island Ledger", "Veer", "Collect the hidden ledger across Mahi backwaters.", 9000, 60, 0f,
                    new List<MissionObjective> { Obj("Cross Mahi River & Dam waters", new Vector3(960, 0, 960), 24f) }),
                MakeMission("m9_sky_proof", "Sky Proof", "Veer", "Fly overhead to recover the final evidence box.", 12000, 75, 0f,
                    new List<MissionObjective> { Obj("Reach rooftop drop above Anand Sagar Lake", new Vector3(480, 0, 1560), 26f) }),
                MakeMission("m10_dam_night", "Dam Night", "Bhairav Seth", "Confront Bhairav Seth's convoy at Mahi Dam in heavy rain!", 16000, 90, 0f,
                    new List<MissionObjective> { Obj("Defeat Bhairav's convoy at Mahi Dam", new Vector3(980, 0, 940), 24f, true, WeatherType.MonsoonRain, 3) }),
                MakeMission("m11_verdict", "Verdict", "Judge", "Final hearing at Banswara Collectorate — two endings based on Respect.", 25000, 120, 0f,
                    new List<MissionObjective> { Obj("Attend final Verdict at Collectorate", new Vector3(-220, 0, 1620), 18f, true, WeatherType.Clear, 0) })
            };

            var mm = Object.FindFirstObjectByType<MissionManager>();
            if (mm != null)
            {
                mm.AppendMissions(extraMissions);
                EditorUtility.SetDirty(mm);
            }

            // 2. Add SideJobManager (passive income + funny contracts)
            var oldJobs = GameObject.Find("_SideJobSystem");
            if (oldJobs != null) Object.DestroyImmediate(oldJobs);
            new GameObject("_SideJobSystem").AddComponent<SideJobManager>();

            // 3. Add Grid PlotBuilderSystem
            var oldBuild = GameObject.Find("_PlotBuilder");
            if (oldBuild != null) Object.DestroyImmediate(oldBuild);
            var player = GameObject.Find("Player_Veer");
            var buildGo = new GameObject("_PlotBuilder");
            buildGo.AddComponent<PlotBuilderSystem>().Configure(player != null ? player.transform : null, MakeMat("PlotBuildMat", new Color(0.86f, 0.72f, 0.50f), 0.76f));

            // 4. Scatter Collectible Power-Ups (Health, Armour, Double Money, Star Reduce, Cash)
            var oldPu = GameObject.Find("_PowerUps");
            if (oldPu != null) Object.DestroyImmediate(oldPu);
            var puRoot = new GameObject("_PowerUps").transform;
            SpawnPickup(puRoot, "PU_Health", PowerUpType.Health, new Vector3(-16f, 1.0f, -14f), new Color(0.96f, 0.28f, 0.28f));
            SpawnPickup(puRoot, "PU_Armour", PowerUpType.Armour, new Vector3(36f, 1.0f, -24f), new Color(0.24f, 0.56f, 0.98f));
            SpawnPickup(puRoot, "PU_DoubleMoney", PowerUpType.DoubleMoney60s, new Vector3(0f, 1.0f, 36f), new Color(0.98f, 0.80f, 0.16f));
            SpawnPickup(puRoot, "PU_ClearStar", PowerUpType.ReduceWantedStar, new Vector3(132f, 1.0f, 190f), new Color(0.28f, 0.94f, 0.98f));
            SpawnPickup(puRoot, "PU_Cash", PowerUpType.CashBundle, new Vector3(-56f, 1.0f, -20f), new Color(0.24f, 0.88f, 0.42f));

            AssetDatabase.SaveAssets();
            EditorSceneManager.SaveScene(EditorSceneManager.GetActiveScene(), Phase3ScenePath);
            if (!Application.isBatchMode) EditorUtility.DisplayDialog(
                "HomeTown Story — Phase 10 Ready",
                $"Added Missions 5–11, Side Jobs, Plot Building & Power-Ups to {Phase3ScenePath}:\n• Full 11-mission story chain ending with Verdict at Banswara Collectorate\n• SideJobManager (Runaway Buffalo, Wedding Band, OTP Monkey, e-Mitra, Taxi, Chai)\n• PlotBuilderSystem (2m grid, 40 object cap, JSON layout save)\n• 5 Power-Up Pickups (Health, Armour, Double Money, Star Reduce, Cash)",
                "OK");
        }

        private static void SpawnPickup(Transform parent, string name, PowerUpType type, Vector3 pos, Color col)
        {
            var go = GameObject.CreatePrimitive(PrimitiveType.Cube);
            go.name = name;
            go.transform.SetParent(parent, false);
            go.transform.position = pos;
            go.transform.localScale = Vector3.one * 0.85f;
            go.GetComponent<Renderer>().sharedMaterial = MakeMat(name + "_Mat", col, 0.25f);
            go.GetComponent<BoxCollider>().isTrigger = true;
            Object.DestroyImmediate(go.GetComponent<BoxCollider>());
            var sc = go.AddComponent<SphereCollider>();
            sc.isTrigger = true; sc.radius = 1.25f;
            go.AddComponent<PowerUpPickup>().Configure(type);
        }

        private static MissionDefinition MakeMission(string id, string title, string giver, string summary, int money, int respect, float timeLimit, List<MissionObjective> objs)
        {
            var m = LoadOrCreate<MissionDefinition>($"{MissionsDir}/Mission_{id}.asset");
            m.missionId = id; m.title = title; m.giverName = giver; m.summary = summary;
            m.rewardMoney = money; m.rewardRespect = respect; m.timeLimitSeconds = timeLimit;
            m.objectives = objs;
            EditorUtility.SetDirty(m);
            return m;
        }

        private static MissionObjective Obj(string text, Vector3 pos, float r, bool forceW = false, WeatherType w = WeatherType.Clear, int stars = 0)
            => new MissionObjective { instruction = text, worldPosition = pos, triggerRadiusMeters = r, forceWeatherOnStart = forceW, forcedWeather = w, triggerWantedStars = stars };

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
