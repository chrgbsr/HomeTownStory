using HomeTownStory.Character;
using HomeTownStory.Core;
using HomeTownStory.TownSystem;
using UnityEngine;
using UnityEngine.UI;

namespace HomeTownStory.UI
{
    /// <summary>
    /// Crisp landscape HUD displaying Town name, OSM attribution credit,
    /// Money, Health/Armour/Stamina bars, Vehicle Speedometer, FPS,
    /// Graphics tier switcher (Low/Med/High), and Customize button.
    /// </summary>
    public class Phase1HUD : MonoBehaviour
    {
        private PlayerController _player;
        private Text _townText;
        private Text _moneyText;
        private Text _speedText;
        private Text _fpsText;
        private Text _gfxText;
        private Text _osmText;
        private Image _hpFill;
        private Image _arFill;
        private Image _stFill;
        private float _fpsTimer;
        private int _fpsFrames;
        private System.Action _onCustomizeClicked;

        public static Phase1HUD Create(PlayerController player, TownPackData town, System.Action onCustomize)
        {
            var go = new GameObject("Phase1HUDCanvas");
            var canvas = go.AddComponent<Canvas>();
            canvas.renderMode = RenderMode.ScreenSpaceOverlay;
            canvas.sortingOrder = 30;

            var scaler = go.AddComponent<CanvasScaler>();
            scaler.uiScaleMode = CanvasScaler.ScaleMode.ScaleWithScreenSize;
            scaler.referenceResolution = new Vector2(1280f, 720f);
            scaler.matchWidthOrHeight = 0.5f;
            go.AddComponent<GraphicRaycaster>();

            var hud = go.AddComponent<Phase1HUD>();
            hud._player = player;
            hud._onCustomizeClicked = onCustomize;
            hud.Build(go.transform, town);
            return hud;
        }

        public void SetTownInfo(TownPackData town)
        {
            if (_townText != null)
                _townText.text = town != null ? town.displayName.ToUpperInvariant() : "TOWN";
            if (_osmText != null)
                _osmText.text = town != null ? town.osmAttribution : "Map data © OpenStreetMap contributors";
        }

        private void Build(Transform root, TownPackData town)
        {
            Font font = Resources.GetBuiltinResource<Font>("LegacyRuntime.ttf");
            if (font == null) font = Resources.GetBuiltinResource<Font>("Arial.ttf");

            // Top-left stat card
            var card = MakePanel("StatusCard", root, new Vector2(0f, 1f), new Vector2(158f, -68f), new Vector2(280f, 106f), Palette.PanelDark);
            _townText = MakeText("Town", card, town != null ? town.displayName.ToUpperInvariant() : "TOWN", 17, FontStyle.Bold, Palette.AccentMarigold, font);
            SetRect(_townText.rectTransform, new Vector2(0f, 1f), new Vector2(142f, -20f), new Vector2(246f, 24f));

            _moneyText = MakeText("Money", card, $"₹ {SaveManager.Data.money}", 16, FontStyle.Bold, Palette.SafehouseGreen, font);
            SetRect(_moneyText.rectTransform, new Vector2(1f, 1f), new Vector2(-58f, -20f), new Vector2(96f, 24f));
            _moneyText.alignment = TextAnchor.MiddleRight;

            _hpFill = MakeBar("HP", card, -44f, Palette.HealthRed);
            _arFill = MakeBar("Armour", card, -66f, Palette.ArmourBlue);
            _stFill = MakeBar("Stamina", card, -88f, Palette.StaminaYellow);

            // Top-right controls
            var gfxBtn = MakeButton("Btn_Gfx", root, new Vector2(1f, 1f), new Vector2(-88f, -34f), new Vector2(138f, 40f),
                $"GFX: {GraphicsQualityManager.CurrentTier}", Palette.PanelDark, font);
            _gfxText = gfxBtn.GetComponentInChildren<Text>();
            gfxBtn.onClick.AddListener(() =>
            {
                var tier = GraphicsQualityManager.CycleNext();
                if (_gfxText != null) _gfxText.text = $"GFX: {tier}";
            });

            var custBtn = MakeButton("Btn_Customize", root, new Vector2(1f, 1f), new Vector2(-235f, -34f), new Vector2(134f, 40f),
                "AVATAR", Palette.PanelDark, font);
            custBtn.onClick.AddListener(() => _onCustomizeClicked?.Invoke());

            _fpsText = MakeText("FPS", root, "FPS: 30", 14, FontStyle.Bold, Palette.TextPrimary, font);
            SetRect(_fpsText.rectTransform, new Vector2(1f, 1f), new Vector2(-88f, -72f), new Vector2(120f, 22f));
            _fpsText.alignment = TextAnchor.MiddleRight;

            // Speedometer bottom-center (vehicle only)
            _speedText = MakeText("Speed", root, "", 28, FontStyle.Bold, Palette.AccentMarigold, font);
            SetRect(_speedText.rectTransform, new Vector2(0.5f, 0f), new Vector2(0f, 108f), new Vector2(220f, 40f));
            _speedText.alignment = TextAnchor.MiddleCenter;

            // OSM Attribution corner credit (required by OpenStreetMap license)
            _osmText = MakeText("OSM_Credit", root, town != null ? town.osmAttribution : "Map data © OpenStreetMap contributors", 11, FontStyle.Normal, Palette.TextMuted, font);
            SetRect(_osmText.rectTransform, new Vector2(0.5f, 1f), new Vector2(0f, -18f), new Vector2(460f, 20f));
            _osmText.alignment = TextAnchor.MiddleCenter;
        }

        private void Update()
        {
            if (_player != null)
            {
                if (_hpFill != null) _hpFill.fillAmount = Mathf.Clamp01(_player.health / _player.maxHealth);
                if (_arFill != null) _arFill.fillAmount = Mathf.Clamp01(_player.armour / _player.maxArmour);
                if (_stFill != null) _stFill.fillAmount = Mathf.Clamp01(_player.stamina / _player.maxStamina);

                if (_speedText != null)
                {
                    if (_player.IsInVehicle)
                        _speedText.text = $"{Mathf.RoundToInt(_player.CurrentVehicle.CurrentSpeedKmh)} km/h";
                    else
                        _speedText.text = "";
                }
            }

            if (_moneyText != null)
                _moneyText.text = $"₹ {SaveManager.Data.money}";

            _fpsTimer += Time.unscaledDeltaTime;
            _fpsFrames++;
            if (_fpsTimer >= 0.5f)
            {
                int fps = Mathf.RoundToInt(_fpsFrames / _fpsTimer);
                if (_fpsText != null) _fpsText.text = $"FPS: {fps}";
                _fpsTimer = 0f;
                _fpsFrames = 0;
            }
        }

        private Image MakeBar(string name, Transform parent, float y, Color col)
        {
            var bg = MakePanel(name + "_BG", parent, new Vector2(0.5f, 1f), new Vector2(0f, y), new Vector2(248f, 14f), Palette.ButtonNeutral);
            var fillGo = new GameObject("Fill");
            var frt = fillGo.AddComponent<RectTransform>();
            frt.SetParent(bg, false);
            frt.anchorMin = Vector2.zero;
            frt.anchorMax = Vector2.one;
            frt.offsetMin = Vector2.zero;
            frt.offsetMax = Vector2.zero;
            var img = fillGo.AddComponent<Image>();
            img.color = col;
            img.type = Image.Type.Filled;
            img.fillMethod = Image.FillMethod.Horizontal;
            img.fillAmount = 1f;
            return img;
        }

        private RectTransform MakePanel(string name, Transform parent, Vector2 anchor, Vector2 pos, Vector2 size, Color col)
        {
            var go = new GameObject(name);
            var rt = go.AddComponent<RectTransform>();
            rt.SetParent(parent, false);
            SetRect(rt, anchor, pos, size);
            var img = go.AddComponent<Image>();
            img.color = col;
            return rt;
        }

        private Text MakeText(string name, Transform parent, string txt, int size, FontStyle style, Color col, Font font)
        {
            var go = new GameObject(name);
            var rt = go.AddComponent<RectTransform>();
            rt.SetParent(parent, false);
            var t = go.AddComponent<Text>();
            t.text = txt;
            t.font = font;
            t.fontSize = size;
            t.fontStyle = style;
            t.color = col;
            return t;
        }

        private Button MakeButton(string name, Transform parent, Vector2 anchor, Vector2 pos, Vector2 size, string label, Color bg, Font font)
        {
            var rt = MakePanel(name, parent, anchor, pos, size, bg);
            var btn = rt.gameObject.AddComponent<Button>();
            var t = MakeText("Label", rt, label, 15, FontStyle.Bold, Palette.TextPrimary, font);
            t.alignment = TextAnchor.MiddleCenter;
            t.rectTransform.anchorMin = Vector2.zero;
            t.rectTransform.anchorMax = Vector2.one;
            t.rectTransform.offsetMin = Vector2.zero;
            t.rectTransform.offsetMax = Vector2.zero;
            return btn;
        }

        private void SetRect(RectTransform rt, Vector2 anchor, Vector2 pos, Vector2 size)
        {
            rt.anchorMin = anchor;
            rt.anchorMax = anchor;
            rt.anchoredPosition = pos;
            rt.sizeDelta = size;
        }
    }
}
