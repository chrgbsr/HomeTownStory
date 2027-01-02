#if UNITY_EDITOR
using System.IO;
using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;
using UnityEngine.UI;
using HomeTownStory.NPC;
using HomeTownStory.Traffic;
using HomeTownStory.UI;
using HomeTownStory.World;

namespace HomeTownStory.Editor
{
    public static class Phase4SetupWizard
    {
        private const string RootDir = "Assets/HomeTownStory";
        private const string ConfigDir = RootDir + "/Config";
        private const string MatDir = RootDir + "/Materials";
        private const string Phase3ScenePath = RootDir + "/Scenes/Phase3_KushalgarhGreybox.unity";

        [MenuItem("HomeTown Story/Phase 4/Add NPCs, Traffic, Time & Weather")]
        public static void BuildPhase4()
        {
            if (!File.Exists(Phase3ScenePath))
            {
                if (!Application.isBatchMode) EditorUtility.DisplayDialog(
                    "Phase 3 Required",
                    "Run 'HomeTown Story > Phase 3 > Build Kushalgarh Greybox Map' first.",
                    "OK");
                return;
            }

            Directory.CreateDirectory(ConfigDir);
            Directory.CreateDirectory(MatDir);
            EditorSceneManager.OpenScene(Phase3ScenePath, OpenSceneMode.Single);

            // 1. Create ScriptableObject configs
            var timeCfg = LoadOrCreate<TimeAndWeatherConfig>(ConfigDir + "/TimeAndWeatherConfig.asset");
            var npcCfg = LoadOrCreate<NpcConfig>(ConfigDir + "/NpcConfig.asset");
            var trafficCfg = LoadOrCreate<TrafficConfig>(ConfigDir + "/TrafficConfig.asset");
            EditorUtility.SetDirty(timeCfg);
            EditorUtility.SetDirty(npcCfg);
            EditorUtility.SetDirty(trafficCfg);

            var player = GameObject.Find("Player_Veer");
            Transform playerTf = player != null ? player.transform : null;
            Camera mainCam = Camera.main;

            // 2. Time & Monsoon Weather Manager + pooled camera-following Rain FX
            DestroyIfFound("_TimeWeatherSystem");
            var twGo = new GameObject("_TimeWeatherSystem");
            var timeMgr = twGo.AddComponent<TimeManager>();
            timeMgr.Configure(timeCfg, RenderSettings.sun);

            var rainGo = new GameObject("MonsoonRainFX");
            rainGo.transform.SetParent(twGo.transform, false);
            var rainPs = rainGo.AddComponent<ParticleSystem>();
            ConfigureRainParticles(rainPs);
            var weatherMgr = twGo.AddComponent<WeatherManager>();
            weatherMgr.Configure(timeCfg, rainPs, mainCam != null ? mainCam.transform : null);

            // 3. Shared Persistent URP Materials (low draw calls via MaterialPropertyBlock!)
            var npcMat = MakeMat("SharedNpcMat", Color.white, 0.65f);
            var carMat = MakeMat("SharedTrafficBodyMat", Color.white, 0.34f);
            var darkMat = MakeMat("SharedTrafficDarkMat", new Color(0.11f, 0.12f, 0.14f), 0.85f);

            // 4. Pooled NPC Population Manager
            DestroyIfFound("_PopulationManager");
            var popGo = new GameObject("_PopulationManager");
            popGo.AddComponent<PopulationManager>().Configure(npcCfg, playerTf, mainCam, npcMat);

            // 5. Pooled Keep-Left Traffic Manager
            DestroyIfFound("_TrafficManager");
            var trGo = new GameObject("_TrafficManager");
            trGo.AddComponent<TrafficManager>().Configure(trafficCfg, playerTf, mainCam, carMat, darkMat);

            // 6. Wire compact Clock/Weather Chip + Pause test buttons (DAY / NIGHT / RAIN / CLEAR)
            WireClockWeatherHud();

            AssetDatabase.SaveAssets();
            EditorSceneManager.SaveScene(EditorSceneManager.GetActiveScene(), Phase3ScenePath);
            if (!Application.isBatchMode) EditorUtility.DisplayDialog(
                "HomeTown Story — Phase 4 Ready",
                $"Added to {Phase3ScenePath}:\n• 48-min Day/Night Cycle\n• Clear / Cloudy / Monsoon Rain / Fog / Heat Haze\n• Rain tyre grip (-25%) + camera-following rain FX\n• Pooled NPC Citizens (FSM + routines + horn/rain reactions)\n• Pooled Keep-Left Road Traffic (brakes + horns)\n• Clock/Weather HUD chip & Pause test toggles",
                "OK");
        }

        private static void ConfigureRainParticles(ParticleSystem ps)
        {
            var main = ps.main;
            main.playOnAwake = false;
            main.loop = true;
            main.maxParticles = 320;
            main.startLifetime = 0.72f;
            main.startSpeed = 24f;
            main.startSize = 0.10f;
            main.startColor = new Color(0.76f, 0.86f, 0.96f, 0.62f);
            main.simulationSpace = ParticleSystemSimulationSpace.World;

            var shape = ps.shape;
            shape.shapeType = ParticleSystemShapeType.Box;
            shape.scale = new Vector3(34f, 1f, 34f);

            var em = ps.emission;
            em.rateOverTime = 260f;

            var vel = ps.velocityOverLifetime;
            vel.enabled = false;
            ps.transform.rotation = Quaternion.Euler(90f, 0f, 0f);
        }

        private static void WireClockWeatherHud()
        {
            var hud = Object.FindFirstObjectByType<MobileHUDController>();
            if (hud == null) return;
            var safe = hud.transform.Find("SafeArea") as RectTransform;
            if (safe == null) return;

            var oldChip = safe.Find("ClockWeatherChip");
            if (oldChip != null) Object.DestroyImmediate(oldChip.gameObject);

            Font font = Resources.GetBuiltinResource<Font>("LegacyRuntime.ttf");
            var chip = new GameObject("ClockWeatherChip", typeof(RectTransform), typeof(Image));
            chip.transform.SetParent(safe, false);
            var crt = chip.GetComponent<RectTransform>();
            crt.anchorMin = new Vector2(0f, 1f); crt.anchorMax = new Vector2(0f, 1f);
            crt.anchoredPosition = new Vector2(104f, -124f); crt.sizeDelta = new Vector2(160f, 26f);
            chip.GetComponent<Image>().color = new Color(0.05f, 0.08f, 0.13f, 0.82f);

            var txtGo = new GameObject("Text", typeof(RectTransform), typeof(Text));
            txtGo.transform.SetParent(chip.transform, false);
            var trt = txtGo.GetComponent<RectTransform>();
            trt.anchorMin = Vector2.zero; trt.anchorMax = Vector2.one;
            trt.offsetMin = Vector2.zero; trt.offsetMax = Vector2.zero;
            var t = txtGo.GetComponent<Text>();
            t.font = font; t.fontSize = 12; t.color = new Color(0.96f, 0.73f, 0.26f);
            t.alignment = TextAnchor.MiddleCenter; t.fontStyle = FontStyle.Bold;
            t.text = "09:00  •  CLEAR";
            t.raycastTarget = false;
            hud.BindClockWeather(t);

            // Add quick Day/Night/Rain/Clear toggles inside PausePanel for easy phone QA
            var pause = safe.Find("PausePanel") as RectTransform;
            if (pause == null) return;
            var oldRow = pause.Find("Phase4EnvRow");
            if (oldRow != null) Object.DestroyImmediate(oldRow.gameObject);

            var row = new GameObject("Phase4EnvRow", typeof(RectTransform));
            row.transform.SetParent(pause, false);
            var rrt = row.GetComponent<RectTransform>();
            rrt.anchorMin = new Vector2(0.5f, 0.5f); rrt.anchorMax = new Vector2(0.5f, 0.5f);
            rrt.anchoredPosition = new Vector2(0f, -118f); rrt.sizeDelta = new Vector2(390f, 40f);

            MakeMiniBtn("DAY", row.transform, new Vector2(-144f, 0f), new Color(0.92f, 0.64f, 0.16f), hud.SetTimeDay, font);
            MakeMiniBtn("NIGHT", row.transform, new Vector2(-48f, 0f), new Color(0.24f, 0.34f, 0.64f), hud.SetTimeNight, font);
            MakeMiniBtn("CLEAR", row.transform, new Vector2(48f, 0f), new Color(0.18f, 0.64f, 0.42f), hud.SetWeatherClear, font);
            MakeMiniBtn("RAIN", row.transform, new Vector2(144f, 0f), new Color(0.16f, 0.48f, 0.78f), hud.SetWeatherRain, font);
        }

        private static void MakeMiniBtn(string label, Transform parent, Vector2 pos, Color col, UnityEngine.Events.UnityAction onClick, Font font)
        {
            var go = new GameObject("Btn_" + label, typeof(RectTransform), typeof(Image), typeof(Button));
            go.transform.SetParent(parent, false);
            var rt = go.GetComponent<RectTransform>();
            rt.anchoredPosition = pos; rt.sizeDelta = new Vector2(86f, 34f);
            go.GetComponent<Image>().color = col;
            go.GetComponent<Button>().onClick.AddListener(onClick);

            var lgo = new GameObject("Lbl", typeof(RectTransform), typeof(Text));
            lgo.transform.SetParent(go.transform, false);
            var lrt = lgo.GetComponent<RectTransform>();
            lrt.anchorMin = Vector2.zero; lrt.anchorMax = Vector2.one;
            lrt.offsetMin = Vector2.zero; lrt.offsetMax = Vector2.zero;
            var t = lgo.GetComponent<Text>();
            t.font = font; t.fontSize = 12; t.color = Color.white;
            t.alignment = TextAnchor.MiddleCenter; t.fontStyle = FontStyle.Bold; t.text = label;
        }

        private static void DestroyIfFound(string name)
        {
            var go = GameObject.Find(name);
            if (go != null) Object.DestroyImmediate(go);
        }

        private static T LoadOrCreate<T>(string path) where T : ScriptableObject
        {
            var existing = AssetDatabase.LoadAssetAtPath<T>(path);
            if (existing != null) return existing;
            var asset = ScriptableObject.CreateInstance<T>();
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
