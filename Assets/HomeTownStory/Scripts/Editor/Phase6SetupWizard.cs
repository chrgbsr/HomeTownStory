#if UNITY_EDITOR
using System.IO;
using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;
using UnityEngine.UI;
using HomeTownStory.Core;
using HomeTownStory.Player;
using HomeTownStory.Police;
using HomeTownStory.UI;

namespace HomeTownStory.Editor
{
    public static class Phase6SetupWizard
    {
        private const string RootDir = "Assets/HomeTownStory";
        private const string ConfigDir = RootDir + "/Config";
        private const string MatDir = RootDir + "/Materials";
        private const string Phase3ScenePath = RootDir + "/Scenes/Phase3_KushalgarhGreybox.unity";

        [MenuItem("HomeTown Story/Phase 6/Add Police, Wanted Level & Court Cases")]
        public static void BuildPhase6()
        {
            if (!File.Exists(Phase3ScenePath))
            {
                if (!Application.isBatchMode) EditorUtility.DisplayDialog(
                    "Phase 3 Required",
                    "Run Phases 3–5 first so Phase3_KushalgarhGreybox.unity exists.",
                    "OK");
                return;
            }

            Directory.CreateDirectory(ConfigDir);
            Directory.CreateDirectory(MatDir);
            EditorSceneManager.OpenScene(Phase3ScenePath, OpenSceneMode.Single);

            var wantedCfg = LoadOrCreate<WantedConfig>(ConfigDir + "/WantedConfig.asset");
            EditorUtility.SetDirty(wantedCfg);

            // 1. Ensure PlayerWallet exists under _Managers
            var managers = GameObject.Find("_Managers") ?? new GameObject("_Managers");
            if (managers.GetComponent<PlayerWallet>() == null) managers.AddComponent<PlayerWallet>();

            // 2. Wire WantedManager with distinct Khaki/Navy police uniform materials
            var oldPolice = GameObject.Find("_PoliceSystem");
            if (oldPolice != null) Object.DestroyImmediate(oldPolice);
            var policeGo = new GameObject("_PoliceSystem");
            var khakiMat = MakeMat("PoliceKhakiMat", new Color(0.76f, 0.68f, 0.46f), 0.72f);
            var navyMat = MakeMat("PoliceNavyMat", new Color(0.14f, 0.20f, 0.34f), 0.68f);

            var player = GameObject.Find("Player_Veer");
            Transform pTf = player != null ? player.transform : null;
            PlayerController pc = player != null ? player.GetComponent<PlayerController>() : null;
            policeGo.AddComponent<WantedManager>().Configure(wantedCfg, pTf, pc, khakiMat, navyMat);

            // 3. Wire Wanted Stars, Money HUD, Pause test buttons & Court Hearing Panel
            WirePoliceAndCourtHud(policeGo);

            AssetDatabase.SaveAssets();
            EditorSceneManager.SaveScene(EditorSceneManager.GetActiveScene(), Phase3ScenePath);
            if (!Application.isBatchMode) EditorUtility.DisplayDialog(
                "HomeTown Story — Phase 6 Ready",
                $"Added Police, 5-Star Wanted Level & Court Cases to {Phase3ScenePath}:\n• Witness-only crimes & 20–90s escape timers\n• Pooled police units + 5-star patrol helicopter\n• Arrest → FIR → Bail / Lawyer (₹250/₹800/₹2000) / Community Service / Jail Skip\n• Wallet (₹) & Wanted Stars HUD + Pause test buttons",
                "OK");
        }

        private static void WirePoliceAndCourtHud(GameObject policeGo)
        {
            var hud = Object.FindFirstObjectByType<MobileHUDController>();
            if (hud == null) return;
            var safe = hud.transform.Find("SafeArea") as RectTransform;
            if (safe == null) return;

            var oldHud = safe.Find("PoliceHUD");
            if (oldHud != null) Object.DestroyImmediate(oldHud.gameObject);
            var oldCourt = safe.Find("CourtCasePanel");
            if (oldCourt != null) Object.DestroyImmediate(oldCourt.gameObject);

            Font font = Resources.GetBuiltinResource<Font>("LegacyRuntime.ttf");

            // Money & Wanted Stars cluster (below Clock chip on top-left)
            var pHud = new GameObject("PoliceHUD", typeof(RectTransform)).GetComponent<RectTransform>();
            pHud.SetParent(safe, false);
            pHud.anchorMin = new Vector2(0f, 1f); pHud.anchorMax = new Vector2(0f, 1f);
            pHud.anchoredPosition = new Vector2(104f, -162f); pHud.sizeDelta = new Vector2(180f, 60f);

            var moneyTxt = MakeText("Money", pHud, new Vector2(0f, 18f), 15, new Color(0.26f, 0.88f, 0.44f), "₹ 5,000", font);
            moneyTxt.alignment = TextAnchor.MiddleLeft;
            var starsTxt = MakeText("Stars", pHud, new Vector2(0f, -2f), 17, new Color(0.58f, 0.64f, 0.72f, 0.45f), "☆ ☆ ☆ ☆ ☆", font);
            starsTxt.alignment = TextAnchor.MiddleLeft;
            var statusTxt = MakeText("Status", pHud, new Vector2(0f, -22f), 10, new Color(0.98f, 0.76f, 0.24f), "", font);
            statusTxt.alignment = TextAnchor.MiddleLeft;
            hud.BindPoliceHud(moneyTxt, starsTxt, statusTxt);

            // Interactive Court Case & Arrest Overlay
            var courtPanel = new GameObject("CourtCasePanel", typeof(RectTransform), typeof(Image));
            courtPanel.transform.SetParent(safe, false);
            var crt = courtPanel.GetComponent<RectTransform>();
            crt.anchorMin = new Vector2(0.5f, 0.5f); crt.anchorMax = new Vector2(0.5f, 0.5f);
            crt.anchoredPosition = Vector2.zero; crt.sizeDelta = new Vector2(540f, 350f);
            courtPanel.GetComponent<Image>().color = new Color(0.05f, 0.07f, 0.12f, 0.96f);

            var court = policeGo.AddComponent<CourtCaseSystem>();
            var header = MakeText("Header", courtPanel.transform, new Vector2(0f, 134f), 20, new Color(0.98f, 0.34f, 0.28f), "ARRESTED", font);
            var body = MakeText("Body", courtPanel.transform, new Vector2(0f, 52f), 14, Color.white, "", font);
            body.rectTransform.sizeDelta = new Vector2(490f, 120f);
            var verdict = MakeText("Verdict", courtPanel.transform, new Vector2(0f, -138f), 13, new Color(0.96f, 0.76f, 0.28f), "", font);
            verdict.rectTransform.sizeDelta = new Vector2(490f, 36f);

            MakeBtn("PAY BAIL", courtPanel.transform, new Vector2(-170f, -28f), new Vector2(150f, 38f), new Color(0.16f, 0.56f, 0.34f), court.OnPayBail, font);
            MakeBtn("COMMUNITY SVC", courtPanel.transform, new Vector2(0f, -28f), new Vector2(150f, 38f), new Color(0.22f, 0.48f, 0.74f), court.OnCommunityService, font);
            MakeBtn("JAIL SKIP (6H)", courtPanel.transform, new Vector2(170f, -28f), new Vector2(150f, 38f), new Color(0.46f, 0.36f, 0.28f), court.OnJailTimeSkip, font);

            MakeBtn("LAWYER ₹250", courtPanel.transform, new Vector2(-170f, -82f), new Vector2(150f, 36f), new Color(0.32f, 0.36f, 0.46f), court.OnHireCheapLawyer, font);
            MakeBtn("LAWYER ₹800", courtPanel.transform, new Vector2(0f, -82f), new Vector2(150f, 36f), new Color(0.34f, 0.40f, 0.58f), court.OnHireNormalLawyer, font);
            MakeBtn("EXPERT ₹2000", courtPanel.transform, new Vector2(170f, -82f), new Vector2(150f, 36f), new Color(0.68f, 0.48f, 0.16f), court.OnHireExpertLawyer, font);

            court.Bind(courtPanel, header, body, verdict);
            courtPanel.SetActive(false);

            // Pause-menu quick test buttons for 1-5 stars & arrest flow
            var pause = safe.Find("PausePanel") as RectTransform;
            if (pause != null)
            {
                var oldRow = pause.Find("Phase6PoliceRow");
                if (oldRow != null) Object.DestroyImmediate(oldRow.gameObject);
                var row = new GameObject("Phase6PoliceRow", typeof(RectTransform));
                row.transform.SetParent(pause, false);
                var rrt = row.GetComponent<RectTransform>();
                rrt.anchorMin = new Vector2(0.5f, 0.5f); rrt.anchorMax = new Vector2(0.5f, 0.5f);
                rrt.anchoredPosition = new Vector2(0f, -156f); rrt.sizeDelta = new Vector2(390f, 36f);

                MakeBtn("+1 STAR", row.transform, new Vector2(-128f, 0f), new Vector2(118f, 32f), new Color(0.86f, 0.26f, 0.24f), hud.AddWantedStarTest, font);
                MakeBtn("CLEAR ★", row.transform, new Vector2(0f, 0f), new Vector2(118f, 32f), new Color(0.18f, 0.62f, 0.42f), hud.ClearWantedTest, font);
                MakeBtn("ARREST", row.transform, new Vector2(128f, 0f), new Vector2(118f, 32f), new Color(0.24f, 0.36f, 0.68f), hud.TriggerArrestTest, font);
            }
        }

        private static Text MakeText(string name, Transform parent, Vector2 pos, int size, Color col, string val, Font font)
        {
            var go = new GameObject(name, typeof(RectTransform), typeof(Text));
            go.transform.SetParent(parent, false);
            var rt = go.GetComponent<RectTransform>();
            rt.anchoredPosition = pos; rt.sizeDelta = new Vector2(210f, 24f);
            var t = go.GetComponent<Text>();
            t.font = font; t.fontSize = size; t.color = col;
            t.alignment = TextAnchor.MiddleCenter; t.fontStyle = FontStyle.Bold;
            t.text = val; t.raycastTarget = false;
            return t;
        }

        private static void MakeBtn(string label, Transform parent, Vector2 pos, Vector2 size, Color col, UnityEngine.Events.UnityAction onClick, Font font)
        {
            var go = new GameObject("Btn_" + label, typeof(RectTransform), typeof(Image), typeof(Button));
            go.transform.SetParent(parent, false);
            var rt = go.GetComponent<RectTransform>();
            rt.anchoredPosition = pos; rt.sizeDelta = size;
            go.GetComponent<Image>().color = col;
            go.GetComponent<Button>().onClick.AddListener(onClick);
            var txt = MakeText("Lbl", go.transform, Vector2.zero, 12, Color.white, label, font);
            txt.rectTransform.anchorMin = Vector2.zero; txt.rectTransform.anchorMax = Vector2.one;
            txt.rectTransform.offsetMin = Vector2.zero; txt.rectTransform.offsetMax = Vector2.zero;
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
