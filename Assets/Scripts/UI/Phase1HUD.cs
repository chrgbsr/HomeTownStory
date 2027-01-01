using HomeTownStory.Character;
using HomeTownStory.Core;
using HomeTownStory.TownSystem;
using UnityEngine;
using UnityEngine.UI;

namespace HomeTownStory.UI
{
    /// <summary>
    /// Open-world landscape HUD:
    /// - TOP-LEFT: Live orthographic Minimap (tap to open full 5 km World Map!)
    ///   with rotating player arrow + Health bar + Armour bar (ONLY shown when armour > 0!) + Money (₹)
    /// - TOP-RIGHT: Mute SFX, GFX tier (Low/Med/High), AVATAR customize, FPS
    /// - BOTTOM-CENTER: Speedometer when driving
    /// </summary>
    public class Phase1HUD : MonoBehaviour
    {
        private PlayerController _player;
        private Camera _minimapCam;
        private RenderTexture _minimapRT;
        private RectTransform _playerArrow;
        private RectTransform _fullMapPlayerArrow;
        private GameObject _fullMapOverlay;
        private Camera _fullMapCam;
        private RenderTexture _fullMapRT;

        private Text _townText;
        private Text _moneyText;
        private Text _speedText;
        private Text _fpsText;
        private Text _gfxText;
        private Text _muteText;
        private Text _osmText;
        private GameObject _armourBarObj;
        private Image _hpFill;
        private Image _arFill;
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
            hud.SetupMinimapCameras();
            hud.Build(go.transform, town);
            return hud;
        }

        private void SetupMinimapCameras()
        {
            _minimapRT = new RenderTexture(256, 256, 16, RenderTextureFormat.ARGB32);
            var mmGo = new GameObject("MinimapCamera");
            mmGo.transform.SetParent(transform, false);
            _minimapCam = mmGo.AddComponent<Camera>();
            _minimapCam.orthographic = true;
            _minimapCam.orthographicSize = 72f;
            _minimapCam.clearFlags = CameraClearFlags.SolidColor;
            _minimapCam.backgroundColor = Palette.GroundDust * 0.78f;
            _minimapCam.nearClipPlane = 1f;
            _minimapCam.farClipPlane = 450f;
            _minimapCam.targetTexture = _minimapRT;
            mmGo.transform.rotation = Quaternion.Euler(90f, 0f, 0f);

            // Full 5 km World Map camera (only enabled when opened!)
            _fullMapRT = new RenderTexture(512, 512, 16, RenderTextureFormat.ARGB32);
            var fmGo = new GameObject("FullWorldMapCamera");
            fmGo.transform.SetParent(transform, false);
            _fullMapCam = fmGo.AddComponent<Camera>();
            _fullMapCam.orthographic = true;
            _fullMapCam.orthographicSize = 1800f;
            _fullMapCam.clearFlags = CameraClearFlags.SolidColor;
            _fullMapCam.backgroundColor = Palette.GroundDust * 0.72f;
            _fullMapCam.nearClipPlane = 1f;
            _fullMapCam.farClipPlane = 4500f;
            _fullMapCam.targetTexture = _fullMapRT;
            fmGo.transform.position = new Vector3(0f, 2200f, 0f);
            fmGo.transform.rotation = Quaternion.Euler(90f, 0f, 0f);
            fmGo.SetActive(false);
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
            Font font = Palette.GetUIFont();
            Sprite pill = ProceduralVisuals.GetRoundedSprite(14f, 2f);
            Sprite arrowSpr = ProceduralVisuals.GetArrowSprite();

            // --- TOP-LEFT: MINIMAP + STATS ---
            var mapFrame = MakePanel("MinimapFrame", root, new Vector2(0f, 1f), new Vector2(88f, -88f), new Vector2(148f, 148f), Palette.PanelDark, pill);
            var mapBtn = mapFrame.gameObject.AddComponent<Button>();
            mapBtn.onClick.AddListener(ToggleFullMap);

            var rawGo = new GameObject("MinimapFeed");
            var rawRt = rawGo.AddComponent<RectTransform>();
            rawRt.SetParent(mapFrame, false);
            rawRt.anchorMin = Vector2.zero; rawRt.anchorMax = Vector2.one;
            rawRt.offsetMin = new Vector2(5f, 5f); rawRt.offsetMax = new Vector2(-5f, -5f);
            var rawImg = rawGo.AddComponent<RawImage>();
            rawImg.texture = _minimapRT;

            var arrowGo = new GameObject("PlayerArrow");
            _playerArrow = arrowGo.AddComponent<RectTransform>();
            _playerArrow.SetParent(rawRt, false);
            _playerArrow.anchorMin = new Vector2(0.5f, 0.5f); _playerArrow.anchorMax = new Vector2(0.5f, 0.5f);
            _playerArrow.sizeDelta = new Vector2(18f, 18f);
            var aImg = arrowGo.AddComponent<Image>();
            aImg.sprite = arrowSpr;
            aImg.color = Palette.AccentMarigold;

            var mapLbl = MakeText("MapTapLbl", mapFrame, "MAP 5KM", 10, FontStyle.Bold, Palette.TextPrimary, font);
            mapLbl.alignment = TextAnchor.LowerCenter;
            mapLbl.rectTransform.anchorMin = new Vector2(0f, 0f); mapLbl.rectTransform.anchorMax = new Vector2(1f, 0.25f);
            mapLbl.rectTransform.offsetMin = new Vector2(0f, 6f); mapLbl.rectTransform.offsetMax = Vector2.zero;

            // Stats card right next to minimap (Town, Money, Health, Armour ONLY if > 0!)
            var card = MakePanel("StatusCard", root, new Vector2(0f, 1f), new Vector2(280f, -64f), new Vector2(220f, 96f), Palette.PanelDark, pill);
            _townText = MakeText("Town", card, town != null ? town.displayName.ToUpperInvariant() : "TOWN", 15, FontStyle.Bold, Palette.AccentMarigold, font);
            SetRect(_townText.rectTransform, new Vector2(0f, 1f), new Vector2(78f, -18f), new Vector2(130f, 22f));

            _moneyText = MakeText("Money", card, $"₹ {SaveManager.Data.money}", 17, FontStyle.Bold, Palette.SafehouseGreen, font);
            SetRect(_moneyText.rectTransform, new Vector2(1f, 1f), new Vector2(-56f, -18f), new Vector2(94f, 24f));
            _moneyText.alignment = TextAnchor.MiddleRight;

            _hpFill = MakeBar("HP", card, -44f, Palette.HealthRed, out _);
            _arFill = MakeBar("Armour", card, -68f, Palette.ArmourBlue, out _armourBarObj);
            _armourBarObj.SetActive(_player != null && _player.armour > 0.1f);

            // --- TOP-RIGHT CONTROLS ---
            var gfxBtn = MakeButton("Btn_Gfx", root, new Vector2(1f, 1f), new Vector2(-80f, -32f), new Vector2(124f, 38f),
                $"GFX: {GraphicsQualityManager.CurrentTier}", Palette.PanelDark, pill, font);
            _gfxText = gfxBtn.GetComponentInChildren<Text>();
            gfxBtn.onClick.AddListener(() =>
            {
                AudioManager.Instance?.PlayClick();
                var tier = GraphicsQualityManager.CycleNext();
                if (_gfxText != null) _gfxText.text = $"GFX: {tier}";
            });

            var custBtn = MakeButton("Btn_Customize", root, new Vector2(1f, 1f), new Vector2(-212f, -32f), new Vector2(118f, 38f),
                "AVATAR", Palette.PanelDark, pill, font);
            custBtn.onClick.AddListener(() => { AudioManager.Instance?.PlayClick(); _onCustomizeClicked?.Invoke(); });

            var muteBtn = MakeButton("Btn_Mute", root, new Vector2(1f, 1f), new Vector2(-316f, -32f), new Vector2(76f, 38f),
                "SFX", Palette.PanelDark, pill, font);
            _muteText = muteBtn.GetComponentInChildren<Text>();
            muteBtn.onClick.AddListener(() =>
            {
                AudioManager.Instance?.ToggleMute();
                if (_muteText != null) _muteText.text = (AudioManager.Instance != null && AudioManager.Instance.IsMuted) ? "MUTE" : "SFX";
            });

            _fpsText = MakeText("FPS", root, "FPS: 30", 13, FontStyle.Bold, Palette.TextPrimary, font);
            SetRect(_fpsText.rectTransform, new Vector2(1f, 1f), new Vector2(-80f, -68f), new Vector2(110f, 20f));
            _fpsText.alignment = TextAnchor.MiddleRight;

            // Speedometer
            _speedText = MakeText("Speed", root, "", 28, FontStyle.Bold, Palette.AccentMarigold, font);
            SetRect(_speedText.rectTransform, new Vector2(0.5f, 0f), new Vector2(0f, 108f), new Vector2(220f, 40f));
            _speedText.alignment = TextAnchor.MiddleCenter;

            // Required OpenStreetMap credit badge
            _osmText = MakeText("OSM_Credit", root, town != null ? town.osmAttribution : "Map data © OpenStreetMap contributors", 11, FontStyle.Normal, Palette.TextMuted, font);
            SetRect(_osmText.rectTransform, new Vector2(0.5f, 1f), new Vector2(0f, -16f), new Vector2(460f, 18f));
            _osmText.alignment = TextAnchor.MiddleCenter;

            // --- FULL 5KM WORLD MAP MODAL ---
            var overlay = MakePanel("FullMapOverlay", root, new Vector2(0.5f, 0.5f), Vector2.zero, new Vector2(1280f, 720f), new Color(0.05f, 0.06f, 0.09f, 0.94f), null);
            overlay.anchorMin = Vector2.zero; overlay.anchorMax = Vector2.one;
            overlay.offsetMin = Vector2.zero; overlay.offsetMax = Vector2.zero;
            _fullMapOverlay = overlay.gameObject;

            var fmTitle = MakeText("FMTitle", overlay, "KUSHALGARH REGION MAP  •  5 KM RADIUS  (© OpenStreetMap)", 20, FontStyle.Bold, Palette.AccentMarigold, font);
            fmTitle.alignment = TextAnchor.MiddleCenter;
            SetRect(fmTitle.rectTransform, new Vector2(0.5f, 1f), new Vector2(0f, -34f), new Vector2(820f, 34f));

            var fmFeed = new GameObject("FMFeed");
            var fmRt = fmFeed.AddComponent<RectTransform>();
            fmRt.SetParent(overlay, false);
            fmRt.anchorMin = new Vector2(0.5f, 0.5f); fmRt.anchorMax = new Vector2(0.5f, 0.5f);
            fmRt.sizeDelta = new Vector2(540f, 540f);
            fmFeed.AddComponent<RawImage>().texture = _fullMapRT;

            var fArrGo = new GameObject("FMArrow");
            _fullMapPlayerArrow = fArrGo.AddComponent<RectTransform>();
            _fullMapPlayerArrow.SetParent(fmRt, false);
            _fullMapPlayerArrow.sizeDelta = new Vector2(22f, 22f);
            var fArrImg = fArrGo.AddComponent<Image>();
            fArrImg.sprite = arrowSpr;
            fArrImg.color = Palette.SafehouseGreen;

            var closeBtn = MakeButton("BtnCloseMap", overlay, new Vector2(1f, 1f), new Vector2(-82f, -36f), new Vector2(120f, 42f), "CLOSE ✕", Palette.ButtonDanger, pill, font);
            closeBtn.onClick.AddListener(ToggleFullMap);

            var zInBtn = MakeButton("BtnZoomIn", overlay, new Vector2(1f, 0.5f), new Vector2(-92f, 38f), new Vector2(96f, 46f), "ZOOM +", Palette.PanelLight, pill, font);
            zInBtn.onClick.AddListener(() => { if (_fullMapCam != null) _fullMapCam.orthographicSize = Mathf.Max(180f, _fullMapCam.orthographicSize * 0.6f); });

            var zOutBtn = MakeButton("BtnZoomOut", overlay, new Vector2(1f, 0.5f), new Vector2(-92f, -24f), new Vector2(96f, 46f), "ZOOM -", Palette.PanelLight, pill, font);
            zOutBtn.onClick.AddListener(() => { if (_fullMapCam != null) _fullMapCam.orthographicSize = Mathf.Min(5000f, _fullMapCam.orthographicSize * 1.6f); });

            _fullMapOverlay.SetActive(false);
        }

        private void ToggleFullMap()
        {
            AudioManager.Instance?.PlayClick();
            bool open = !_fullMapOverlay.activeSelf;
            _fullMapOverlay.SetActive(open);
            if (_fullMapCam != null) _fullMapCam.gameObject.SetActive(open);
        }

        private void Update()
        {
            if (_player != null)
            {
                Vector3 targetPos = _player.IsInVehicle ? _player.CurrentVehicle.transform.position : _player.transform.position;
                float targetYaw = _player.IsInVehicle ? _player.CurrentVehicle.transform.eulerAngles.y : _player.transform.eulerAngles.y;

                if (_minimapCam != null)
                    _minimapCam.transform.position = new Vector3(targetPos.x, 180f, targetPos.z);
                if (_playerArrow != null)
                    _playerArrow.localRotation = Quaternion.Euler(0f, 0f, -targetYaw);

                if (_fullMapOverlay != null && _fullMapOverlay.activeSelf && _fullMapPlayerArrow != null && _fullMapCam != null)
                {
                    float half = _fullMapCam.orthographicSize;
                    float nx = Mathf.Clamp((targetPos.x - _fullMapCam.transform.position.x) / half, -0.96f, 0.96f);
                    float ny = Mathf.Clamp((targetPos.z - _fullMapCam.transform.position.z) / half, -0.96f, 0.96f);
                    _fullMapPlayerArrow.anchoredPosition = new Vector2(nx * 270f, ny * 270f);
                    _fullMapPlayerArrow.localRotation = Quaternion.Euler(0f, 0f, -targetYaw);
                }

                if (_hpFill != null) _hpFill.fillAmount = Mathf.Clamp01(_player.health / _player.maxHealth);
                bool hasArmour = _player.armour > 0.1f;
                if (_armourBarObj != null && _armourBarObj.activeSelf != hasArmour)
                    _armourBarObj.SetActive(hasArmour);
                if (hasArmour && _arFill != null)
                    _arFill.fillAmount = Mathf.Clamp01(_player.armour / _player.maxArmour);

                if (_speedText != null)
                    _speedText.text = _player.IsInVehicle ? $"{Mathf.RoundToInt(_player.CurrentVehicle.CurrentSpeedKmh)} km/h" : "";
            }

            if (_moneyText != null)
                _moneyText.text = $"₹ {SaveManager.Data.money}";

            _fpsTimer += Time.unscaledDeltaTime;
            _fpsFrames++;
            if (_fpsTimer >= 0.5f)
            {
                if (_fpsText != null) _fpsText.text = $"FPS: {Mathf.RoundToInt(_fpsFrames / _fpsTimer)}";
                _fpsTimer = 0f; _fpsFrames = 0;
            }
        }

        private void OnDestroy()
        {
            if (_minimapRT != null) _minimapRT.Release();
            if (_fullMapRT != null) _fullMapRT.Release();
        }

        private Image MakeBar(string name, Transform parent, float y, Color col, out GameObject bgObj)
        {
            var bg = MakePanel(name + "_BG", parent, new Vector2(0.5f, 1f), new Vector2(0f, y), new Vector2(194f, 14f), Palette.ButtonNeutral, ProceduralVisuals.GetRoundedSprite(6f, 1f));
            bgObj = bg.gameObject;
            var fillGo = new GameObject("Fill");
            var frt = fillGo.AddComponent<RectTransform>();
            frt.SetParent(bg, false);
            frt.anchorMin = Vector2.zero; frt.anchorMax = Vector2.one;
            frt.offsetMin = new Vector2(1f, 1f); frt.offsetMax = new Vector2(-1f, -1f);
            var img = fillGo.AddComponent<Image>();
            img.color = col;
            img.type = Image.Type.Filled;
            img.fillMethod = Image.FillMethod.Horizontal;
            img.fillAmount = 1f;
            return img;
        }

        private RectTransform MakePanel(string name, Transform parent, Vector2 anchor, Vector2 pos, Vector2 size, Color col, Sprite spr)
        {
            var go = new GameObject(name);
            var rt = go.AddComponent<RectTransform>();
            rt.SetParent(parent, false);
            SetRect(rt, anchor, pos, size);
            var img = go.AddComponent<Image>();
            img.color = col;
            if (spr != null) { img.sprite = spr; img.type = Image.Type.Sliced; }
            return rt;
        }

        private Text MakeText(string name, Transform parent, string txt, int size, FontStyle style, Color col, Font font)
        {
            var go = new GameObject(name);
            var rt = go.AddComponent<RectTransform>();
            rt.SetParent(parent, false);
            var t = go.AddComponent<Text>();
            t.text = txt; t.font = font; t.fontSize = size; t.fontStyle = style; t.color = col;
            return t;
        }

        private Button MakeButton(string name, Transform parent, Vector2 anchor, Vector2 pos, Vector2 size, string label, Color bg, Sprite spr, Font font)
        {
            var rt = MakePanel(name, parent, anchor, pos, size, bg, spr);
            var btn = rt.gameObject.AddComponent<Button>();
            var t = MakeText("Label", rt, label, 14, FontStyle.Bold, Palette.TextPrimary, font);
            t.alignment = TextAnchor.MiddleCenter;
            t.rectTransform.anchorMin = Vector2.zero; t.rectTransform.anchorMax = Vector2.one;
            t.rectTransform.offsetMin = Vector2.zero; t.rectTransform.offsetMax = Vector2.zero;
            return btn;
        }

        private void SetRect(RectTransform rt, Vector2 anchor, Vector2 pos, Vector2 size)
        {
            rt.anchorMin = anchor; rt.anchorMax = anchor;
            rt.anchoredPosition = pos;
            rt.sizeDelta = size;
        }
    }
}
