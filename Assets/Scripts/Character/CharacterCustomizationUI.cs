using System;
using HomeTownStory.Core;
using UnityEngine;
using UnityEngine.EventSystems;
using UnityEngine.UI;
#if ENABLE_INPUT_SYSTEM
using UnityEngine.InputSystem.UI;
#endif

namespace HomeTownStory.Character
{
    /// <summary>
    /// Landscape pre-game Character Customization screen shown before gameplay starts.
    /// Features live rotating 3D voxel preview, presets, name input, hair/accessory
    /// pickers, and color swatches for skin, hair, shirt, pants, and shoes.
    /// </summary>
    public class CharacterCustomizationUI : MonoBehaviour
    {
        private CharacterCustomizationData _draft;
        private VoxelCharacterBuilder _previewBuilder;
        private Transform _previewStage;
        private Camera _previewCam;
        private Camera _hiddenMainCam;
        private Light _hiddenMainLight;
        private Action<CharacterCustomizationData> _onPlayConfirmed;

        private Text _hairLabel;
        private Text _accLabel;
        private InputField _nameField;

        private static readonly string[] HairNames = { "Short", "Spiky", "Side Part", "Long", "Bald" };
        private static readonly string[] AccNames = { "None", "Cap", "Turban", "Shades", "Backpack" };

        public static CharacterCustomizationUI Show(CharacterCustomizationData initial, Action<CharacterCustomizationData> onPlay)
        {
            EnsureEventSystem();

            var go = new GameObject("CharacterCustomizationScreen");
            var ui = go.AddComponent<CharacterCustomizationUI>();
            ui._draft = initial != null ? initial.Clone() : new CharacterCustomizationData();
            ui._onPlayConfirmed = onPlay;
            ui.BuildCanvas();
            try
            {
                ui.BuildStage();
            }
            catch (Exception ex)
            {
                Debug.LogError($"[CharacterCustomizationUI] Stage preview failed: {ex.Message}");
            }
            return ui;
        }

        private static void EnsureEventSystem()
        {
            if (FindFirstObjectByType<EventSystem>() != null) return;
            var es = new GameObject("EventSystem");
            es.AddComponent<EventSystem>();
#if ENABLE_INPUT_SYSTEM
            es.AddComponent<InputSystemUIInputModule>();
#else
            es.AddComponent<StandaloneInputModule>();
#endif
        }

        private void BuildStage()
        {
            // Temporarily hide Main Camera & sun light so URP cleanly renders ONLY the customization preview!
            _hiddenMainCam = Camera.main;
            if (_hiddenMainCam != null) _hiddenMainCam.enabled = false;
            var mainSun = GameObject.Find("SunLight_Directional");
            if (mainSun != null)
            {
                _hiddenMainLight = mainSun.GetComponent<Light>();
                if (_hiddenMainLight != null) _hiddenMainLight.enabled = false;
            }

            _previewStage = new GameObject("PreviewStage").transform;
            _previewStage.SetParent(transform, false);
            _previewStage.position = new Vector3(0f, -50f, 0f); // Isolated below world

            // Pedestal
            var ped = GameObject.CreatePrimitive(PrimitiveType.Cylinder);
            ped.name = "Pedestal";
            ped.transform.SetParent(_previewStage, false);
            ped.transform.localPosition = new Vector3(0f, -0.15f, 0f);
            ped.transform.localScale = new Vector3(1.8f, 0.15f, 1.8f);
            ped.GetComponent<Renderer>().sharedMaterial = Palette.CreateMaterial(Palette.WallSandstone, 0.25f);
            Destroy(ped.GetComponent<Collider>());

            // Back ring wall
            var ring = GameObject.CreatePrimitive(PrimitiveType.Cylinder);
            ring.name = "PedestalRim";
            ring.transform.SetParent(_previewStage, false);
            ring.transform.localPosition = new Vector3(0f, -0.22f, 0f);
            ring.transform.localScale = new Vector3(2.1f, 0.08f, 2.1f);
            ring.GetComponent<Renderer>().sharedMaterial = Palette.CreateMaterial(Palette.AccentMarigold, 0.3f);
            Destroy(ring.GetComponent<Collider>());

            // Preview character (facing camera on +Z!)
            var charGo = new GameObject("PreviewCharacter");
            charGo.transform.SetParent(_previewStage, false);
            charGo.transform.localPosition = Vector3.zero;
            charGo.transform.localRotation = Quaternion.Euler(0f, 15f, 0f);
            _previewBuilder = charGo.AddComponent<VoxelCharacterBuilder>();
            _previewBuilder.Build(_draft);

            // Front warm key light pointing toward character face
            var lightGo = new GameObject("PreviewLight");
            lightGo.transform.SetParent(_previewStage, false);
            lightGo.transform.localRotation = Quaternion.Euler(28f, 155f, 0f);
            var lt = lightGo.AddComponent<Light>();
            lt.type = LightType.Directional;
            lt.color = Palette.SunWarm;
            lt.intensity = 1.55f;

            // Camera framing character clearly on left half of landscape screen
            var camGo = new GameObject("PreviewCamera");
            camGo.transform.SetParent(_previewStage, false);
            camGo.transform.localPosition = new Vector3(1.05f, 1.32f, 3.6f);
            camGo.transform.LookAt(_previewStage.position + new Vector3(0.62f, 0.96f, 0f));
            _previewCam = camGo.AddComponent<Camera>();
            _previewCam.clearFlags = CameraClearFlags.SolidColor;
            _previewCam.backgroundColor = Palette.SkyTop;
            _previewCam.fieldOfView = 42f;
            _previewCam.depth = 50f;
        }

        private void Update()
        {
            if (_previewBuilder != null)
                _previewBuilder.transform.Rotate(0f, 22f * Time.deltaTime, 0f, Space.Self);
        }

        private void RebuildPreview()
        {
            if (_previewBuilder != null)
                _previewBuilder.Build(_draft);
            if (_hairLabel != null)
                _hairLabel.text = $"Hair: {HairNames[Mathf.Abs(_draft.hairStyleIndex) % HairNames.Length]}";
            if (_accLabel != null)
                _accLabel.text = $"Item: {AccNames[Mathf.Abs(_draft.accessoryIndex) % AccNames.Length]}";
        }

        private void BuildCanvas()
        {
            var canvasGo = new GameObject("CustomizationCanvas");
            canvasGo.transform.SetParent(transform, false);
            var canvas = canvasGo.AddComponent<Canvas>();
            canvas.renderMode = RenderMode.ScreenSpaceOverlay;
            canvas.sortingOrder = 60;

            var scaler = canvasGo.AddComponent<CanvasScaler>();
            scaler.uiScaleMode = CanvasScaler.ScaleMode.ScaleWithScreenSize;
            scaler.referenceResolution = new Vector2(1280f, 720f);
            scaler.matchWidthOrHeight = 0.5f;
            canvasGo.AddComponent<GraphicRaycaster>();

            Font font = Palette.GetUIFont();

            // Title badge top-left
            var title = MakeText("Title", canvasGo.transform, "HOMETOWN STORY", 36, FontStyle.Bold, Palette.AccentMarigold, font);
            SetAnchor(title.rectTransform, new Vector2(0f, 1f), new Vector2(0f, 1f), new Vector2(215f, -52f), new Vector2(390f, 48f));
            title.alignment = TextAnchor.MiddleLeft;

            var sub = MakeText("Subtitle", canvasGo.transform, "Create Your Character", 20, FontStyle.Normal, Palette.TextPrimary, font);
            SetAnchor(sub.rectTransform, new Vector2(0f, 1f), new Vector2(0f, 1f), new Vector2(215f, -90f), new Vector2(390f, 32f));
            sub.alignment = TextAnchor.MiddleLeft;

            // Right control panel
            var panel = MakePanel("Panel", canvasGo.transform, Palette.PanelDark);
            SetAnchor(panel, new Vector2(1f, 0.5f), new Vector2(1f, 0.5f), new Vector2(-335f, 0f), new Vector2(610f, 650f));

            float y = -28f;

            // Name input row
            var nameLbl = MakeText("NameLbl", panel, "NAME", 16, FontStyle.Bold, Palette.TextMuted, font);
            SetAnchor(nameLbl.rectTransform, new Vector2(0f, 1f), new Vector2(0f, 1f), new Vector2(72f, y - 16f), new Vector2(100f, 32f));
            _nameField = MakeInputField("NameInput", panel, _draft.characterName, font);
            SetAnchor(_nameField.GetComponent<RectTransform>(), new Vector2(0f, 1f), new Vector2(0f, 1f), new Vector2(280f, y - 16f), new Vector2(290f, 38f));
            _nameField.onValueChanged.AddListener(v => _draft.characterName = string.IsNullOrWhiteSpace(v) ? "Hero" : v);
            y -= 56f;

            // Presets
            var presetRow = MakeRow("PresetRow", panel, y);
            string[] presets = { "Explorer", "Turban", "Racer", "Campus" };
            for (int i = 0; i < presets.Length; i++)
            {
                int idx = i;
                var b = MakeButton($"Preset_{i}", presetRow, presets[i], Palette.ButtonNeutral, font, 15);
                SetAnchor(b.GetComponent<RectTransform>(), new Vector2(0f, 0.5f), new Vector2(0f, 0.5f), new Vector2(72f + i * 136f, 0f), new Vector2(126f, 40f));
                b.onClick.AddListener(() =>
                {
                    _draft = CharacterCustomizationData.CreatePreset(idx);
                    if (_nameField != null) _nameField.text = _draft.characterName;
                    RebuildPreview();
                });
            }
            y -= 58f;

            // Hair style cycle
            var hairBtn = MakeButton("BtnHair", panel, $"Hair: {HairNames[Mathf.Abs(_draft.hairStyleIndex) % HairNames.Length]}", Palette.PanelLight, font, 16);
            SetAnchor(hairBtn.GetComponent<RectTransform>(), new Vector2(0f, 1f), new Vector2(0f, 1f), new Vector2(158f, y - 18f), new Vector2(265f, 42f));
            _hairLabel = hairBtn.GetComponentInChildren<Text>();
            hairBtn.onClick.AddListener(() =>
            {
                _draft.hairStyleIndex = (_draft.hairStyleIndex + 1) % HairNames.Length;
                RebuildPreview();
            });

            // Accessory cycle
            var accBtn = MakeButton("BtnAcc", panel, $"Item: {AccNames[Mathf.Abs(_draft.accessoryIndex) % AccNames.Length]}", Palette.PanelLight, font, 16);
            SetAnchor(accBtn.GetComponent<RectTransform>(), new Vector2(0f, 1f), new Vector2(0f, 1f), new Vector2(445f, y - 18f), new Vector2(265f, 42f));
            _accLabel = accBtn.GetComponentInChildren<Text>();
            accBtn.onClick.AddListener(() =>
            {
                _draft.accessoryIndex = (_draft.accessoryIndex + 1) % AccNames.Length;
                RebuildPreview();
            });
            y -= 62f;

            // Color swatch rows
            y = BuildSwatchRow(panel, "SKIN", Palette.SkinTones, i => { _draft.skinColorIndex = i; RebuildPreview(); }, font, y);
            y = BuildSwatchRow(panel, "HAIR", Palette.HairColors, i => { _draft.hairColorIndex = i; RebuildPreview(); }, font, y);
            y = BuildSwatchRow(panel, "SHIRT", Palette.ClothingColors, i => { _draft.shirtColorIndex = i; RebuildPreview(); }, font, y);
            y = BuildSwatchRow(panel, "PANTS", Palette.ClothingColors, i => { _draft.pantsColorIndex = i; RebuildPreview(); }, font, y);
            y = BuildSwatchRow(panel, "SHOES", Palette.ShoeColors, i => { _draft.shoeColorIndex = i; RebuildPreview(); }, font, y);

            // Height/Scale slider
            var scaleLbl = MakeText("ScaleLbl", panel, "HEIGHT", 15, FontStyle.Bold, Palette.TextMuted, font);
            SetAnchor(scaleLbl.rectTransform, new Vector2(0f, 1f), new Vector2(0f, 1f), new Vector2(72f, y - 14f), new Vector2(96f, 28f));

            var sliderBtnS = MakeButton("ScaleSmall", panel, "-", Palette.ButtonNeutral, font, 20);
            SetAnchor(sliderBtnS.GetComponent<RectTransform>(), new Vector2(0f, 1f), new Vector2(0f, 1f), new Vector2(170f, y - 14f), new Vector2(60f, 36f));
            sliderBtnS.onClick.AddListener(() => { _draft.bodyScale = Mathf.Clamp(_draft.bodyScale - 0.04f, 0.90f, 1.12f); RebuildPreview(); });

            var sliderBtnL = MakeButton("ScaleBig", panel, "+", Palette.ButtonNeutral, font, 20);
            SetAnchor(sliderBtnL.GetComponent<RectTransform>(), new Vector2(0f, 1f), new Vector2(0f, 1f), new Vector2(246f, y - 14f), new Vector2(60f, 36f));
            sliderBtnL.onClick.AddListener(() => { _draft.bodyScale = Mathf.Clamp(_draft.bodyScale + 0.04f, 0.90f, 1.12f); RebuildPreview(); });

            // PLAY button
            var playBtn = MakeButton("BtnPlay", panel, "PLAY GAME  ▶", Palette.ButtonPositive, font, 24);
            SetAnchor(playBtn.GetComponent<RectTransform>(), new Vector2(0.5f, 0f), new Vector2(0.5f, 0f), new Vector2(0f, 44f), new Vector2(548f, 62f));
            playBtn.onClick.AddListener(ConfirmPlay);
        }

        private float BuildSwatchRow(Transform panel, string label, Color[] colors, Action<int> onPick, Font font, float y)
        {
            var lbl = MakeText($"Lbl_{label}", panel, label, 15, FontStyle.Bold, Palette.TextMuted, font);
            SetAnchor(lbl.rectTransform, new Vector2(0f, 1f), new Vector2(0f, 1f), new Vector2(72f, y - 18f), new Vector2(96f, 30f));

            int maxCount = Mathf.Min(colors.Length, 10);
            float spacing = 46f;
            for (int i = 0; i < maxCount; i++)
            {
                int idx = i;
                var b = MakeButton($"Sw_{label}_{i}", panel, "", colors[i], font, 12);
                SetAnchor(b.GetComponent<RectTransform>(), new Vector2(0f, 1f), new Vector2(0f, 1f), new Vector2(150f + i * spacing, y - 18f), new Vector2(38f, 38f));
                b.onClick.AddListener(() => onPick(idx));
            }
            return y - 54f;
        }

        private void ConfirmPlay()
        {
            SaveManager.Data.character = _draft.Clone();
            SaveManager.Data.hasCompletedCustomization = true;
            SaveManager.Save();

            if (_hiddenMainCam != null) _hiddenMainCam.enabled = true;
            if (_hiddenMainLight != null) _hiddenMainLight.enabled = true;

            var callback = _onPlayConfirmed;
            Destroy(gameObject);
            callback?.Invoke(_draft);
        }

        private void OnDestroy()
        {
            if (_hiddenMainCam != null) _hiddenMainCam.enabled = true;
            if (_hiddenMainLight != null) _hiddenMainLight.enabled = true;
        }

        private RectTransform MakePanel(string name, Transform parent, Color col)
        {
            var go = new GameObject(name);
            var rt = go.AddComponent<RectTransform>();
            rt.SetParent(parent, false);
            var img = go.AddComponent<Image>();
            img.color = col;
            return rt;
        }

        private Transform MakeRow(string name, Transform parent, float y)
        {
            var rt = MakePanel(name, parent, new Color(0f, 0f, 0f, 0f));
            SetAnchor(rt, new Vector2(0f, 1f), new Vector2(0f, 1f), new Vector2(305f, y - 20f), new Vector2(560f, 44f));
            return rt;
        }

        private Text MakeText(string name, Transform parent, string content, int size, FontStyle style, Color col, Font font)
        {
            var go = new GameObject(name);
            var rt = go.AddComponent<RectTransform>();
            rt.SetParent(parent, false);
            var txt = go.AddComponent<Text>();
            txt.text = content;
            txt.font = font;
            txt.fontSize = size;
            txt.fontStyle = style;
            txt.color = col;
            txt.alignment = TextAnchor.MiddleLeft;
            return txt;
        }

        private Button MakeButton(string name, Transform parent, string label, Color bg, Font font, int fontSize)
        {
            var go = new GameObject(name);
            var rt = go.AddComponent<RectTransform>();
            rt.SetParent(parent, false);
            var img = go.AddComponent<Image>();
            img.color = bg;
            var btn = go.AddComponent<Button>();

            if (!string.IsNullOrEmpty(label))
            {
                var t = MakeText("Text", rt, label, fontSize, FontStyle.Bold, Palette.TextPrimary, font);
                t.alignment = TextAnchor.MiddleCenter;
                t.rectTransform.anchorMin = Vector2.zero;
                t.rectTransform.anchorMax = Vector2.one;
                t.rectTransform.offsetMin = Vector2.zero;
                t.rectTransform.offsetMax = Vector2.zero;
            }
            return btn;
        }

        private InputField MakeInputField(string name, Transform parent, string initialText, Font font)
        {
            var go = new GameObject(name);
            var rt = go.AddComponent<RectTransform>();
            rt.SetParent(parent, false);
            var img = go.AddComponent<Image>();
            img.color = Palette.PanelLight;
            var input = go.AddComponent<InputField>();

            var text = MakeText("Text", rt, initialText, 18, FontStyle.Bold, Palette.TextPrimary, font);
            text.rectTransform.anchorMin = Vector2.zero;
            text.rectTransform.anchorMax = Vector2.one;
            text.rectTransform.offsetMin = new Vector2(12f, 2f);
            text.rectTransform.offsetMax = new Vector2(-12f, -2f);
            input.textComponent = text;
            input.text = initialText;
            return input;
        }

        private void SetAnchor(RectTransform rt, Vector2 min, Vector2 max, Vector2 pos, Vector2 size)
        {
            rt.anchorMin = min;
            rt.anchorMax = max;
            rt.anchoredPosition = pos;
            rt.sizeDelta = size;
        }
    }
}
