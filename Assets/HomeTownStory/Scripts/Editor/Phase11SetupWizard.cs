#if UNITY_EDITOR
using System.IO;
using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;
using UnityEngine.UI;
using HomeTownStory.Audio;
using HomeTownStory.Core;
using HomeTownStory.Player;
using HomeTownStory.UI;

namespace HomeTownStory.Editor
{
    public static class Phase11SetupWizard
    {
        private const string Phase3ScenePath = "Assets/HomeTownStory/Scenes/Phase3_KushalgarhGreybox.unity";

        [MenuItem("HomeTown Story/Phase 11/Add Cheats, Phone UI, Radio & Art Pass")]
        public static void BuildPhase11()
        {
            if (!File.Exists(Phase3ScenePath))
            {
                if (!Application.isBatchMode) EditorUtility.DisplayDialog("Phase 3 Required", "Run Phases 3–10 first.", "OK");
                return;
            }

            EditorSceneManager.OpenScene(Phase3ScenePath, OpenSceneMode.Single);

            var player = GameObject.Find("Player_Veer");
            Transform pTf = player != null ? player.transform : null;
            PlayerController pc = player != null ? player.GetComponent<PlayerController>() : null;

            // 1. Add CheatManager & RadioSystem under _Managers
            var managers = GameObject.Find("_Managers") ?? new GameObject("_Managers");
            var cm = managers.GetComponent<CheatManager>() ?? managers.AddComponent<CheatManager>();
            cm.Configure(pTf, pc);
            if (managers.GetComponent<RadioSystem>() == null) managers.AddComponent<RadioSystem>();

            // 2. Art Pass: warm golden-hour Rajasthan sunlight contrast + clean fog balance
            var sun = RenderSettings.sun;
            if (sun != null)
            {
                sun.shadows = LightShadows.Soft;
                sun.shadowStrength = 0.72f;
                sun.shadowBias = 0.05f;
                sun.shadowNormalBias = 0.4f;
            }
            RenderSettings.ambientMode = UnityEngine.Rendering.AmbientMode.Flat;

            // 3. Build Modern In-Game Phone UI (Cheat Dialpad, Radio, Funny Jobs & Plot Builder!)
            WirePhoneUi();

            AssetDatabase.SaveAssets();
            EditorSceneManager.SaveScene(EditorSceneManager.GetActiveScene(), Phase3ScenePath);
            if (!Application.isBatchMode) EditorUtility.DisplayDialog(
                "HomeTown Story — Phase 11 Ready",
                $"Added to {Phase3ScenePath}:\n• All 14 Section 13 Cheat Codes (FULLHEALTH, PAISA, ALLGUNS, NOPOLICE, MOREPOLICE, SUPERCAR, UDANKHATOLA, JETPACK, BARISH, RAAT/DIN, MOONJUMP, BHOOTNIGHT, INFINITEFUEL, SLOWMO)\n• 5 Original Radio Stations (Folk, Shanti, Pop, Retro, News Comedy)\n• Modern Phone UI with Funny Job & Grid Plot Builder triggers\n• Warm Rajasthan soft-shadow Art Pass",
                "OK");
        }

        private static void WirePhoneUi()
        {
            var hud = Object.FindFirstObjectByType<MobileHUDController>();
            if (hud == null) return;
            var safe = hud.transform.Find("SafeArea") as RectTransform;
            if (safe == null) return;

            var oldBtn = safe.Find("Btn_PHONE");
            if (oldBtn != null) Object.DestroyImmediate(oldBtn.gameObject);
            var oldPanel = safe.Find("PhonePanel");
            if (oldPanel != null) Object.DestroyImmediate(oldPanel.gameObject);

            Font font = Resources.GetBuiltinResource<Font>("LegacyRuntime.ttf");
            var ctrl = hud.gameObject.GetComponent<PhoneUiController>() ?? hud.gameObject.AddComponent<PhoneUiController>();

            // Floating top-right PHONE toggle (left of CAM button)
            var phoneBtn = MakeBtn("PHONE", safe, new Vector2(1f, 1f), new Vector2(-176f, -44f), new Vector2(76f, 44f), new Color(0.14f, 0.56f, 0.44f, 0.92f), ctrl.TogglePhone, font);

            // Modern dark-glass Phone Drawer
            var panel = new GameObject("PhonePanel", typeof(RectTransform), typeof(Image));
            panel.transform.SetParent(safe, false);
            var prt = panel.GetComponent<RectTransform>();
            prt.anchorMin = new Vector2(0.5f, 0.5f); prt.anchorMax = new Vector2(0.5f, 0.5f);
            prt.anchoredPosition = Vector2.zero; prt.sizeDelta = new Vector2(460f, 380f);
            panel.GetComponent<Image>().color = new Color(0.05f, 0.08f, 0.13f, 0.96f);

            MakeText("Title", panel.transform, new Vector2(0f, 162f), 17, new Color(0.98f, 0.78f, 0.24f), "HOMETOWN PHONE  •  CHEATS & RADIO", font);

            // InputField for typing any cheat code
            var inGo = new GameObject("CodeInput", typeof(RectTransform), typeof(Image), typeof(InputField));
            inGo.transform.SetParent(panel.transform, false);
            var irt = inGo.GetComponent<RectTransform>();
            irt.anchoredPosition = new Vector2(-58f, 118f); irt.sizeDelta = new Vector2(280f, 36f);
            inGo.GetComponent<Image>().color = new Color(0.12f, 0.16f, 0.24f);
            var inputTxt = MakeText("Text", inGo.transform, Vector2.zero, 14, Color.white, "", font);
            var field = inGo.GetComponent<InputField>();
            field.textComponent = inputTxt;

            MakeBtn("DIAL", panel.transform, new Vector2(0.5f, 0.5f), new Vector2(142f, 118f), new Vector2(104f, 36f), new Color(0.18f, 0.64f, 0.42f), ctrl.SubmitCode, font);

            // Quick-tap Cheat Chips
            MakeBtn("PAISA", panel.transform, new Vector2(0.5f, 0.5f), new Vector2(-144f, 64f), new Vector2(126f, 32f), new Color(0.20f, 0.30f, 0.42f), ctrl.QuickPaisa, font);
            MakeBtn("FULLHP", panel.transform, new Vector2(0.5f, 0.5f), new Vector2(0f, 64f), new Vector2(126f, 32f), new Color(0.20f, 0.30f, 0.42f), ctrl.QuickFullHealth, font);
            MakeBtn("SUPERCAR", panel.transform, new Vector2(0.5f, 0.5f), new Vector2(144f, 64f), new Vector2(126f, 32f), new Color(0.20f, 0.30f, 0.42f), ctrl.QuickSupercar, font);

            MakeBtn("HELI", panel.transform, new Vector2(0.5f, 0.5f), new Vector2(-144f, 22f), new Vector2(126f, 32f), new Color(0.20f, 0.30f, 0.42f), ctrl.QuickHeli, font);
            MakeBtn("BARISH", panel.transform, new Vector2(0.5f, 0.5f), new Vector2(0f, 22f), new Vector2(126f, 32f), new Color(0.20f, 0.30f, 0.42f), ctrl.QuickRain, font);
            MakeBtn("SLOWMO", panel.transform, new Vector2(0.5f, 0.5f), new Vector2(144f, 22f), new Vector2(126f, 32f), new Color(0.20f, 0.30f, 0.42f), ctrl.QuickSlowMo, font);

            // Radio & Funny Job row
            var radioBtn = MakeBtn("RADIO: OFF", panel.transform, new Vector2(0.5f, 0.5f), new Vector2(-96f, -32f), new Vector2(204f, 36f), new Color(0.58f, 0.32f, 0.16f), ctrl.CycleRadio, font);
            MakeBtn("FUNNY JOB", panel.transform, new Vector2(0.5f, 0.5f), new Vector2(114f, -32f), new Vector2(180f, 36f), new Color(0.24f, 0.48f, 0.72f), ctrl.StartFunnyJob, font);

            // Grid Plot Builder row
            MakeBtn("PIECE", panel.transform, new Vector2(0.5f, 0.5f), new Vector2(-150f, -82f), new Vector2(92f, 34f), new Color(0.32f, 0.36f, 0.44f), ctrl.BuildCycle, font);
            MakeBtn("ROT 90°", panel.transform, new Vector2(0.5f, 0.5f), new Vector2(-50f, -82f), new Vector2(92f, 34f), new Color(0.32f, 0.36f, 0.44f), ctrl.BuildRotate, font);
            MakeBtn("PLACE", panel.transform, new Vector2(0.5f, 0.5f), new Vector2(50f, -82f), new Vector2(92f, 34f), new Color(0.16f, 0.58f, 0.38f), ctrl.BuildPlace, font);
            MakeBtn("DELETE", panel.transform, new Vector2(0.5f, 0.5f), new Vector2(150f, -82f), new Vector2(92f, 34f), new Color(0.74f, 0.24f, 0.22f), ctrl.BuildDelete, font);

            var status = MakeText("Status", panel.transform, new Vector2(0f, -126f), 12, new Color(0.84f, 0.90f, 0.96f), "Cheats mark save & disable achievements.", font);
            MakeBtn("CLOSE", panel.transform, new Vector2(0.5f, 0.5f), new Vector2(0f, -162f), new Vector2(140f, 32f), new Color(0.78f, 0.24f, 0.24f), ctrl.TogglePhone, font);

            ctrl.Bind(panel, field, status, radioBtn.GetComponentInChildren<Text>());
        }

        private static Text MakeText(string name, Transform parent, Vector2 pos, int size, Color col, string val, Font font)
        {
            var go = new GameObject(name, typeof(RectTransform), typeof(Text));
            go.transform.SetParent(parent, false);
            var rt = go.GetComponent<RectTransform>();
            rt.anchoredPosition = pos; rt.sizeDelta = new Vector2(400f, 26f);
            var t = go.GetComponent<Text>();
            t.font = font; t.fontSize = size; t.color = col;
            t.alignment = TextAnchor.MiddleCenter; t.fontStyle = FontStyle.Bold;
            t.text = val; t.raycastTarget = false;
            return t;
        }

        private static GameObject MakeBtn(string label, Transform parent, Vector2 anchor, Vector2 pos, Vector2 size, Color col, UnityEngine.Events.UnityAction onClick, Font font)
        {
            var go = new GameObject("Btn_" + label, typeof(RectTransform), typeof(Image), typeof(Button));
            go.transform.SetParent(parent, false);
            var rt = go.GetComponent<RectTransform>();
            rt.anchorMin = anchor; rt.anchorMax = anchor; rt.anchoredPosition = pos; rt.sizeDelta = size;
            go.GetComponent<Image>().color = col;
            go.GetComponent<Button>().onClick.AddListener(onClick);
            var txt = MakeText("Lbl", go.transform, Vector2.zero, 11, Color.white, label, font);
            txt.rectTransform.anchorMin = Vector2.zero; txt.rectTransform.anchorMax = Vector2.one;
            txt.rectTransform.offsetMin = Vector2.zero; txt.rectTransform.offsetMax = Vector2.zero;
            return go;
        }
    }
}
#endif
