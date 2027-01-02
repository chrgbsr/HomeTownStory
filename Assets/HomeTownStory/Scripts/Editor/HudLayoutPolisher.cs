#if UNITY_EDITOR
using System.IO;
using UnityEditor;
using UnityEngine;
using UnityEngine.EventSystems;
using UnityEngine.InputSystem.UI;
using UnityEngine.UI;
using HomeTownStory.UI;

namespace HomeTownStory.Editor
{
    /// <summary>
    /// Modern rounded mobile HUD polish pass for HomeTown Story V2:
    /// - Generates crisp anti-aliased RoundedCard & CircleBtn PNG Sprites
    /// - Fixes overlapping button zones & expands PausePanel so all rows fit cleanly
    /// - Moves LookPad behind all buttons
    /// - Wires InputSystemUIInputModule.AssignDefaultActions() & HudRuntimeBinder
    /// </summary>
    public static class HudLayoutPolisher
    {
        private const string UiTexDir = "Assets/HomeTownStory/Textures/UI";

        [MenuItem("HomeTown Story/Fixes/Polish Mobile HUD Layout & Buttons")]
        public static void Polish()
        {
            Directory.CreateDirectory(UiTexDir);
            var roundSprite = CreateRoundedSprite(UiTexDir + "/RoundedCard.png", 64, 16);
            var circleSprite = CreateCircleSprite(UiTexDir + "/CircleBtn.png", 96);

            // 1. Fix EventSystem default UI Input Actions
            var es = Object.FindFirstObjectByType<EventSystem>();
            if (es != null)
            {
                var uiMod = es.GetComponent<InputSystemUIInputModule>();
                if (uiMod != null) uiMod.AssignDefaultActions();
            }

            var hud = Object.FindFirstObjectByType<MobileHUDController>();
            if (hud == null) return;
            if (hud.GetComponent<HudRuntimeBinder>() == null)
                hud.gameObject.AddComponent<HudRuntimeBinder>();

            var safe = hud.transform.Find("SafeArea") as RectTransform;
            if (safe == null) return;

            // 2. Keep LookPad behind all interactive buttons
            var lookPad = safe.Find("LookPad");
            if (lookPad != null) lookPad.SetAsFirstSibling();

            // 3. Apply rounded card & circular button sprites across HUD
            foreach (var img in safe.GetComponentsInChildren<Image>(true))
            {
                if (img == null || img.name == "LookPad" || img.name == "Crosshair" || img.name.EndsWith("_Fill"))
                    continue;
                string n = img.gameObject.name;
                if (n == "Btn_JUMP" || n == "Btn_FIRE" || n == "Joystick" || n == "Knob" || n == "NorthBadge")
                {
                    img.sprite = circleSprite;
                    img.type = Image.Type.Simple;
                }
                else
                {
                    img.sprite = roundSprite;
                    img.type = Image.Type.Sliced;
                    img.pixelsPerUnitMultiplier = 1.6f;
                }
            }

            // 4. Clean non-overlapping positions on 1280x720 landscape safe-area
            SetRect(safe.Find("Btn_PAUSE"), new Vector2(1, 1), new Vector2(-42, -34), new Vector2(60, 42));
            SetRect(safe.Find("Btn_CAM"), new Vector2(1, 1), new Vector2(-112, -34), new Vector2(66, 42));
            SetRect(safe.Find("Btn_PHONE"), new Vector2(1, 1), new Vector2(-190, -34), new Vector2(78, 42));
            SetRect(safe.Find("MinimapCard"), new Vector2(1, 1), new Vector2(-94, -156), new Vector2(156, 174));

            // Ergonomic right-thumb combat/jump arc
            SetRect(safe.Find("Btn_JUMP"), new Vector2(1, 0), new Vector2(-78, 86), new Vector2(90, 90));
            SetRect(safe.Find("CombatHUD/Btn_FIRE"), new Vector2(1, 0), new Vector2(-188, 92), new Vector2(94, 94));
            SetRect(safe.Find("CombatHUD/Btn_AIM"), new Vector2(1, 0), new Vector2(-290, 78), new Vector2(76, 54));
            SetRect(safe.Find("CombatHUD/Btn_RELOAD"), new Vector2(1, 0), new Vector2(-188, 174), new Vector2(96, 36));
            SetRect(safe.Find("CombatHUD/WeaponBadge"), new Vector2(1, 0), new Vector2(-128, 224), new Vector2(204, 38));

            // Move VehicleHUD neatly to bottom-center so it never collides with MissionBanner
            SetRect(safe.Find("VehicleHUD"), new Vector2(0.5f, 0), new Vector2(0, 76), new Vector2(620, 44));

            // Expand PausePanel so ALL 5 rows fit inside the rounded dark glass card!
            var pause = safe.Find("PausePanel") as RectTransform;
            if (pause != null)
            {
                pause.sizeDelta = new Vector2(520, 470);
                SetRect(pause.Find("PresetLabel"), new Vector2(0.5f, 0.5f), new Vector2(0, 188), new Vector2(460, 30));
                SetRect(pause.Find("Btn_LOW"), new Vector2(0.5f, 0.5f), new Vector2(-150, 134), new Vector2(92, 40));
                SetRect(pause.Find("Btn_MED"), new Vector2(0.5f, 0.5f), new Vector2(-50, 134), new Vector2(92, 40));
                SetRect(pause.Find("Btn_HIGH"), new Vector2(0.5f, 0.5f), new Vector2(50, 134), new Vector2(92, 40));
                SetRect(pause.Find("Btn_AUTO"), new Vector2(0.5f, 0.5f), new Vector2(150, 134), new Vector2(92, 40));
                SetRect(pause.Find("Phase4EnvRow"), new Vector2(0.5f, 0.5f), new Vector2(0, 74), new Vector2(420, 38));
                SetRect(pause.Find("Phase6PoliceRow"), new Vector2(0.5f, 0.5f), new Vector2(0, 22), new Vector2(420, 38));
                SetRect(pause.Find("Phase7SaveRow"), new Vector2(0.5f, 0.5f), new Vector2(0, -30), new Vector2(420, 38));
                SetRect(pause.Find("Phase8TravelRow"), new Vector2(0.5f, 0.5f), new Vector2(0, -86), new Vector2(440, 38));
                SetRect(pause.Find("Btn_RESUME"), new Vector2(0.5f, 0.5f), new Vector2(0, -168), new Vector2(210, 50));
            }

            // Ensure crisp text readability & non-blocking labels
            foreach (var txt in safe.GetComponentsInChildren<Text>(true))
            {
                if (txt.GetComponent<Shadow>() == null)
                {
                    var sh = txt.gameObject.AddComponent<Shadow>();
                    sh.effectColor = new Color(0f, 0f, 0f, 0.65f);
                    sh.effectDistance = new Vector2(1f, -1f);
                }
            }

            EditorUtility.SetDirty(hud.gameObject);
            AssetDatabase.SaveAssets();
            Debug.Log("[HudLayoutPolisher] Rounded sprites, clean layout, PausePanel resize & HudRuntimeBinder applied!");
        }

        private static void SetRect(Transform t, Vector2 anchor, Vector2 pos, Vector2 size)
        {
            if (t == null) return;
            var rt = t as RectTransform;
            if (rt == null) return;
            rt.anchorMin = anchor; rt.anchorMax = anchor;
            rt.anchoredPosition = pos; rt.sizeDelta = size;
        }

        private static Sprite CreateRoundedSprite(string path, int size, int radius)
        {
            if (!File.Exists(path))
            {
                var tex = new Texture2D(size, size, TextureFormat.RGBA32, false);
                var pixels = new Color32[size * size];
                for (int y = 0; y < size; y++)
                {
                    for (int x = 0; x < size; x++)
                    {
                        float cx = x < radius ? radius : (x >= size - radius ? size - radius - 1 : x);
                        float cy = y < radius ? radius : (y >= size - radius ? size - radius - 1 : y);
                        float d = Mathf.Sqrt((x - cx) * (x - cx) + (y - cy) * (y - cy));
                        float alpha = Mathf.Clamp01(radius - d + 0.5f);
                        float rim = d > radius - 1.5f ? 0.14f : 0f;
                        byte shade = (byte)Mathf.Clamp((1f + rim) * 245f, 0, 255);
                        pixels[y * size + x] = new Color32(shade, shade, shade, (byte)(alpha * 255f));
                    }
                }
                tex.SetPixels32(pixels);
                tex.Apply();
                File.WriteAllBytes(path, tex.EncodeToPNG());
                Object.DestroyImmediate(tex);
                AssetDatabase.ImportAsset(path, ImportAssetOptions.ForceUpdate);
            }

            var imp = AssetImporter.GetAtPath(path) as TextureImporter;
            if (imp != null)
            {
                imp.textureType = TextureImporterType.Sprite;
                imp.spriteBorder = new Vector4(radius + 2, radius + 2, radius + 2, radius + 2);
                imp.SaveAndReimport();
            }
            return AssetDatabase.LoadAssetAtPath<Sprite>(path);
        }

        private static Sprite CreateCircleSprite(string path, int size)
        {
            if (!File.Exists(path))
            {
                var tex = new Texture2D(size, size, TextureFormat.RGBA32, false);
                var pixels = new Color32[size * size];
                float r = size * 0.5f - 1.5f;
                float c = (size - 1) * 0.5f;
                for (int y = 0; y < size; y++)
                {
                    for (int x = 0; x < size; x++)
                    {
                        float d = Mathf.Sqrt((x - c) * (x - c) + (y - c) * (y - c));
                        float alpha = Mathf.Clamp01(r - d + 0.8f);
                        pixels[y * size + x] = new Color32(255, 255, 255, (byte)(alpha * 255f));
                    }
                }
                tex.SetPixels32(pixels);
                tex.Apply();
                File.WriteAllBytes(path, tex.EncodeToPNG());
                Object.DestroyImmediate(tex);
                AssetDatabase.ImportAsset(path, ImportAssetOptions.ForceUpdate);
            }

            var imp = AssetImporter.GetAtPath(path) as TextureImporter;
            if (imp != null)
            {
                imp.textureType = TextureImporterType.Sprite;
                imp.SaveAndReimport();
            }
            return AssetDatabase.LoadAssetAtPath<Sprite>(path);
        }
    }
}
#endif
