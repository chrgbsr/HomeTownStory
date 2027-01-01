using System;
using System.Collections;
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
    /// Pre-game animated sunset Intro + clean 2-column Landscape Character Customization:
    /// - Left 42%: Live 3D voxel hero turntable (drag left side to spin 360°)
    /// - Right 58%: Sleek dark rounded-glass customization menu (zero overlap!)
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

        private GameObject _introPanel;
        private GameObject _customRoot;
        private Text _hairLabel;
        private Text _accLabel;
        private InputField _nameField;
        private float _idleSpinSpeed = 20f;
        private float _manualSpinTimer;
        private bool _introActive;

        private static readonly string[] HairNames = { "Short", "Spiky", "Side Part", "Long", "Bald" };
        private static readonly string[] AccNames = { "None", "Cap", "Turban", "Shades", "Backpack" };

        public static CharacterCustomizationUI Show(CharacterCustomizationData initial, Action<CharacterCustomizationData> onPlay, bool showIntro = true)
        {
            EnsureEventSystem();
            AudioManager.EnsureInstance();

            var go = new GameObject("CharacterCustomizationScreen");
            var ui = go.AddComponent<CharacterCustomizationUI>();
            ui._draft = initial != null ? initial.Clone() : new CharacterCustomizationData();
            ui._onPlayConfirmed = onPlay;
            ui._introActive = showIntro;

            ui.BuildCanvas();
            try
            {
                ui.BuildStage();
            }
            catch (Exception ex)
            {
                Debug.LogError($"[CharacterCustomizationUI] Stage preview failed: {ex.Message}");
            }

            if (showIntro)
                ui.StartCoroutine(ui.PlayIntroRoutine());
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

        private IEnumerator PlayIntroRoutine()
        {
            AudioManager.Instance?.PlayIntroChime();
            if (_customRoot != null) _customRoot.SetActive(false);
            if (_introPanel != null) _introPanel.SetActive(true);

            var cg = _introPanel != null ? _introPanel.GetComponent<CanvasGroup>() : null;
            if (cg != null) cg.alpha = 0f;

            float t = 0f;
            while (t < 0.7f && _introActive)
            {
                t += Time.deltaTime;
                if (cg != null) cg.alpha = Mathf.Clamp01(t / 0.7f);
                yield return null;
            }
            float hold = 0f;
            while (hold < 1.9f && _introActive)
            {
                hold += Time.deltaTime;
                yield return null;
            }
            FinishIntro();
        }

        private void FinishIntro()
        {
            if (!_introActive) return;
            _introActive = false;
            if (_introPanel != null) _introPanel.SetActive(false);
            if (_customRoot != null) _customRoot.SetActive(true);
            AudioManager.Instance?.PlayClick();
        }

        private void BuildStage()
        {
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
            _previewStage.position = new Vector3(0f, -60f, 0f);

            // Warm sandstone pedestal
            var ped = GameObject.CreatePrimitive(PrimitiveType.Cylinder);
            ped.transform.SetParent(_previewStage, false);
            ped.transform.localPosition = new Vector3(0f, -0.14f, 0f);
            ped.transform.localScale = new Vector3(1.75f, 0.14f, 1.75f);
            ped.GetComponent<Renderer>().sharedMaterial = Palette.CreateMaterial(Palette.WallSandstone, 0.25f);
            Destroy(ped.GetComponent<Collider>());

            var ring = GameObject.CreatePrimitive(PrimitiveType.Cylinder);
            ring.transform.SetParent(_previewStage, false);
            ring.transform.localPosition = new Vector3(0f, -0.22f, 0f);
            ring.transform.localScale = new Vector3(2.05f, 0.08f, 2.05f);
            ring.GetComponent<Renderer>().sharedMaterial = Palette.CreateMaterial(Palette.AccentMarigold, 0.35f, 0f, true);
            Destroy(ring.GetComponent<Collider>());

            // Sunset glowing disc behind character for crisp icon-matched silhouette!
            var sunDisc = GameObject.CreatePrimitive(PrimitiveType.Cylinder);
            sunDisc.transform.SetParent(_previewStage, false);
            sunDisc.transform.localPosition = new Vector3(0f, 1.25f, -2.6f);
            sunDisc.transform.localRotation = Quaternion.Euler(90f, 0f, 0f);
            sunDisc.transform.localScale = new Vector3(2.9f, 0.04f, 2.9f);
            sunDisc.GetComponent<Renderer>().sharedMaterial = Palette.CreateMaterial(Palette.SunWarm, 0.1f, 0f, true);
            Destroy(sunDisc.GetComponent<Collider>());

            // Preview character
            var charGo = new GameObject("PreviewCharacter");
            charGo.transform.SetParent(_previewStage, false);
            charGo.transform.localPosition = Vector3.zero;
            charGo.transform.localRotation = Quaternion.Euler(0f, 12f, 0f);
            _previewBuilder = charGo.AddComponent<VoxelCharacterBuilder>();
            _previewBuilder.Build(_draft);

            // Warm front key light
            var lightGo = new GameObject("PreviewLight");
            lightGo.transform.SetParent(_previewStage, false);
            lightGo.transform.localRotation = Quaternion.Euler(26f, 158f, 0f);
            var lt = lightGo.AddComponent<Light>();
            lt.type = LightType.Directional;
            lt.color = Palette.SunWarm;
            lt.intensity = 1.6f;

            // Camera viewport restricted strictly to LEFT 42% of the landscape screen!
            var camGo = new GameObject("PreviewCamera");
            camGo.transform.SetParent(_previewStage, false);
            camGo.transform.localPosition = new Vector3(0f, 1.28f, 3.65f);
            camGo.transform.LookAt(_previewStage.position + new Vector3(0f, 0.98f, 0f));
            _previewCam = camGo.AddComponent<Camera>();
            _previewCam.clearFlags = CameraClearFlags.SolidColor;
            _previewCam.backgroundColor = Palette.SkyTop;
            _previewCam.fieldOfView = 42f;
            _previewCam.rect = new Rect(0f, 0f, 0.42f, 1f); // LEFT 42% ONLY — dead center!
            _previewCam.depth = 50f;

            // Background full-screen camera for clean sunset backdrop behind right panel
            var bgCamGo = new GameObject("PreviewBgCamera");
            bgCamGo.transform.SetParent(_previewStage, false);
            var bgCam = bgCamGo.AddComponent<Camera>();
            bgCam.clearFlags = CameraClearFlags.SolidColor;
            bgCam.backgroundColor = Palette.Hex("#1A1324");
            bgCam.cullingMask = 0;
            bgCam.depth = 45f;
        }

        private void Update()
        {
            if (_manualSpinTimer > 0f)
                _manualSpinTimer -= Time.deltaTime;
            else if (_previewBuilder != null)
                _previewBuilder.transform.Rotate(0f, _idleSpinSpeed * Time.deltaTime, 0f, Space.Self);
        }

        private void SpinHero(float deltaX)
        {
            if (_previewBuilder == null) return;
            _manualSpinTimer = 1.5f;
            _previewBuilder.transform.Rotate(0f, -deltaX * 0.55f, 0f, Space.Self);
        }

        private void RebuildPreview()
        {
            AudioManager.Instance?.PlayClick();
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
            Sprite pill = ProceduralVisuals.GetRoundedSprite(18f, 2f);

            // --- CUSTOMIZATION 2-COLUMN ROOT ---
            _customRoot = new GameObject("CustomizationRoot");
            var rootRt = _customRoot.AddComponent<RectTransform>();
            rootRt.SetParent(canvasGo.transform, false);
            rootRt.anchorMin = Vector2.zero; rootRt.anchorMax = Vector2.one;
            rootRt.offsetMin = Vector2.zero; rootRt.offsetMax = Vector2.zero;

            // Left 42% drag-to-spin area
            var spinZone = MakePanel("SpinZone", _customRoot.transform, new Color(0f, 0f, 0f, 0.004f), null);
            spinZone.anchorMin = new Vector2(0f, 0f);
            spinZone.anchorMax = new Vector2(0.42f, 1f);
            spinZone.offsetMin = Vector2.zero;
            spinZone.offsetMax = Vector2.zero;
            var dragger = spinZone.gameObject.AddComponent<HeroSpinDrag>();
            dragger.OnSpin += SpinHero;

            // Clean title overlay top-left of hero column
            var logo = MakeText("BrandTitle", _customRoot.transform, "HOMETOWN STORY", 26, FontStyle.Bold, Palette.AccentMarigold, font);
            logo.alignment = TextAnchor.MiddleCenter;
            SetAnchorBox(logo.rectTransform, new Vector2(0.21f, 0.91f), new Vector2(460f, 40f));

            var dragHint = MakeText("DragHint", _customRoot.transform, "◄  DRAG TO ROTATE  ►", 13, FontStyle.Bold, Palette.TextPrimary, font);
            dragHint.alignment = TextAnchor.MiddleCenter;
            SetAnchorBox(dragHint.rectTransform, new Vector2(0.21f, 0.07f), new Vector2(320f, 26f));

            // Right 58% sleek menu container (anchors 0.42 → 1.0, ZERO overlap with character!)
            var panel = MakePanel("MenuPanel", _customRoot.transform, Palette.Hex("#141720EE"), pill);
            panel.anchorMin = new Vector2(0.43f, 0.04f);
            panel.anchorMax = new Vector2(0.98f, 0.96f);
            panel.offsetMin = Vector2.zero;
            panel.offsetMax = Vector2.zero;

            var header = MakeText("Header", panel, "CUSTOMIZE YOUR CHARACTER", 22, FontStyle.Bold, Palette.AccentMarigold, font);
            header.alignment = TextAnchor.MiddleLeft;
            header.rectTransform.anchorMin = new Vector2(0.04f, 0.90f);
            header.rectTransform.anchorMax = new Vector2(0.96f, 0.97f);
            header.rectTransform.offsetMin = Vector2.zero; header.rectTransform.offsetMax = Vector2.zero;

            // Name row
            AddRowLabel(panel, "NAME", 0.81f, font);
            _nameField = MakeInputField("NameInput", panel, _draft.characterName, font, pill);
            SetAnchorStretch(_nameField.GetComponent<RectTransform>(), 0.18f, 0.80f, 0.65f, 0.87f);
            _nameField.onValueChanged.AddListener(v => _draft.characterName = string.IsNullOrWhiteSpace(v) ? "Hero" : v);

            // Height buttons on same row
            var minusBtn = MakeRoundedButton("ScaleMinus", panel, "-", Palette.ButtonNeutral, pill, font, 20);
            SetAnchorStretch(minusBtn.GetComponent<RectTransform>(), 0.68f, 0.80f, 0.80f, 0.87f);
            minusBtn.onClick.AddListener(() => { _draft.bodyScale = Mathf.Clamp(_draft.bodyScale - 0.04f, 0.90f, 1.12f); RebuildPreview(); });

            var plusBtn = MakeRoundedButton("ScalePlus", panel, "+", Palette.ButtonNeutral, pill, font, 20);
            SetAnchorStretch(plusBtn.GetComponent<RectTransform>(), 0.82f, 0.80f, 0.95f, 0.87f);
            plusBtn.onClick.AddListener(() => { _draft.bodyScale = Mathf.Clamp(_draft.bodyScale + 0.04f, 0.90f, 1.12f); RebuildPreview(); });

            // Presets row
            AddRowLabel(panel, "STYLE", 0.71f, font);
            string[] presets = { "Explorer", "Turban", "Racer", "Campus" };
            for (int i = 0; i < presets.Length; i++)
            {
                int idx = i;
                var b = MakeRoundedButton($"Preset_{i}", panel, presets[i], Palette.PanelLight, pill, font, 14);
                float x0 = 0.18f + i * 0.195f;
                SetAnchorStretch(b.GetComponent<RectTransform>(), x0, 0.70f, x0 + 0.182f, 0.77f);
                b.onClick.AddListener(() =>
                {
                    _draft = CharacterCustomizationData.CreatePreset(idx);
                    if (_nameField != null) _nameField.text = _draft.characterName;
                    RebuildPreview();
                });
            }

            // Hair & Item pickers
            var hairBtn = MakeRoundedButton("BtnHair", panel, $"Hair: {HairNames[Mathf.Abs(_draft.hairStyleIndex) % HairNames.Length]}", Palette.PanelLight, pill, font, 15);
            SetAnchorStretch(hairBtn.GetComponent<RectTransform>(), 0.04f, 0.59f, 0.48f, 0.665f);
            _hairLabel = hairBtn.GetComponentInChildren<Text>();
            hairBtn.onClick.AddListener(() =>
            {
                _draft.hairStyleIndex = (_draft.hairStyleIndex + 1) % HairNames.Length;
                RebuildPreview();
            });

            var accBtn = MakeRoundedButton("BtnAcc", panel, $"Item: {AccNames[Mathf.Abs(_draft.accessoryIndex) % AccNames.Length]}", Palette.PanelLight, pill, font, 15);
            SetAnchorStretch(accBtn.GetComponent<RectTransform>(), 0.51f, 0.59f, 0.95f, 0.665f);
            _accLabel = accBtn.GetComponentInChildren<Text>();
            accBtn.onClick.AddListener(() =>
            {
                _draft.accessoryIndex = (_draft.accessoryIndex + 1) % AccNames.Length;
                RebuildPreview();
            });

            // Color swatches (Skin, Hair, Shirt, Pants, Shoes)
            Sprite dot = ProceduralVisuals.GetCircleSprite(false);
            BuildSwatchRow(panel, "SKIN",  Palette.SkinTones,      i => { _draft.skinColorIndex = i; RebuildPreview(); },  font, dot, 0.50f);
            BuildSwatchRow(panel, "HAIR",  Palette.HairColors,     i => { _draft.hairColorIndex = i; RebuildPreview(); },  font, dot, 0.41f);
            BuildSwatchRow(panel, "SHIRT", Palette.ClothingColors, i => { _draft.shirtColorIndex = i; RebuildPreview(); }, font, dot, 0.32f);
            BuildSwatchRow(panel, "PANTS", Palette.ClothingColors, i => { _draft.pantsColorIndex = i; RebuildPreview(); }, font, dot, 0.23f);
            BuildSwatchRow(panel, "SHOES", Palette.ShoeColors,     i => { _draft.shoeColorIndex = i; RebuildPreview(); },  font, dot, 0.14f);

            // Sleek PLAY button
            var playBtn = MakeRoundedButton("BtnPlay", panel, "ENTER KUSHALGARH  ▶", Palette.ButtonPositive, pill, font, 21);
            SetAnchorStretch(playBtn.GetComponent<RectTransform>(), 0.04f, 0.03f, 0.96f, 0.115f);
            playBtn.onClick.AddListener(ConfirmPlay);

            // --- ANIMATED SUNSET INTRO OVERLAY ---
            var introRt = MakePanel("IntroOverlay", canvasGo.transform, Palette.Hex("#120C1A"), null);
            introRt.anchorMin = Vector2.zero; introRt.anchorMax = Vector2.one;
            introRt.offsetMin = Vector2.zero; introRt.offsetMax = Vector2.zero;
            _introPanel = introRt.gameObject;
            _introPanel.AddComponent<CanvasGroup>();
            var skipBtn = _introPanel.AddComponent<Button>();
            skipBtn.onClick.AddListener(FinishIntro);

            Sprite logoSpr = ProceduralVisuals.LoadLogoSprite();
            if (logoSpr != null)
            {
                var logoGo = new GameObject("GameLogo");
                var lrt = logoGo.AddComponent<RectTransform>();
                lrt.SetParent(introRt, false);
                SetAnchorBox(lrt, new Vector2(0.5f, 0.56f), new Vector2(310f, 310f));
                var limg = logoGo.AddComponent<Image>();
                limg.sprite = logoSpr;
                limg.preserveAspect = true;
            }

            var introSub = MakeText("IntroSub", introRt, "KUSHALGARH, RAJASTHAN  •  5 KM OPEN WORLD", 20, FontStyle.Bold, Palette.AccentMarigold, font);
            introSub.alignment = TextAnchor.MiddleCenter;
            SetAnchorBox(introSub.rectTransform, new Vector2(0.5f, 0.21f), new Vector2(720f, 38f));

            var tapHint = MakeText("TapHint", introRt, "TAP ANYWHERE TO START", 14, FontStyle.Normal, Palette.TextMuted, font);
            tapHint.alignment = TextAnchor.MiddleCenter;
            SetAnchorBox(tapHint.rectTransform, new Vector2(0.5f, 0.12f), new Vector2(360f, 26f));

            _introPanel.SetActive(_introActive);
            _customRoot.SetActive(!_introActive);
        }

        private void AddRowLabel(Transform panel, string text, float yNorm, Font font)
        {
            var lbl = MakeText($"Lbl_{text}", panel, text, 14, FontStyle.Bold, Palette.TextMuted, font);
            lbl.alignment = TextAnchor.MiddleLeft;
            lbl.rectTransform.anchorMin = new Vector2(0.04f, yNorm - 0.01f);
            lbl.rectTransform.anchorMax = new Vector2(0.17f, yNorm + 0.06f);
            lbl.rectTransform.offsetMin = Vector2.zero; lbl.rectTransform.offsetMax = Vector2.zero;
        }

        private void BuildSwatchRow(Transform panel, string label, Color[] colors, Action<int> onPick, Font font, Sprite circle, float yNorm)
        {
            AddRowLabel(panel, label, yNorm, font);
            int max = Mathf.Min(colors.Length, 10);
            float step = 0.077f;
            for (int i = 0; i < max; i++)
            {
                int idx = i;
                var go = new GameObject($"Sw_{label}_{i}");
                var rt = go.AddComponent<RectTransform>();
                rt.SetParent(panel, false);
                float x0 = 0.18f + i * step;
                SetAnchorStretch(rt, x0, yNorm - 0.005f, x0 + 0.062f, yNorm + 0.062f);
                var img = go.AddComponent<Image>();
                img.sprite = circle;
                img.color = colors[i];
                var btn = go.AddComponent<Button>();
                btn.onClick.AddListener(() => onPick(idx));
            }
        }

        private void ConfirmPlay()
        {
            AudioManager.Instance?.PlayClick();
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

        private RectTransform MakePanel(string name, Transform parent, Color col, Sprite spr)
        {
            var go = new GameObject(name);
            var rt = go.AddComponent<RectTransform>();
            rt.SetParent(parent, false);
            var img = go.AddComponent<Image>();
            img.color = col;
            if (spr != null) { img.sprite = spr; img.type = Image.Type.Sliced; }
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
            return txt;
        }

        private Button MakeRoundedButton(string name, Transform parent, string label, Color bg, Sprite spr, Font font, int fontSize)
        {
            var rt = MakePanel(name, parent, bg, spr);
            var btn = rt.gameObject.AddComponent<Button>();
            var t = MakeText("Text", rt, label, fontSize, FontStyle.Bold, Palette.TextPrimary, font);
            t.alignment = TextAnchor.MiddleCenter;
            t.rectTransform.anchorMin = Vector2.zero; t.rectTransform.anchorMax = Vector2.one;
            t.rectTransform.offsetMin = Vector2.zero; t.rectTransform.offsetMax = Vector2.zero;
            return btn;
        }

        private InputField MakeInputField(string name, Transform parent, string initialText, Font font, Sprite spr)
        {
            var rt = MakePanel(name, parent, Palette.PanelLight, spr);
            var input = rt.gameObject.AddComponent<InputField>();
            var text = MakeText("Text", rt, initialText, 17, FontStyle.Bold, Palette.TextPrimary, font);
            text.alignment = TextAnchor.MiddleLeft;
            text.rectTransform.anchorMin = Vector2.zero; text.rectTransform.anchorMax = Vector2.one;
            text.rectTransform.offsetMin = new Vector2(14f, 2f); text.rectTransform.offsetMax = new Vector2(-12f, -2f);
            input.textComponent = text;
            input.text = initialText;
            return input;
        }

        private void SetAnchorBox(RectTransform rt, Vector2 centerNorm, Vector2 size)
        {
            rt.anchorMin = centerNorm;
            rt.anchorMax = centerNorm;
            rt.anchoredPosition = Vector2.zero;
            rt.sizeDelta = size;
        }

        private void SetAnchorStretch(RectTransform rt, float xMin, float yMin, float xMax, float yMax)
        {
            rt.anchorMin = new Vector2(xMin, yMin);
            rt.anchorMax = new Vector2(xMax, yMax);
            rt.offsetMin = Vector2.zero;
            rt.offsetMax = Vector2.zero;
        }
    }

    public class HeroSpinDrag : MonoBehaviour, IDragHandler
    {
        public event Action<float> OnSpin;
        public void OnDrag(PointerEventData eventData) => OnSpin?.Invoke(eventData.delta.x);
    }
}
