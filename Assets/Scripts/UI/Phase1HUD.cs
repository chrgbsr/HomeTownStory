using System.Collections.Generic;
using HomeTownStory.Character;
using HomeTownStory.Core;
using HomeTownStory.InputSystemBridge;
using HomeTownStory.Systems;
using HomeTownStory.TownSystem;
using HomeTownStory.World;
using UnityEngine;
using UnityEngine.UI;

namespace HomeTownStory.UI
{
    /// <summary>
    /// Minimal GTA Vice City Mobile-style HUD:
    /// - TOP-LEFT: Crisp UI Vector Minimap (NEVER blank or foggy!) + Health, Money (₹),
    ///   Armour (ONLY when > 0), and Wanted Stars (ONLY when > 0). Tap map for Full 5 km Region Map!
    /// - TOP-RIGHT: ONE clean Settings button (⚙) holding GFX, SFX, Tilt, Layout, Avatar,
    ///   Missions, Shops, Build Mode, Cheats, Town Travel, and CREDITS (no clutter on screen!).
    /// </summary>
    public class Phase1HUD : MonoBehaviour
    {
        private PlayerController _player;
        private TownPackData _town;
        private System.Action _onCustomizeClicked;
        private System.Action<string> _onTravelTown;
        private List<TownRoadSegment> _roads = new List<TownRoadSegment>();
        private List<TownBuildingSpec> _buildings = new List<TownBuildingSpec>();

        private Text _moneyText;
        private Text _starsText;
        private Text _wantedSubText;
        private Text _speedText;
        private Text _bannerText;
        private GameObject _armourBarObj;
        private GameObject _bustBarObj;
        private GameObject _crosshairObj;
        private Image _hpFill;
        private Image _arFill;
        private Image _bustFill;

        // Crisp Texture2D radar maps (immune to camera fog!)
        private Texture2D _miniTex;
        private RawImage _miniImg;
        private RectTransform _miniArrow;
        private GameObject _fullMapOverlay;
        private Texture2D _fullMapTex;
        private RawImage _fullMapImg;
        private RectTransform _fullMapArrow;
        private float _fullMapRadius = 600f;

        // Settings Modal
        private GameObject _settingsModal;
        private Transform _settingsContent;
        private Font _font;
        private Sprite _pill;
        private int _activeTab;

        public static Phase1HUD Create(PlayerController player, TownPackData town, List<TownRoadSegment> roads, List<TownBuildingSpec> buildings,
            System.Action onCustomize, System.Action<string> onTravelTown)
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
            hud._town = town;
            hud._roads = roads ?? new List<TownRoadSegment>();
            hud._buildings = buildings ?? new List<TownBuildingSpec>();
            hud._onCustomizeClicked = onCustomize;
            hud._onTravelTown = onTravelTown;
            hud._font = Palette.GetUIFont();
            hud._pill = ProceduralVisuals.GetRoundedSprite(14f, 2f);
            hud.Build(go.transform);
            hud.RedrawFullMap();
            return hud;
        }

        public void UpdateTownData(TownPackData town, List<TownRoadSegment> roads, List<TownBuildingSpec> buildings)
        {
            _town = town;
            _roads = roads ?? new List<TownRoadSegment>();
            _buildings = buildings ?? new List<TownBuildingSpec>();
            RedrawFullMap();
        }

        private void Build(Transform root)
        {
            Sprite arrowSpr = ProceduralVisuals.GetArrowSprite();
            Sprite circle = ProceduralVisuals.GetCircleSprite(false);

            // --- TOP-LEFT: CRISP VECTOR MINIMAP ---
            var mapFrame = MakePanel("MinimapFrame", root, new Vector2(0f, 1f), new Vector2(82f, -82f), new Vector2(138f, 138f), Palette.Hex("#0F131AE0"), _pill);
            mapFrame.gameObject.AddComponent<Button>().onClick.AddListener(ToggleFullMap);

            _miniTex = new Texture2D(160, 160, TextureFormat.RGBA32, false);
            _miniTex.filterMode = FilterMode.Bilinear;
            var miniGo = new GameObject("MiniFeed");
            var miniRt = miniGo.AddComponent<RectTransform>();
            miniRt.SetParent(mapFrame, false);
            miniRt.anchorMin = Vector2.zero; miniRt.anchorMax = Vector2.one;
            miniRt.offsetMin = new Vector2(5f, 5f); miniRt.offsetMax = new Vector2(-5f, -5f);
            _miniImg = miniGo.AddComponent<RawImage>();
            _miniImg.texture = _miniTex;

            var aGo = new GameObject("PlayerArrow");
            _miniArrow = aGo.AddComponent<RectTransform>();
            _miniArrow.SetParent(miniRt, false);
            _miniArrow.sizeDelta = new Vector2(16f, 16f);
            var aImg = aGo.AddComponent<Image>();
            aImg.sprite = arrowSpr;
            aImg.color = Palette.AccentMarigold;

            // Minimal GTA VC stats right beside radar
            _moneyText = MakeText("Money", root, $"₹ {SaveManager.Data.money}", 20, FontStyle.Bold, Palette.SafehouseGreen, _font);
            SetRect(_moneyText.rectTransform, new Vector2(0f, 1f), new Vector2(246f, -30f), new Vector2(180f, 28f));

            _hpFill = MakeBar("HP", root, new Vector2(0f, 1f), new Vector2(246f, -58f), new Vector2(168f, 12f), Palette.HealthRed, out _);
            _arFill = MakeBar("Armour", root, new Vector2(0f, 1f), new Vector2(246f, -76f), new Vector2(168f, 10f), Palette.ArmourBlue, out _armourBarObj);
            _armourBarObj.SetActive(_player != null && _player.armour > 0.1f);

            // Prominent 5-Star Wanted Level right beside top-right Settings button!
            _starsText = MakeText("WantedStars", root, "", 28, FontStyle.Bold, Palette.AccentMarigold, _font);
            _starsText.alignment = TextAnchor.MiddleRight;
            SetRect(_starsText.rectTransform, new Vector2(1f, 1f), new Vector2(-178f, -38f), new Vector2(210f, 34f));

            _wantedSubText = MakeText("WantedSub", root, "", 13, FontStyle.Bold, Palette.CarRed, _font);
            _wantedSubText.alignment = TextAnchor.MiddleRight;
            SetRect(_wantedSubText.rectTransform, new Vector2(1f, 1f), new Vector2(-178f, -66f), new Vector2(240f, 22f));

            _bustFill = MakeBar("BustBar", root, new Vector2(1f, 1f), new Vector2(-178f, -86f), new Vector2(168f, 10f), Palette.CarRed, out _bustBarObj);
            _bustBarObj.SetActive(false);

            // Center mission / powerup banner
            _bannerText = MakeText("Banner", root, "", 18, FontStyle.Bold, Palette.AccentMarigold, _font);
            _bannerText.alignment = TextAnchor.MiddleCenter;
            SetRect(_bannerText.rectTransform, new Vector2(0.5f, 1f), new Vector2(0f, -34f), new Vector2(680f, 34f));

            // Speedometer bottom-center
            _speedText = MakeText("Speed", root, "", 26, FontStyle.Bold, Palette.AccentMarigold, _font);
            _speedText.alignment = TextAnchor.MiddleCenter;
            SetRect(_speedText.rectTransform, new Vector2(0.5f, 0f), new Vector2(0f, 92f), new Vector2(220f, 36f));

            // --- TOP-RIGHT: ONE SINGLE CLEAN SETTINGS BUTTON (⚙) ---
            var gear = MakePanel("Btn_Settings", root, new Vector2(1f, 1f), new Vector2(-46f, -46f), new Vector2(58f, 58f), Palette.Hex("#141922D8"), circle);
            gear.gameObject.AddComponent<Button>().onClick.AddListener(() => { AudioManager.Instance?.PlayClick(); ToggleSettings(); });
            var gearTxt = MakeText("Icon", gear, "≡", 30, FontStyle.Bold, Palette.TextPrimary, _font);
            gearTxt.alignment = TextAnchor.MiddleCenter;
            gearTxt.rectTransform.anchorMin = Vector2.zero; gearTxt.rectTransform.anchorMax = Vector2.one;
            gearTxt.rectTransform.offsetMin = Vector2.zero; gearTxt.rectTransform.offsetMax = Vector2.zero;

            // Clean center-screen weapon crosshair (shown ONLY when aiming a weapon!)
            var cross = MakePanel("Crosshair", root, new Vector2(0.5f, 0.5f), Vector2.zero, new Vector2(22f, 22f), new Color(1f, 1f, 1f, 0f), null);
            MakePanel("CH_H", cross, new Vector2(0.5f, 0.5f), Vector2.zero, new Vector2(18f, 2.5f), Palette.AccentMarigold, null);
            MakePanel("CH_V", cross, new Vector2(0.5f, 0.5f), Vector2.zero, new Vector2(2.5f, 18f), Palette.AccentMarigold, null);
            MakePanel("CH_Dot", cross, new Vector2(0.5f, 0.5f), Vector2.zero, new Vector2(4f, 4f), Palette.CarRed, null);
            _crosshairObj = cross.gameObject;
            _crosshairObj.SetActive(false);

            BuildFullMapModal(root, arrowSpr);
            BuildSettingsModal(root);
        }

        private void BuildFullMapModal(Transform root, Sprite arrowSpr)
        {
            var ov = MakePanel("FullMapOverlay", root, new Vector2(0.5f, 0.5f), Vector2.zero, Vector2.zero, new Color(0.05f, 0.06f, 0.09f, 0.96f), null);
            ov.anchorMin = Vector2.zero; ov.anchorMax = Vector2.one; ov.offsetMin = Vector2.zero; ov.offsetMax = Vector2.zero;
            _fullMapOverlay = ov.gameObject;

            var title = MakeText("FMTitle", ov, (_town != null ? _town.displayName.ToUpperInvariant() : "WORLD") + "  •  5 KM MAP", 21, FontStyle.Bold, Palette.AccentMarigold, _font);
            title.alignment = TextAnchor.MiddleCenter;
            SetRect(title.rectTransform, new Vector2(0.5f, 1f), new Vector2(0f, -34f), new Vector2(700f, 34f));

            _fullMapTex = new Texture2D(320, 320, TextureFormat.RGBA32, false);
            _fullMapTex.filterMode = FilterMode.Bilinear;
            var fmGo = new GameObject("FullMapFeed");
            var fmRt = fmGo.AddComponent<RectTransform>();
            fmRt.SetParent(ov, false);
            fmRt.anchorMin = new Vector2(0.5f, 0.5f); fmRt.anchorMax = new Vector2(0.5f, 0.5f);
            fmRt.sizeDelta = new Vector2(540f, 540f);
            _fullMapImg = fmGo.AddComponent<RawImage>();
            _fullMapImg.texture = _fullMapTex;

            var fArr = new GameObject("FMArrow");
            _fullMapArrow = fArr.AddComponent<RectTransform>();
            _fullMapArrow.SetParent(fmRt, false);
            _fullMapArrow.sizeDelta = new Vector2(20f, 20f);
            var fImg = fArr.AddComponent<Image>();
            fImg.sprite = arrowSpr;
            fImg.color = Palette.SafehouseGreen;

            MakeButton("CloseMap", ov, new Vector2(1f, 1f), new Vector2(-84f, -36f), new Vector2(120f, 44f), "CLOSE ✕", Palette.ButtonDanger).onClick.AddListener(ToggleFullMap);
            MakeButton("ZoomIn", ov, new Vector2(1f, 0.5f), new Vector2(-88f, 38f), new Vector2(104f, 46f), "ZOOM +", Palette.PanelLight).onClick.AddListener(() => { _fullMapRadius = Mathf.Max(140f, _fullMapRadius * 0.55f); RedrawFullMap(); });
            MakeButton("ZoomOut", ov, new Vector2(1f, 0.5f), new Vector2(-88f, -24f), new Vector2(104f, 46f), "ZOOM -", Palette.PanelLight).onClick.AddListener(() => { _fullMapRadius = Mathf.Min(5000f, _fullMapRadius * 1.75f); RedrawFullMap(); });

            var leg = MakeText("Legend", ov, "Roads (grey/gold)  •  Landmarks (orange)  •  Safe/Park/Stadium (green)  •  Temples (cream)", 13, FontStyle.Normal, Palette.TextMuted, _font);
            leg.alignment = TextAnchor.MiddleCenter;
            SetRect(leg.rectTransform, new Vector2(0.5f, 0f), new Vector2(0f, 24f), new Vector2(820f, 24f));

            _fullMapOverlay.SetActive(false);
        }

        private void BuildSettingsModal(Transform root)
        {
            var ov = MakePanel("SettingsModal", root, new Vector2(0.5f, 0.5f), Vector2.zero, Vector2.zero, new Color(0.03f, 0.05f, 0.09f, 0.88f), null);
            ov.anchorMin = Vector2.zero; ov.anchorMax = Vector2.one; ov.offsetMin = Vector2.zero; ov.offsetMax = Vector2.zero;
            _settingsModal = ov.gameObject;

            Sprite cardSpr = ProceduralVisuals.GetRoundedSprite(18f, 1.5f);
            var card = MakePanel("SettingsCard", ov, new Vector2(0.5f, 0.5f), Vector2.zero, new Vector2(980f, 560f), Palette.Hex("#0F141DF8"), cardSpr);

            // Top sleek header bar + thin amber accent divider
            var h = MakeText("Header", card, "PAUSE MENU", 22, FontStyle.Bold, Palette.TextPrimary, _font);
            SetRect(h.rectTransform, new Vector2(0f, 1f), new Vector2(140f, -34f), new Vector2(240f, 34f));

            var accent = MakePanel("HeaderRule", card, new Vector2(0.5f, 1f), new Vector2(0f, -64f), new Vector2(932f, 2f), new Color(0.96f, 0.65f, 0.14f, 0.55f), null);

            var resumeBtn = MakeButton("CloseSet", card, new Vector2(1f, 1f), new Vector2(-82f, -34f), new Vector2(124f, 38f), "RESUME  ▶", Palette.SafehouseGreen);
            resumeBtn.onClick.AddListener(ToggleSettings);

            // Clean modern LEFT SIDEBAR navigation tabs
            var sidebar = MakePanel("Sidebar", card, new Vector2(0f, 0.5f), new Vector2(106f, -30f), new Vector2(180f, 456f), Palette.Hex("#141B27CC"), ProceduralVisuals.GetRoundedSprite(12f, 1f));
            string[] tabs = { "SETTINGS", "MISSIONS", "SHOPS", "BUILD / CHEATS", "TRAVEL", "CREDITS" };
            for (int i = 0; i < tabs.Length; i++)
            {
                int idx = i;
                var b = MakeButton($"Tab_{i}", sidebar, new Vector2(0.5f, 1f), new Vector2(0f, -42f - i * 64f), new Vector2(156f, 48f), tabs[i], Palette.Hex("#1E2736CC"));
                b.onClick.AddListener(() => { AudioManager.Instance?.PlayClick(); ShowSettingsTab(idx); });
            }

            var content = new GameObject("Content");
            _settingsContent = content.AddComponent<RectTransform>();
            _settingsContent.SetParent(card, false);
            var crt = (RectTransform)_settingsContent;
            crt.anchorMin = new Vector2(0.22f, 0.06f); crt.anchorMax = new Vector2(0.97f, 0.85f);
            crt.offsetMin = Vector2.zero; crt.offsetMax = Vector2.zero;

            _settingsModal.SetActive(false);
        }

        private void ToggleSettings()
        {
            bool open = !_settingsModal.activeSelf;
            _settingsModal.SetActive(open);
            Time.timeScale = open ? 0f : 1f;
            if (open) ShowSettingsTab(_activeTab);
        }

        private void ClearContent()
        {
            for (int i = _settingsContent.childCount - 1; i >= 0; i--)
                Destroy(_settingsContent.GetChild(i).gameObject);
        }

        private void ShowSettingsTab(int tab)
        {
            _activeTab = tab;
            ClearContent();

            // Highlight active sidebar tab cleanly
            var sidebar = _settingsModal.transform.Find("SettingsCard/Sidebar");
            if (sidebar != null)
            {
                for (int i = 0; i < 6; i++)
                {
                    var t = sidebar.Find($"Tab_{i}");
                    if (t != null)
                    {
                        var img = t.GetComponent<Image>();
                        if (img != null) img.color = (i == tab) ? Palette.AccentMarigold : Palette.Hex("#1E2736CC");
                        var lbl = t.GetComponentInChildren<Text>();
                        if (lbl != null) lbl.color = (i == tab) ? Palette.Hex("#0F141D") : Palette.TextPrimary;
                    }
                }
            }

            int row = 0, col = 0;
            System.Action<string, Color, System.Action> addBtn = (label, color, action) =>
            {
                var rt = MakePanel(label, _settingsContent, new Vector2(0f, 1f),
                    new Vector2(182f + col * 368f, -34f - row * 68f), new Vector2(348f, 54f), Palette.Hex("#18202ECC"), ProceduralVisuals.GetRoundedSprite(10f, 1f));
                // Slim left accent strip gives ultra-clean modern AAA game look!
                MakePanel("Accent", rt, new Vector2(0f, 0.5f), new Vector2(3f, 0f), new Vector2(5f, 34f), color, null);
                var btn = rt.gameObject.AddComponent<Button>();
                var txt = MakeText("Label", rt, label, 14, FontStyle.Bold, Palette.TextPrimary, _font);
                txt.alignment = TextAnchor.MiddleLeft;
                txt.rectTransform.anchorMin = Vector2.zero; txt.rectTransform.anchorMax = Vector2.one;
                txt.rectTransform.offsetMin = new Vector2(18f, 0f); txt.rectTransform.offsetMax = new Vector2(-12f, 0f);
                btn.onClick.AddListener(() => { AudioManager.Instance?.PlayClick(); action?.Invoke(); });
                col++; if (col >= 2) { col = 0; row++; }
            };

            if (tab == 0) // SETTINGS
            {
                addBtn($"GRAPHICS: {GraphicsQualityManager.CurrentTier}", Palette.ButtonNeutral, () => { GraphicsQualityManager.CycleNext(); ShowSettingsTab(0); });
                addBtn((AudioManager.Instance != null && AudioManager.Instance.IsMuted) ? "AUDIO: MUTED" : "AUDIO: ON", Palette.ButtonNeutral, () => { AudioManager.Instance?.ToggleMute(); ShowSettingsTab(0); });
                addBtn(TouchControlsUI.UseTiltSteering ? "TILT STEER: ON" : "TILT STEER: OFF", Palette.ButtonNeutral, () =>
                {
                    var tc = FindFirstObjectByType<TouchControlsUI>(); tc?.ToggleTiltSteering(); ShowSettingsTab(0);
                });
                addBtn("EDIT TOUCH LAYOUT", Palette.ButtonNeutral, () =>
                {
                    ToggleSettings(); FindFirstObjectByType<TouchControlsUI>()?.ToggleLayoutEditMode();
                });
                addBtn("CUSTOMIZE AVATAR", Palette.ButtonNeutral, () => { ToggleSettings(); _onCustomizeClicked?.Invoke(); });
                addBtn("SAVE GAME", Palette.ButtonPositive, () => { _player?.PersistStats(); ShowSettingsTab(0); });
                addBtn("RESTART GAME", Palette.ButtonDanger, () =>
                {
                    Time.timeScale = 1f;
                    WantedSystem.Instance?.ClearWanted();
                    SaveManager.Save();
                    UnityEngine.SceneManagement.SceneManager.LoadScene(UnityEngine.SceneManagement.SceneManager.GetActiveScene().buildIndex);
                });
            }
            else if (tab == 1) // MISSIONS & MINI-GAMES
            {
                addBtn("RUNAWAY GOAT (+₹450)", Palette.AccentMarigold, () => { ToggleSettings(); MissionManager.Instance?.StartMission(MissionKind.RunawayGoat); });
                addBtn("CHAI DELIVERY (+₹350)", Palette.AccentMarigold, () => { ToggleSettings(); MissionManager.Instance?.StartMission(MissionKind.ChaiDelivery); });
                addBtn("DJ SPEAKERS (+₹650)", Palette.AccentMarigold, () => { ToggleSettings(); MissionManager.Instance?.StartMission(MissionKind.WeddingDJ); });
                addBtn("MONKEY CHASE (+₹350)", Palette.AccentMarigold, () => { ToggleSettings(); MissionManager.Instance?.StartMission(MissionKind.MonkeyChase); });
                addBtn("TAXI JOB (+₹350)", Palette.ButtonNeutral, () => { ToggleSettings(); MissionManager.Instance?.StartMission(MissionKind.TaxiJob); });
                addBtn("BOSS FIGHT (+₹2500)", Palette.ButtonDanger, () => { ToggleSettings(); MissionManager.Instance?.StartMission(MissionKind.VillainBoss); });
                addBtn("KITE FLYING (+₹150)", Palette.ButtonPositive, () => { ToggleSettings(); MissionManager.Instance?.PlayMiniGameReward("KITE FLYING", 150); });
                addBtn("CRICKET HIT (+₹200)", Palette.ButtonPositive, () => { ToggleSettings(); MissionManager.Instance?.PlayMiniGameReward("CRICKET", 200); });
                addBtn("POND FISHING (+₹120)", Palette.ButtonPositive, () => { ToggleSettings(); MissionManager.Instance?.PlayMiniGameReward("FISHING", 120); });
                addBtn("CARROM (+₹100)", Palette.ButtonPositive, () => { ToggleSettings(); MissionManager.Instance?.PlayMiniGameReward("CARROM", 100); });
                addBtn("BIKE STUNT (+₹250)", Palette.ButtonPositive, () => { ToggleSettings(); MissionManager.Instance?.PlayMiniGameReward("BIKE STUNT", 250); });
                addBtn("FARM HARVEST (+₹220)", Palette.ButtonPositive, () => { ToggleSettings(); MissionManager.Instance?.PlayMiniGameReward("FARMING", 220); });
            }
            else if (tab == 2) // SHOPS & GEAR
            {
                addBtn("PISTOL (₹300)", Palette.ButtonNeutral, () => WeaponSystem.Instance?.BuyWeapon(WeaponKind.Pistol, 300, 48));
                addBtn("SMG (₹650)", Palette.ButtonNeutral, () => WeaponSystem.Instance?.BuyWeapon(WeaponKind.SMG, 650, 90));
                addBtn("SHOTGUN (₹850)", Palette.ButtonNeutral, () => WeaponSystem.Instance?.BuyWeapon(WeaponKind.Shotgun, 850, 28));
                addBtn("LAUNCHER (₹1500)", Palette.ButtonDanger, () => WeaponSystem.Instance?.BuyWeapon(WeaponKind.Launcher, 1500, 12));
                addBtn("GRENADES (₹400)", Palette.ButtonDanger, () => WeaponSystem.Instance?.BuyWeapon(WeaponKind.Grenade, 400, 8));
                addBtn("HEAVY SNIPER (₹1800)", Palette.ButtonDanger, () => WeaponSystem.Instance?.BuyWeapon(WeaponKind.Sniper, 1800, 20));
                addBtn("STICKY BOMB (₹750)", Palette.ButtonDanger, () => WeaponSystem.Instance?.BuyWeapon(WeaponKind.StickyBomb, 750, 6));
                addBtn("FULL ARMOUR (₹200)", Palette.ArmourBlue, () => { if (SaveManager.Data.money >= 200 && _player != null) { SaveManager.Data.money -= 200; _player.armour = _player.maxArmour; SaveManager.Save(); } });
                addBtn("FULL HEALTH (₹100)", Palette.ButtonPositive, () => { if (SaveManager.Data.money >= 100 && _player != null) { SaveManager.Data.money -= 100; _player.health = _player.maxHealth; SaveManager.Save(); } });
                addBtn("BUY JETPACK (₹2000)", Palette.AccentMarigold, () => { if (SaveManager.Data.money >= 2000 && _player != null) { SaveManager.Data.money -= 2000; _player.HasJetpack = true; SaveManager.Save(); } });
            }
            else if (tab == 3) // BUILD & CHEAT KEYPAD
            {
                addBtn("PLACE BLOCK", Palette.ButtonPositive, () => { ToggleSettings(); PlotBuilderSystem.Instance?.PlaceBlockInFront(); });
                addBtn("ROTATE BLOCK", Palette.ButtonNeutral, () => PlotBuilderSystem.Instance?.RotateNext());
                addBtn("DELETE BLOCK", Palette.ButtonDanger, () => PlotBuilderSystem.Instance?.DeleteLast());
                addBtn("CHEAT: +₹5000", Palette.AccentMarigold, () => { SaveManager.Data.money += 5000; SaveManager.Save(); });
                addBtn("CHEAT: ALL GUNS", Palette.AccentMarigold, () => WeaponSystem.Instance?.UnlockAllWeapons());
                addBtn("CHEAT: GOD MODE", Palette.ArmourBlue, () => { if (_player != null) _player.GodMode = !_player.GodMode; });
                addBtn("CHEAT: CLEAR COPS", Palette.ButtonPositive, () => WantedSystem.Instance?.ClearWanted());
                addBtn("CHEAT: JETPACK", Palette.AccentMarigold, () => { if (_player != null) _player.HasJetpack = true; });
                addBtn("WEATHER: RAIN", Palette.ArmourBlue, () => DayNightWeatherSystem.Instance?.SetRain(!(DayNightWeatherSystem.Instance != null && DayNightWeatherSystem.Instance.isRaining)));
                addBtn("TIME: DAY", Palette.ButtonNeutral, () => DayNightWeatherSystem.Instance?.SetTime(13f));
                addBtn("TIME: NIGHT", Palette.ButtonNeutral, () => DayNightWeatherSystem.Instance?.SetTime(22f));
                addBtn("ZOMBIE NIGHT!", Palette.ButtonDanger, () => { DayNightWeatherSystem.Instance?.ToggleZombieNight(!(DayNightWeatherSystem.Instance != null && DayNightWeatherSystem.Instance.zombieNightActive)); ToggleSettings(); });
            }
            else if (tab == 4) // WORLD MAP TRAVEL
            {
                addBtn("ROAD → KUSHALGARH", Palette.ButtonPositive, () => { ToggleSettings(); _onTravelTown?.Invoke("kushalgarh"); });
                addBtn("TRAIN → BANSWARA", Palette.ArmourBlue, () => { ToggleSettings(); _onTravelTown?.Invoke("banswara"); });
                addBtn("PLANE → NORTHREACH", Palette.AccentMarigold, () => { ToggleSettings(); _onTravelTown?.Invoke("northreach"); });
            }
            else if (tab == 5) // CREDITS (cleanly inside Settings > Credits!)
            {
                var cr = MakeText("CreditsTxt", _settingsContent,
                    "HOMETOWN STORY  —  v1.7.0\n\n" +
                    "Original 3D Open-World Action-Adventure (Unity 6 URP, Android)\n\n" +
                    "Map & Road Data:\n" +
                    "Map data © OpenStreetMap contributors (openstreetmap.org)\n\n" +
                    "Town Pack Architecture:\n" +
                    "Zero-code data-driven Town Packs (Kushalgarh & Banswara)\n\n" +
                    "Audio & Textures:\n" +
                    "100% original procedural synthesized SFX & surfaces",
                    18, FontStyle.Bold, Palette.TextPrimary, _font);
                cr.alignment = TextAnchor.MiddleCenter;
                var rt = cr.rectTransform;
                rt.anchorMin = Vector2.zero; rt.anchorMax = Vector2.one;
                rt.offsetMin = Vector2.zero; rt.offsetMax = Vector2.zero;
            }
        }

        private void ToggleFullMap()
        {
            AudioManager.Instance?.PlayClick();
            bool open = !_fullMapOverlay.activeSelf;
            _fullMapOverlay.SetActive(open);
            if (open) RedrawFullMap();
        }

        private void DrawVectorMap(Texture2D tex, Vector2 centerXZ, float radius)
        {
            int w = tex.width, h = tex.height;
            Color bg = Palette.Hex("#1A2229");
            Color roadMain = Palette.Hex("#D8B86A");
            Color roadSub = Palette.Hex("#5B6773");
            Color bldCol = Palette.Hex("#C96846");
            Color parkCol = Palette.Hex("#4E9A54");
            Color templeCol = Palette.Hex("#F8F5EF");

            var px = new Color[w * h];
            for (int i = 0; i < px.Length; i++) px[i] = bg;

            System.Action<Vector2, Vector2, Color, int> drawLine = (a, b, col, thick) =>
            {
                int x0 = Mathf.RoundToInt(((a.x - centerXZ.x) / (radius * 2f) + 0.5f) * w);
                int y0 = Mathf.RoundToInt(((a.y - centerXZ.y) / (radius * 2f) + 0.5f) * h);
                int x1 = Mathf.RoundToInt(((b.x - centerXZ.x) / (radius * 2f) + 0.5f) * w);
                int y1 = Mathf.RoundToInt(((b.y - centerXZ.y) / (radius * 2f) + 0.5f) * h);
                int steps = Mathf.Max(1, Mathf.Max(Mathf.Abs(x1 - x0), Mathf.Abs(y1 - y0)));
                if (steps > 400) steps = 400;
                for (int s = 0; s <= steps; s++)
                {
                    int x = Mathf.RoundToInt(Mathf.Lerp(x0, x1, (float)s / steps));
                    int y = Mathf.RoundToInt(Mathf.Lerp(y0, y1, (float)s / steps));
                    for (int dy = -thick; dy <= thick; dy++)
                        for (int dx = -thick; dx <= thick; dx++)
                        {
                            int tx = x + dx, ty = y + dy;
                            if (tx >= 0 && tx < w && ty >= 0 && ty < h)
                                px[ty * w + tx] = col;
                        }
                }
            };

            foreach (var r in _roads)
            {
                if (r.pointsXZ == null || r.pointsXZ.Count < 2) continue;
                Color c = r.isMainRoad ? roadMain : roadSub;
                int th = r.isMainRoad ? 1 : 0;
                for (int i = 0; i < r.pointsXZ.Count - 1; i++)
                    drawLine(r.pointsXZ[i], r.pointsXZ[i + 1], c, th);
            }

            foreach (var b in _buildings)
            {
                int bx = Mathf.RoundToInt(((b.centerXZ.x - centerXZ.x) / (radius * 2f) + 0.5f) * w);
                int by = Mathf.RoundToInt(((b.centerXZ.y - centerXZ.y) / (radius * 2f) + 0.5f) * h);
                int sz = Mathf.Clamp(Mathf.RoundToInt((Mathf.Max(b.sizeXZ.x, b.sizeXZ.y) / (radius * 2f)) * w * 0.5f), 2, 6);
                Color c = (b.category == BuildingCategory.Park || b.category == BuildingCategory.Stadium || b.category == BuildingCategory.Safehouse) ? parkCol :
                          (b.category == BuildingCategory.Temple) ? templeCol : bldCol;
                for (int dy = -sz; dy <= sz; dy++)
                    for (int dx = -sz; dx <= sz; dx++)
                    {
                        int tx = bx + dx, ty = by + dy;
                        if (tx >= 0 && tx < w && ty >= 0 && ty < h) px[ty * w + tx] = c;
                    }
            }

            tex.SetPixels(px);
            tex.Apply();
        }

        private void RedrawFullMap()
        {
            if (_fullMapTex == null) return;
            Vector2 c = _player != null ? new Vector2(_player.transform.position.x, _player.transform.position.z) : Vector2.zero;
            DrawVectorMap(_fullMapTex, c, _fullMapRadius);
        }

        private float _miniTimer;
        private void Update()
        {
            if (_player == null) return;
            Vector3 pPos = _player.IsInVehicle ? _player.CurrentVehicle.transform.position : _player.transform.position;
            float pYaw = _player.IsInVehicle ? _player.CurrentVehicle.transform.eulerAngles.y : _player.transform.eulerAngles.y;

            _miniTimer -= Time.unscaledDeltaTime;
            if (_miniTimer <= 0f)
            {
                _miniTimer = 0.25f; // Crisp 4 Hz radar redraw — super lightweight for 4 GB phones!
                DrawVectorMap(_miniTex, new Vector2(pPos.x, pPos.z), 130f);
            }
            if (_miniArrow != null) _miniArrow.localRotation = Quaternion.Euler(0f, 0f, -pYaw);

            if (_fullMapOverlay != null && _fullMapOverlay.activeSelf && _fullMapArrow != null)
                _fullMapArrow.localRotation = Quaternion.Euler(0f, 0f, -pYaw);

            if (_hpFill != null) _hpFill.fillAmount = Mathf.Clamp01(_player.health / _player.maxHealth);
            bool hasArmour = _player.armour > 0.1f;
            if (_armourBarObj != null && _armourBarObj.activeSelf != hasArmour) _armourBarObj.SetActive(hasArmour);
            if (hasArmour && _arFill != null) _arFill.fillAmount = Mathf.Clamp01(_player.armour / _player.maxArmour);

            int stars = WantedSystem.Instance != null ? WantedSystem.Instance.Stars : 0;
            bool evading = WantedSystem.Instance != null && WantedSystem.Instance.IsEvading;
            float bust01 = WantedSystem.Instance != null ? WantedSystem.Instance.BustProgress01 : 0f;
            if (_starsText != null)
            {
                if (stars > 0)
                {
                    _starsText.text = new string('★', stars) + new string('☆', 5 - stars);
                    bool flash = Mathf.Sin(Time.unscaledTime * (evading ? 6f : 12f)) > 0f;
                    _starsText.color = evading ? (flash ? Palette.ArmourBlue : Palette.TextPrimary)
                                               : (flash ? Palette.CarRed : Palette.AccentMarigold);
                }
                else
                {
                    _starsText.text = "";
                }
            }
            if (_wantedSubText != null)
                _wantedSubText.text = stars > 0 && WantedSystem.Instance != null ? WantedSystem.Instance.StatusBanner : "";
            if (_bustBarObj != null)
            {
                _bustBarObj.SetActive(bust01 > 0.02f);
                if (bust01 > 0.02f && _bustFill != null) _bustFill.fillAmount = bust01;
            }

            if (_moneyText != null) _moneyText.text = $"₹ {SaveManager.Data.money}";
            if (_speedText != null) _speedText.text = _player.IsInVehicle ? $"{Mathf.RoundToInt(_player.CurrentVehicle.CurrentSpeedKmh)} km/h" : (_player.IsSwimming ? "SWIMMING" : "");
            if (_crosshairObj != null && WeaponSystem.Instance != null)
            {
                bool aim = !_player.IsInVehicle && !_player.IsSwimming && WeaponSystem.Instance.CurrentWeapon != WeaponKind.Fist;
                if (_crosshairObj.activeSelf != aim) _crosshairObj.SetActive(aim);
            }

            if (_bannerText != null)
            {
                string m = !string.IsNullOrEmpty(PowerUpSystem.Instance != null ? PowerUpSystem.Instance.ActiveBanner : "")
                    ? PowerUpSystem.Instance.ActiveBanner
                    : (MissionManager.Instance != null && !string.IsNullOrEmpty(MissionManager.Instance.ActiveTitle)
                        ? $"{MissionManager.Instance.ActiveTitle} ({Mathf.Max(0, Mathf.CeilToInt(MissionManager.Instance.MissionTimer))}s)"
                        : "");
                _bannerText.text = m;
            }
        }

        private Image MakeBar(string name, Transform parent, Vector2 anchor, Vector2 pos, Vector2 size, Color col, out GameObject bgObj)
        {
            var bg = MakePanel(name + "_BG", parent, anchor, pos, size, Palette.ButtonNeutral, ProceduralVisuals.GetRoundedSprite(5f, 1f));
            bgObj = bg.gameObject;
            var fillGo = new GameObject("Fill");
            var frt = fillGo.AddComponent<RectTransform>();
            frt.SetParent(bg, false);
            frt.anchorMin = Vector2.zero; frt.anchorMax = Vector2.one;
            frt.offsetMin = new Vector2(1f, 1f); frt.offsetMax = new Vector2(-1f, -1f);
            var img = fillGo.AddComponent<Image>();
            img.color = col; img.type = Image.Type.Filled; img.fillMethod = Image.FillMethod.Horizontal;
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

        private Button MakeButton(string name, Transform parent, Vector2 anchor, Vector2 pos, Vector2 size, string label, Color bg)
        {
            var rt = MakePanel(name, parent, anchor, pos, size, bg, _pill);
            var btn = rt.gameObject.AddComponent<Button>();
            var t = MakeText("Label", rt, label, 14, FontStyle.Bold, Palette.TextPrimary, _font);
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
