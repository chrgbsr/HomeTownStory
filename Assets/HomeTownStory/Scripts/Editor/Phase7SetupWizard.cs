#if UNITY_EDITOR
using System.Collections.Generic;
using System.IO;
using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;
using UnityEngine.UI;
using HomeTownStory.Core;
using HomeTownStory.Missions;
using HomeTownStory.Player;
using HomeTownStory.UI;
using HomeTownStory.World;

namespace HomeTownStory.Editor
{
    public static class Phase7SetupWizard
    {
        private const string RootDir = "Assets/HomeTownStory";
        private const string MissionsDir = RootDir + "/Config/Missions";
        private const string Phase3ScenePath = RootDir + "/Scenes/Phase3_KushalgarhGreybox.unity";

        [MenuItem("HomeTown Story/Phase 7/Add Missions 1-4, Cutscenes & Save System")]
        public static void BuildPhase7()
        {
            if (!File.Exists(Phase3ScenePath))
            {
                if (!Application.isBatchMode) EditorUtility.DisplayDialog(
                    "Phase 3 Required",
                    "Run Phases 3–6 first so Phase3_KushalgarhGreybox.unity exists.",
                    "OK");
                return;
            }

            Directory.CreateDirectory(MissionsDir);
            EditorSceneManager.OpenScene(Phase3ScenePath, OpenSceneMode.Single);

            // 1. Author Section 10 Missions 1–4 as ScriptableObjects
            var m1 = MakeMission(
                "m1_shop_opening", "Shop Opening", "Veer",
                "Open Shreenath Tech Hub and deliver the first parcel to Main Bazaar.",
                1200, 10, 0f,
                new List<MissionObjective>
                {
                    Obj("Visit Shreenath Tech Hub", new Vector3(18, 0, -18), 10f),
                    Obj("Deliver parcel to Main Bazaar", new Vector3(0, 0, 8), 10f)
                },
                new List<CutsceneShot>
                {
                    Shot("Veer", "Welcome to Kushalgarh! Time to open Shreenath Tech Hub.", new Vector3(-16, 9, -28), new Vector3(10, 5, -24), new Vector3(18, 3, -18), 4.0f)
                },
                new List<CutsceneShot>
                {
                    Shot("Veer", "First delivery done! Bazaar is buzzing today.", new Vector3(10, 6, 18), new Vector3(-6, 5, 16), new Vector3(0, 2, 4), 3.0f)
                });

            var m2 = MakeMission(
                "m2_server_down", "Server Down", "Ramesh",
                "Monsoon hits! Fetch a backup router from Jeevan Hospital before time runs out.",
                2500, 18, 180f,
                new List<MissionObjective>
                {
                    Obj("Race in monsoon rain to Jeevan Hospital", new Vector3(-125, 0, 200), 14f, true, WeatherType.MonsoonRain, 0),
                    Obj("Bring router back to Shreenath Tech Hub", new Vector3(18, 0, -18), 12f)
                },
                new List<CutsceneShot>
                {
                    Shot("Ramesh", "Arre Veer! Heavy rain knocked the router out — grab a spare from Hospital!", new Vector3(24, 6, -4), new Vector3(8, 5, -10), new Vector3(18, 2, -18), 3.8f)
                },
                new List<CutsceneShot>
                {
                    Shot("Veer", "Servers are back online! Not a single byte lost.", new Vector3(12, 5, -8), new Vector3(26, 6, -12), new Vector3(18, 3, -18), 3.0f)
                });

            var m3 = MakeMission(
                "m3_fake_file", "The Fake File", "Veer",
                "Sneak to Nyay Parishar (Court) to photograph the framed land record.",
                3800, 25, 0f,
                new List<MissionObjective>
                {
                    Obj("Inspect documents at Nyay Parishar (Court)", new Vector3(205, 0, 180), 14f),
                    Obj("Return safely to Bus Stand hideout", new Vector3(-95, 0, -120), 14f)
                },
                new List<CutsceneShot>
                {
                    Shot("Veer", "Someone framed my shop for a land-record fraud... I need proof at the Court.", new Vector3(180, 12, 155), new Vector3(205, 9, 168), new Vector3(205, 4, 195), 4.0f)
                },
                new List<CutsceneShot>());

            var m4 = MakeMission(
                "m4_first_fir", "First FIR", "Court Clerk",
                "Police file an FIR! Learn bail, lawyer fees, and the court hearing flow.",
                5000, 35, 0f,
                new List<MissionObjective>
                {
                    Obj("Report near Kushalgarh Thana", new Vector3(115, 0, 200), 15f, false, WeatherType.Clear, 1),
                    Obj("Escape or settle your FIR and return to Tech Hub", new Vector3(18, 0, -18), 14f)
                },
                new List<CutsceneShot>
                {
                    Shot("Constable", "Veer! Bhairav Seth's complaint is filed. Come explain at the Thana!", new Vector3(95, 8, 192), new Vector3(118, 7, 202), new Vector3(115, 3, 225), 3.8f)
                },
                new List<CutsceneShot>
                {
                    Shot("Veer", "That clears my name in Kushalgarh. Next stop: Banswara Highway!", new Vector3(8, 12, -32), new Vector3(26, 8, -28), new Vector3(18, 3, -18), 3.8f)
                });

            var player = GameObject.Find("Player_Veer");
            Transform pTf = player != null ? player.transform : null;

            // 2. Wire SaveSystem under _Managers
            var managers = GameObject.Find("_Managers") ?? new GameObject("_Managers");
            var save = managers.GetComponent<SaveSystem>() ?? managers.AddComponent<SaveSystem>();
            save.Configure(pTf);

            // 3. Wire CutscenePlayer & MissionManager under _MissionSystem
            var oldMs = GameObject.Find("_MissionSystem");
            if (oldMs != null) Object.DestroyImmediate(oldMs);
            var msGo = new GameObject("_MissionSystem");
            var cp = msGo.AddComponent<CutscenePlayer>();
            var mm = msGo.AddComponent<MissionManager>();
            mm.Configure(new List<MissionDefinition> { m1, m2, m3, m4 }, pTf);

            // 4. Wire Mission Banner, Letterbox Overlay & Pause Save/Load UI
            WirePhase7Hud(cp);

            AssetDatabase.SaveAssets();
            EditorSceneManager.SaveScene(EditorSceneManager.GetActiveScene(), Phase3ScenePath);
            if (!Application.isBatchMode) EditorUtility.DisplayDialog(
                "HomeTown Story — Phase 7 Ready",
                $"Added Missions 1–4, Letterbox Cutscenes & Atomic 3-Slot Save System to {Phase3ScenePath}:\n• M1: Shop Opening (+₹1,200)\n• M2: Server Down — Monsoon race (+₹2,500)\n• M3: The Fake File (+₹3,800)\n• M4: First FIR — Arrest/Court tutorial (+₹5,000)\n• Atomic .tmp/.bak Save & Load in Pause Menu",
                "OK");
        }

        private static void WirePhase7Hud(CutscenePlayer cp)
        {
            var hud = Object.FindFirstObjectByType<MobileHUDController>();
            if (hud == null) return;
            var safe = hud.transform.Find("SafeArea") as RectTransform;
            if (safe == null) return;

            var oldBanner = safe.Find("MissionBanner");
            if (oldBanner != null) Object.DestroyImmediate(oldBanner.gameObject);
            var oldLetter = safe.Find("LetterboxOverlay");
            if (oldLetter != null) Object.DestroyImmediate(oldLetter.gameObject);
            var oldToast = safe.Find("SaveToast");
            if (oldToast != null) Object.DestroyImmediate(oldToast.gameObject);

            Font font = Resources.GetBuiltinResource<Font>("LegacyRuntime.ttf");

            // Top-center Mission Banner
            var banner = MakeBox("MissionBanner", safe, new Vector2(0.5f, 1f), new Vector2(0f, -34f), new Vector2(420f, 48f), new Color(0.05f, 0.08f, 0.13f, 0.88f));
            var mTitle = MakeText("Title", banner.transform, new Vector2(0f, 10f), 12, new Color(0.98f, 0.78f, 0.24f), "SHOP OPENING", font);
            var mObj = MakeText("Obj", banner.transform, new Vector2(0f, -9f), 11, Color.white, "", font);
            var skipM = MakeBtn("SKIP", banner.transform, new Vector2(174f, 0f), new Vector2(62f, 26f), new Color(0.74f, 0.34f, 0.22f), hud.OnSkipMissionTap, font);
            skipM.SetActive(false);

            // Subtle Toast Text (mission reward / save confirmation)
            var toastGo = new GameObject("SaveToast", typeof(RectTransform), typeof(Text));
            toastGo.transform.SetParent(safe, false);
            var trt = toastGo.GetComponent<RectTransform>();
            trt.anchorMin = new Vector2(0.5f, 1f); trt.anchorMax = new Vector2(0.5f, 1f);
            trt.anchoredPosition = new Vector2(0f, -68f); trt.sizeDelta = new Vector2(360f, 20f);
            var toast = toastGo.GetComponent<Text>();
            toast.font = font; toast.fontSize = 11; toast.color = new Color(0.28f, 0.90f, 0.50f);
            toast.alignment = TextAnchor.MiddleCenter; toast.fontStyle = FontStyle.Bold; toast.raycastTarget = false;
            toast.text = string.Empty;

            // Letterbox Cutscene Overlay + SKIP button
            var letter = new GameObject("LetterboxOverlay", typeof(RectTransform)).GetComponent<RectTransform>();
            letter.SetParent(safe, false);
            letter.anchorMin = Vector2.zero; letter.anchorMax = Vector2.one;
            letter.offsetMin = Vector2.zero; letter.offsetMax = Vector2.zero;
            var topBar = MakeBox("TopBar", letter, new Vector2(0.5f, 1f), new Vector2(0f, -34f), new Vector2(2400f, 68f), Color.black);
            MakeBox("BotBar", letter, new Vector2(0.5f, 0f), new Vector2(0f, 34f), new Vector2(2400f, 68f), Color.black);
            MakeBtn("SKIP CUTSCENE", topBar.transform, new Vector2(490f, 0f), new Vector2(146f, 34f), new Color(0.18f, 0.24f, 0.34f, 0.92f), hud.OnSkipCutsceneTap, font);

            var cam = Camera.main;
            cp.Configure(letter.gameObject, cam, cam != null ? cam.GetComponent<ThirdPersonCamera>() : null);
            hud.BindMissionHud(banner, mTitle, mObj, skipM, toast);

            // Pause-menu Save / Load Slot 1 row
            var pause = safe.Find("PausePanel") as RectTransform;
            if (pause != null)
            {
                var oldRow = pause.Find("Phase7SaveRow");
                if (oldRow != null) Object.DestroyImmediate(oldRow.gameObject);
                var row = new GameObject("Phase7SaveRow", typeof(RectTransform));
                row.transform.SetParent(pause, false);
                var rrt = row.GetComponent<RectTransform>();
                rrt.anchorMin = new Vector2(0.5f, 0.5f); rrt.anchorMax = new Vector2(0.5f, 0.5f);
                rrt.anchoredPosition = new Vector2(0f, -196f); rrt.sizeDelta = new Vector2(390f, 36f);

                MakeBtn("SAVE SLOT 1", row.transform, new Vector2(-96f, 0f), new Vector2(174f, 32f), new Color(0.16f, 0.58f, 0.38f), hud.OnSaveSlot1, font);
                MakeBtn("LOAD SLOT 1", row.transform, new Vector2(96f, 0f), new Vector2(174f, 32f), new Color(0.22f, 0.44f, 0.72f), hud.OnLoadSlot1, font);
            }
        }

        private static MissionDefinition MakeMission(string id, string title, string giver, string summary, int money, int respect, float timeLimit, List<MissionObjective> objs, List<CutsceneShot> intro, List<CutsceneShot> outro)
        {
            var m = LoadOrCreate<MissionDefinition>($"{MissionsDir}/Mission_{id}.asset");
            m.missionId = id; m.title = title; m.giverName = giver; m.summary = summary;
            m.rewardMoney = money; m.rewardRespect = respect; m.timeLimitSeconds = timeLimit;
            m.objectives = objs; m.introShots = intro; m.outroShots = outro;
            EditorUtility.SetDirty(m);
            return m;
        }

        private static MissionObjective Obj(string text, Vector3 pos, float r, bool forceW = false, WeatherType w = WeatherType.Clear, int stars = 0)
        {
            return new MissionObjective { instruction = text, worldPosition = pos, triggerRadiusMeters = r, forceWeatherOnStart = forceW, forcedWeather = w, triggerWantedStars = stars };
        }

        private static CutsceneShot Shot(string speaker, string sub, Vector3 s, Vector3 e, Vector3 look, float dur)
        {
            return new CutsceneShot { speaker = speaker, subtitle = sub, cameraStartPos = s, cameraEndPos = e, lookTarget = look, durationSeconds = dur };
        }

        private static GameObject MakeBox(string name, Transform parent, Vector2 anchor, Vector2 pos, Vector2 size, Color col)
        {
            var go = new GameObject(name, typeof(RectTransform), typeof(Image));
            go.transform.SetParent(parent, false);
            var rt = go.GetComponent<RectTransform>();
            rt.anchorMin = anchor; rt.anchorMax = anchor; rt.anchoredPosition = pos; rt.sizeDelta = size;
            go.GetComponent<Image>().color = col;
            return go;
        }

        private static Text MakeText(string name, Transform parent, Vector2 pos, int size, Color col, string val, Font font)
        {
            var go = new GameObject(name, typeof(RectTransform), typeof(Text));
            go.transform.SetParent(parent, false);
            var rt = go.GetComponent<RectTransform>();
            rt.anchoredPosition = pos; rt.sizeDelta = new Vector2(360f, 20f);
            var t = go.GetComponent<Text>();
            t.font = font; t.fontSize = size; t.color = col; t.alignment = TextAnchor.MiddleCenter;
            t.fontStyle = FontStyle.Bold; t.text = val; t.raycastTarget = false;
            return t;
        }

        private static GameObject MakeBtn(string label, Transform parent, Vector2 pos, Vector2 size, Color col, UnityEngine.Events.UnityAction onClick, Font font)
        {
            var go = new GameObject("Btn_" + label, typeof(RectTransform), typeof(Image), typeof(Button));
            go.transform.SetParent(parent, false);
            var rt = go.GetComponent<RectTransform>();
            rt.anchoredPosition = pos; rt.sizeDelta = size;
            go.GetComponent<Image>().color = col;
            go.GetComponent<Button>().onClick.AddListener(onClick);
            var txt = MakeText("Lbl", go.transform, Vector2.zero, 11, Color.white, label, font);
            txt.rectTransform.anchorMin = Vector2.zero; txt.rectTransform.anchorMax = Vector2.one;
            txt.rectTransform.offsetMin = Vector2.zero; txt.rectTransform.offsetMax = Vector2.zero;
            return go;
        }

        private static T LoadOrCreate<T>(string path) where T : ScriptableObject
        {
            var existing = AssetDatabase.LoadAssetAtPath<T>(path);
            if (existing != null) return existing;
            var asset = ScriptableObject.CreateInstance<T>();
            AssetDatabase.CreateAsset(asset, path);
            return asset;
        }
    }
}
#endif
