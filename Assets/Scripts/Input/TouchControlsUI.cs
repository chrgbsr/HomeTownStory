using System.Collections.Generic;
using HomeTownStory.Character;
using HomeTownStory.Core;
using HomeTownStory.Systems;
using HomeTownStory.World;
using UnityEngine;
using UnityEngine.EventSystems;
using UnityEngine.UI;
#if ENABLE_INPUT_SYSTEM
using UnityEngine.InputSystem;
using UnityEngine.InputSystem.UI;
#endif

namespace HomeTownStory.InputSystemBridge
{
    /// <summary>
    /// Sleek, modern GTA/open-world mobile touch controls:
    /// - Translucent glass circular joystick & thumb buttons with press bounce
    /// - Dedicated Horn + Upright/Reset Vehicle buttons
    /// - Optional Tilt Steering toggle & draggable Layout editor saved offline
    /// </summary>
    public class TouchControlsUI : MonoBehaviour
    {
        public static Vector2 MoveInput { get; private set; }
        public static Vector2 LookDelta { get; private set; }
        public static float SteerInput { get; private set; }
        public static float ThrottleInput { get; private set; }
        public static bool IsSprinting { get; private set; }
        public static bool IsJumpingHeld { get; private set; }
        public static bool UseTiltSteering { get; private set; }

        private static bool _jumpQueued;
        private static bool _enterExitQueued;
        private static bool _camToggleQueued;

        public static bool ConsumeJumpPressed() { bool v = _jumpQueued; _jumpQueued = false; return v; }
        public static bool ConsumeEnterExitPressed() { bool v = _enterExitQueued; _enterExitQueued = false; return v; }
        public static bool ConsumeCameraTogglePressed() { bool v = _camToggleQueued; _camToggleQueued = false; return v; }

        public bool IsEditLayoutMode { get; private set; }

        private PlayerController _player;
        private GameObject _onFootPanel;
        private GameObject _vehiclePanel;
        private GameObject _enterExitBtn;
        private GameObject _doorBtn;
        private Text _doorLabel;
        private Text _gunLabel;
        private GameObject _reloadBtn;
        private GameObject _uprightBtn;
        private Text _enterExitLabel;
        private Text _tiltLabel;
        private Text _layoutLabel;
        private Vector2 _touchMove;
        private Vector2 _touchLookBuffer;
        private float _touchGas, _touchBrake, _touchLeft, _touchRight;
        private bool _wasInVehicle;
        private readonly Dictionary<string, RectTransform> _movableButtons = new Dictionary<string, RectTransform>();

        public void ResetAllTouchInputs()
        {
            _touchGas = 0f;
            _touchBrake = 0f;
            _touchLeft = 0f;
            _touchRight = 0f;
            _touchMove = Vector2.zero;
            _touchLookBuffer = Vector2.zero;
            IsSprinting = false;
            IsJumpingHeld = false;
            SteerInput = 0f;
            ThrottleInput = 0f;
        }

        private void OnDisable() => ResetAllTouchInputs();
        private void OnApplicationPause(bool paused) { if (paused) ResetAllTouchInputs(); }

        public static TouchControlsUI Create(PlayerController player)
        {
            EnsureEventSystem();
            var go = new GameObject("TouchControlsCanvas");
            var canvas = go.AddComponent<Canvas>();
            canvas.renderMode = RenderMode.ScreenSpaceOverlay;
            canvas.sortingOrder = 20;

            var scaler = go.AddComponent<CanvasScaler>();
            scaler.uiScaleMode = CanvasScaler.ScaleMode.ScaleWithScreenSize;
            scaler.referenceResolution = new Vector2(1280f, 720f);
            scaler.matchWidthOrHeight = 0.5f;
            go.AddComponent<GraphicRaycaster>();

            var ui = go.AddComponent<TouchControlsUI>();
            ui._player = player;
            UseTiltSteering = SaveManager.Data.useTiltSteering;
            ui.BuildUI(go.transform);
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

        public void SetPlayer(PlayerController player) => _player = player;

        public void ToggleLayoutEditMode()
        {
            AudioManager.Instance?.PlayClick();
            IsEditLayoutMode = !IsEditLayoutMode;
            if (_layoutLabel != null)
            {
                _layoutLabel.text = IsEditLayoutMode ? "DONE" : "LAYOUT";
                _layoutLabel.transform.parent.gameObject.SetActive(IsEditLayoutMode);
            }
            if (!IsEditLayoutMode)
                SaveManager.Save();
        }

        public void ToggleTiltSteering()
        {
            AudioManager.Instance?.PlayClick();
            UseTiltSteering = !UseTiltSteering;
            SaveManager.Data.useTiltSteering = UseTiltSteering;
            SaveManager.Save();
            if (_tiltLabel != null)
                _tiltLabel.text = UseTiltSteering ? "TILT ON" : "TILT OFF";
        }

        private void BuildUI(Transform root)
        {
            Sprite circleSolid = ProceduralVisuals.GetCircleSprite(false);
            Sprite circleRing = ProceduralVisuals.GetCircleSprite(true, 0.08f);
            Sprite pill = ProceduralVisuals.GetRoundedSprite(20f, 2.5f);
            Font font = Palette.GetUIFont();

            // Invisible right-half look drag zone
            var lookPad = CreateRect("LookPad", root, new Vector2(0.40f, 0f), new Vector2(1f, 1f), Vector2.zero, Vector2.zero);
            var lookImg = lookPad.gameObject.AddComponent<Image>();
            lookImg.color = new Color(0f, 0f, 0f, 0.004f);
            lookPad.gameObject.AddComponent<LookPadHandler>().OnDragDelta += d => _touchLookBuffer += d;

            // --- ON-FOOT PANEL ---
            _onFootPanel = CreateRect("OnFootPanel", root, Vector2.zero, Vector2.one, Vector2.zero, Vector2.zero).gameObject;

            var joyBase = CreateCircle("Joystick", _onFootPanel.transform, new Vector2(0f, 0f), new Vector2(148f, 140f), 178f, new Color(0.08f, 0.10f, 0.15f, 0.42f), circleSolid);
            CreateCircle("JoyRing", joyBase, new Vector2(0.5f, 0.5f), Vector2.zero, 178f, new Color(1f, 1f, 1f, 0.35f), circleRing);
            var joyKnob = CreateCircle("Knob", joyBase, new Vector2(0.5f, 0.5f), Vector2.zero, 72f, new Color(0.96f, 0.65f, 0.14f, 0.88f), circleSolid);
            var joyHandler = joyBase.gameObject.AddComponent<VirtualJoystickHandler>();
            joyHandler.knob = joyKnob;
            joyHandler.maxRadius = 60f;
            joyHandler.OnValueChanged += v => _touchMove = v;
            RegisterMovable("Joystick", joyBase);

            var jumpBtn = CreateGlassCircleBtn("Btn_Jump", _onFootPanel.transform, new Vector2(1f, 0f), new Vector2(-118f, 128f), 108f, "JUMP", new Color(0.16f, 0.72f, 0.42f, 0.78f), circleSolid, font);
            AddHoldEvents(jumpBtn.gameObject, () => { _jumpQueued = true; IsJumpingHeld = true; }, () => IsJumpingHeld = false, jumpBtn);
            RegisterMovable("Btn_Jump", jumpBtn);

            var sprintBtn = CreateGlassCircleBtn("Btn_Sprint", _onFootPanel.transform, new Vector2(1f, 0f), new Vector2(-240f, 96f), 88f, "RUN", new Color(0.96f, 0.65f, 0.14f, 0.78f), circleSolid, font);
            AddHoldEvents(sprintBtn.gameObject, () => IsSprinting = true, () => IsSprinting = false, sprintBtn);
            RegisterMovable("Btn_Sprint", sprintBtn);

            var attackBtn = CreateGlassCircleBtn("Btn_Attack", _onFootPanel.transform, new Vector2(1f, 0f), new Vector2(-128f, 240f), 92f, "HIT", new Color(0.84f, 0.24f, 0.20f, 0.84f), circleSolid, font, 18);
            attackBtn.GetComponent<Button>().onClick.AddListener(() => WeaponSystem.Instance?.TriggerAttack());
            RegisterMovable("Btn_Attack", attackBtn);

            var gunBtn = CreateGlassPillBtn("Btn_Weapon", _onFootPanel.transform, new Vector2(1f, 0f), new Vector2(-246f, 198f), new Vector2(126f, 46f), "PUNCH", new Color(0.14f, 0.18f, 0.26f, 0.82f), pill, font, 12);
            _gunLabel = gunBtn.GetComponentInChildren<Text>();
            gunBtn.GetComponent<Button>().onClick.AddListener(() => WeaponSystem.Instance?.CycleWeapon());
            RegisterMovable("Btn_Weapon", gunBtn);

            var relBtn = CreateGlassCircleBtn("Btn_Reload", _onFootPanel.transform, new Vector2(1f, 0f), new Vector2(-334f, 198f), 50f, "R", new Color(0.20f, 0.56f, 0.88f, 0.82f), circleSolid, font, 17);
            _reloadBtn = relBtn.gameObject;
            relBtn.GetComponent<Button>().onClick.AddListener(() => WeaponSystem.Instance?.ReloadCurrentWeapon());
            _reloadBtn.SetActive(false);

            // --- VEHICLE PANEL ---
            _vehiclePanel = CreateRect("VehiclePanel", root, Vector2.zero, Vector2.one, Vector2.zero, Vector2.zero).gameObject;

            var leftBtn = CreateGlassCircleBtn("Btn_Left", _vehiclePanel.transform, new Vector2(0f, 0f), new Vector2(106f, 120f), 114f, "◀", new Color(0.12f, 0.15f, 0.22f, 0.74f), circleSolid, font, 34);
            AddHoldEvents(leftBtn.gameObject, () => _touchLeft = 1f, () => _touchLeft = 0f, leftBtn);
            RegisterMovable("Btn_Left", leftBtn);

            var rightBtn = CreateGlassCircleBtn("Btn_Right", _vehiclePanel.transform, new Vector2(0f, 0f), new Vector2(238f, 120f), 114f, "▶", new Color(0.12f, 0.15f, 0.22f, 0.74f), circleSolid, font, 34);
            AddHoldEvents(rightBtn.gameObject, () => _touchRight = 1f, () => _touchRight = 0f, rightBtn);
            RegisterMovable("Btn_Right", rightBtn);

            var gasBtn = CreateGlassPillBtn("Btn_Gas", _vehiclePanel.transform, new Vector2(1f, 0f), new Vector2(-112f, 134f), new Vector2(114f, 146f), "GAS\n▲", new Color(0.15f, 0.72f, 0.42f, 0.80f), pill, font, 20);
            AddHoldEvents(gasBtn.gameObject, () => _touchGas = 1f, () => _touchGas = 0f, gasBtn);
            RegisterMovable("Btn_Gas", gasBtn);

            var brakeBtn = CreateGlassPillBtn("Btn_Brake", _vehiclePanel.transform, new Vector2(1f, 0f), new Vector2(-244f, 106f), new Vector2(104f, 96f), "BRAKE\n▼", new Color(0.80f, 0.22f, 0.19f, 0.80f), pill, font, 16);
            AddHoldEvents(brakeBtn.gameObject, () => _touchBrake = 1f, () => _touchBrake = 0f, brakeBtn);
            RegisterMovable("Btn_Brake", brakeBtn);

            var hornBtn = CreateGlassCircleBtn("Btn_Horn", _vehiclePanel.transform, new Vector2(1f, 0f), new Vector2(-356f, 98f), 74f, "HORN", new Color(0.96f, 0.65f, 0.14f, 0.76f), circleSolid, font, 14);
            hornBtn.GetComponent<Button>().onClick.AddListener(() =>
            {
                if (_player != null && _player.CurrentVehicle != null)
                    AudioManager.Instance?.PlayHornForKind(_player.CurrentVehicle.kind);
                else
                    AudioManager.Instance?.PlayHorn();
            });
            RegisterMovable("Btn_Horn", hornBtn);

            var tiltBtn = CreateGlassPillBtn("Btn_Tilt", _vehiclePanel.transform, new Vector2(0.5f, 0f), new Vector2(0f, 44f), new Vector2(138f, 42f), UseTiltSteering ? "TILT ON" : "TILT OFF", new Color(0.12f, 0.15f, 0.22f, 0.76f), pill, font, 14);
            _tiltLabel = tiltBtn.GetComponentInChildren<Text>();
            tiltBtn.GetComponent<Button>().onClick.AddListener(ToggleTiltSteering);
            _vehiclePanel.SetActive(false);

            // --- SHARED CONTEXT BUTTONS ---
            var camBtn = CreateGlassPillBtn("Btn_Cam", root, new Vector2(1f, 0f), new Vector2(-106f, 266f), new Vector2(96f, 52f), "1P / 3P", new Color(0.12f, 0.15f, 0.22f, 0.78f), pill, font, 15);
            camBtn.GetComponent<Button>().onClick.AddListener(() => { AudioManager.Instance?.PlayClick(); _camToggleQueued = true; });
            RegisterMovable("Btn_Cam", camBtn);

            var enterBtn = CreateGlassPillBtn("Btn_EnterExit", root, new Vector2(1f, 0f), new Vector2(-232f, 250f), new Vector2(128f, 60f), "DRIVE", new Color(0.96f, 0.65f, 0.14f, 0.88f), pill, font, 18);
            _enterExitBtn = enterBtn.gameObject;
            _enterExitLabel = enterBtn.GetComponentInChildren<Text>();
            enterBtn.GetComponent<Button>().onClick.AddListener(() => { AudioManager.Instance?.PlayClick(); _enterExitQueued = true; });
            RegisterMovable("Btn_EnterExit", enterBtn);
            _enterExitBtn.SetActive(false);

            var doorBtn = CreateGlassPillBtn("Btn_Door", root, new Vector2(0.5f, 0f), new Vector2(0f, 210f), new Vector2(180f, 54f), "ENTER", new Color(0.18f, 0.72f, 0.44f, 0.90f), pill, font, 17);
            _doorBtn = doorBtn.gameObject;
            _doorLabel = doorBtn.GetComponentInChildren<Text>();
            doorBtn.GetComponent<Button>().onClick.AddListener(() => InteriorManager.Instance?.ToggleEnterOrExit());
            _doorBtn.SetActive(false);

            var uprightBtn = CreateGlassPillBtn("Btn_Upright", root, new Vector2(0.5f, 0f), new Vector2(0f, 152f), new Vector2(170f, 48f), "FIX VEHICLE", new Color(0.20f, 0.56f, 0.88f, 0.88f), pill, font, 15);
            _uprightBtn = uprightBtn.gameObject;
            uprightBtn.GetComponent<Button>().onClick.AddListener(() =>
            {
                AudioManager.Instance?.PlayClick();
                if (_player != null && _player.NearbyVehicle != null) _player.NearbyVehicle.Upright();
            });
            _uprightBtn.SetActive(false);

            var layoutBtn = CreateGlassPillBtn("Btn_Layout", root, new Vector2(1f, 1f), new Vector2(-80f, -108f), new Vector2(102f, 36f), "LAYOUT", new Color(0.12f, 0.15f, 0.22f, 0.72f), pill, font, 13);
            _layoutLabel = layoutBtn.GetComponentInChildren<Text>();
            layoutBtn.GetComponent<Button>().onClick.AddListener(ToggleLayoutEditMode);
            layoutBtn.gameObject.SetActive(false); // Hidden from gameplay; toggled inside Settings menu!
        }

        private void RegisterMovable(string id, RectTransform rt)
        {
            _movableButtons[id] = rt;
            Vector2 saved = SaveManager.GetTouchOffset(id);
            var dragger = rt.gameObject.AddComponent<LayoutButtonDragger>();
            dragger.buttonId = id;
            dragger.owner = this;
            dragger.basePosition = rt.anchoredPosition;
            rt.anchoredPosition += saved;
        }

        private void Update()
        {
            bool inVehicle = _player != null && _player.IsInVehicle;
            // CRITICAL FIX: Reset stuck gas/steering buttons whenever entering/exiting vehicle or pausing!
            if (inVehicle != _wasInVehicle || Time.timeScale <= 0.01f)
            {
                _wasInVehicle = inVehicle;
                ResetAllTouchInputs();
            }
#if ENABLE_INPUT_SYSTEM
            var ts = Touchscreen.current;
            if (ts != null && !Application.isEditor)
            {
                bool anyTouch = false;
                foreach (var t in ts.touches)
                    if (t.press.isPressed) { anyTouch = true; break; }
                if (!anyTouch)
                {
                    _touchGas = 0f; _touchBrake = 0f; _touchLeft = 0f; _touchRight = 0f;
                    _touchMove = Vector2.zero; IsSprinting = false; IsJumpingHeld = false;
                }
            }
#endif
            if (_onFootPanel != null) _onFootPanel.SetActive(!inVehicle);
            if (_vehiclePanel != null) _vehiclePanel.SetActive(inVehicle);

            if (_enterExitBtn != null)
            {
                bool hasTraffic = !inVehicle && _player != null && _player.NearbyTraffic != null;
                bool show = inVehicle || hasTraffic || (_player != null && _player.NearbyVehicle != null);
                _enterExitBtn.SetActive(show);
                if (show && _enterExitLabel != null)
                {
                    if (inVehicle) _enterExitLabel.text = "EXIT";
                    else if (hasTraffic) _enterExitLabel.text = "STEAL";
                    else _enterExitLabel.text = _player.NearbyVehicle.hidesDriverInsideCabin ? "DRIVE" : "RIDE";
                }
            }

            if (_uprightBtn != null)
            {
                bool tumbled = _player != null && _player.NearbyVehicle != null && _player.NearbyVehicle.IsTumbled;
                _uprightBtn.SetActive(tumbled);
            }

            if (_doorBtn != null)
            {
                var im = InteriorManager.Instance;
                bool showDoor = im != null && im.NearbyDoor != null;
                _doorBtn.SetActive(showDoor);
                if (showDoor && _doorLabel != null)
                    _doorLabel.text = im.IsInsideInterior ? "EXIT" : $"ENTER {im.NearbyDoor.buildingName.ToUpperInvariant()}";
            }

            if (_gunLabel != null && WeaponSystem.Instance != null)
            {
                _gunLabel.text = WeaponSystem.Instance.GetWeaponLabel();
                if (_reloadBtn != null)
                    _reloadBtn.SetActive(!inVehicle && WeaponSystem.Instance.CurrentWeapon != WeaponKind.Fist && WeaponSystem.Instance.CurrentWeapon != WeaponKind.Grenade);
            }

            Vector2 move = _touchMove;
            Vector2 look = _touchLookBuffer;
            _touchLookBuffer = Vector2.zero;

            float steer = _touchRight - _touchLeft;
            if (UseTiltSteering && inVehicle)
                steer = Mathf.Clamp(ReadTiltX() * 2.2f, -1f, 1f);

            float throttle = _touchGas - _touchBrake;

#if ENABLE_INPUT_SYSTEM
            var kb = Keyboard.current;
            if (kb != null)
            {
                float kx = (kb.dKey.isPressed || kb.rightArrowKey.isPressed ? 1f : 0f) - (kb.aKey.isPressed || kb.leftArrowKey.isPressed ? 1f : 0f);
                float ky = (kb.wKey.isPressed || kb.upArrowKey.isPressed ? 1f : 0f) - (kb.sKey.isPressed || kb.downArrowKey.isPressed ? 1f : 0f);
                if (Mathf.Abs(kx) > 0.01f || Mathf.Abs(ky) > 0.01f)
                {
                    move = new Vector2(kx, ky).normalized;
                    if (!UseTiltSteering) steer = kx;
                    throttle = ky;
                }
                if (kb.leftShiftKey.isPressed) IsSprinting = true;
                else if (Application.isEditor && (Mouse.current == null || !Mouse.current.leftButton.isPressed))
                    IsSprinting = false;
                if (kb.spaceKey.wasPressedThisFrame) _jumpQueued = true;
                IsJumpingHeld = kb.spaceKey.isPressed || IsJumpingHeld;
                if (kb.eKey.wasPressedThisFrame) _enterExitQueued = true;
                if (kb.cKey.wasPressedThisFrame) _camToggleQueued = true;
                if (kb.rKey.wasPressedThisFrame && !inVehicle) WeaponSystem.Instance?.ReloadCurrentWeapon();
                if (kb.hKey.wasPressedThisFrame && inVehicle)
                    AudioManager.Instance?.PlayHornForKind(_player.CurrentVehicle.kind);
            }
            var mouse = Mouse.current;
            if (mouse != null && mouse.rightButton.isPressed)
                look += mouse.delta.ReadValue() * 0.6f;
#else
            float lx = Input.GetAxisRaw("Horizontal");
            float ly = Input.GetAxisRaw("Vertical");
            if (Mathf.Abs(lx) > 0.01f || Mathf.Abs(ly) > 0.01f)
            {
                move = new Vector2(lx, ly).normalized;
                if (!UseTiltSteering) steer = lx;
                throttle = ly;
            }
            if (Input.GetKeyDown(KeyCode.Space)) _jumpQueued = true;
            if (Input.GetKeyDown(KeyCode.E)) _enterExitQueued = true;
            if (Input.GetKeyDown(KeyCode.C)) _camToggleQueued = true;
            if (Input.GetKey(KeyCode.LeftShift)) IsSprinting = true;
            if (Input.GetMouseButton(1))
                look += new Vector2(Input.GetAxis("Mouse X"), Input.GetAxis("Mouse Y")) * 12f;
#endif

            MoveInput = Vector2.ClampMagnitude(move, 1f);
            LookDelta = look;
            SteerInput = Mathf.Clamp(steer, -1f, 1f);
            ThrottleInput = Mathf.Clamp(throttle, -1f, 1f);
        }

        private float ReadTiltX()
        {
#if ENABLE_INPUT_SYSTEM
            if (Accelerometer.current != null)
            {
                if (!Accelerometer.current.enabled) InputSystem.EnableDevice(Accelerometer.current);
                return Accelerometer.current.acceleration.ReadValue().x;
            }
            return 0f;
#else
            return Input.acceleration.x;
#endif
        }

        private RectTransform CreateRect(string name, Transform parent, Vector2 anchorMin, Vector2 anchorMax, Vector2 offsetMin, Vector2 offsetMax)
        {
            var go = new GameObject(name);
            var rt = go.AddComponent<RectTransform>();
            rt.SetParent(parent, false);
            rt.anchorMin = anchorMin; rt.anchorMax = anchorMax;
            rt.offsetMin = offsetMin; rt.offsetMax = offsetMax;
            return rt;
        }

        private RectTransform CreateCircle(string name, Transform parent, Vector2 anchor, Vector2 pos, float size, Color color, Sprite spr)
        {
            var go = new GameObject(name);
            var rt = go.AddComponent<RectTransform>();
            rt.SetParent(parent, false);
            rt.anchorMin = anchor; rt.anchorMax = anchor;
            rt.anchoredPosition = pos;
            rt.sizeDelta = new Vector2(size, size);
            var img = go.AddComponent<Image>();
            img.sprite = spr;
            img.color = color;
            return rt;
        }

        private RectTransform CreateGlassCircleBtn(string name, Transform parent, Vector2 anchor, Vector2 pos, float size, string label, Color bg, Sprite spr, Font font, int fontSize = 18)
        {
            var rt = CreateCircle(name, parent, anchor, pos, size, bg, spr);
            rt.gameObject.AddComponent<Button>();
            AddLabel(rt, label, font, fontSize);
            return rt;
        }

        private RectTransform CreateGlassPillBtn(string name, Transform parent, Vector2 anchor, Vector2 pos, Vector2 size, string label, Color bg, Sprite spr, Font font, int fontSize = 16)
        {
            var go = new GameObject(name);
            var rt = go.AddComponent<RectTransform>();
            rt.SetParent(parent, false);
            rt.anchorMin = anchor; rt.anchorMax = anchor;
            rt.anchoredPosition = pos;
            rt.sizeDelta = size;
            var img = go.AddComponent<Image>();
            img.sprite = spr;
            img.type = Image.Type.Sliced;
            img.color = bg;
            go.AddComponent<Button>();
            AddLabel(rt, label, font, fontSize);
            return rt;
        }

        private void AddLabel(RectTransform parent, string label, Font font, int fontSize)
        {
            var txtGo = new GameObject("Label");
            var trt = txtGo.AddComponent<RectTransform>();
            trt.SetParent(parent, false);
            trt.anchorMin = Vector2.zero; trt.anchorMax = Vector2.one;
            trt.offsetMin = Vector2.zero; trt.offsetMax = Vector2.zero;
            var txt = txtGo.AddComponent<Text>();
            txt.text = label;
            txt.alignment = TextAnchor.MiddleCenter;
            txt.color = Palette.TextPrimary;
            txt.fontSize = fontSize;
            txt.fontStyle = FontStyle.Bold;
            txt.font = font;
        }

        private void AddHoldEvents(GameObject go, System.Action onDown, System.Action onUp, RectTransform bounceTarget)
        {
            var trigger = go.AddComponent<EventTrigger>();
            var down = new EventTrigger.Entry { eventID = EventTriggerType.PointerDown };
            down.callback.AddListener(_ =>
            {
                if (IsEditLayoutMode) return;
                if (bounceTarget != null) bounceTarget.localScale = Vector3.one * 0.90f;
                onDown?.Invoke();
            });
            trigger.triggers.Add(down);

            var up = new EventTrigger.Entry { eventID = EventTriggerType.PointerUp };
            up.callback.AddListener(_ =>
            {
                if (bounceTarget != null) bounceTarget.localScale = Vector3.one;
                onUp?.Invoke();
            });
            trigger.triggers.Add(up);

            var exit = new EventTrigger.Entry { eventID = EventTriggerType.PointerExit };
            exit.callback.AddListener(_ =>
            {
                if (bounceTarget != null) bounceTarget.localScale = Vector3.one;
                onUp?.Invoke();
            });
            trigger.triggers.Add(exit);
        }
    }

    public class VirtualJoystickHandler : MonoBehaviour, IPointerDownHandler, IDragHandler, IPointerUpHandler
    {
        public RectTransform knob;
        public float maxRadius = 60f;
        public event System.Action<Vector2> OnValueChanged;

        private RectTransform _bg;
        private void Awake() => _bg = GetComponent<RectTransform>();
        public void OnPointerDown(PointerEventData eventData) => OnDrag(eventData);

        public void OnDrag(PointerEventData eventData)
        {
            if (RectTransformUtility.ScreenPointToLocalPointInRectangle(_bg, eventData.position, eventData.pressEventCamera, out Vector2 local))
            {
                Vector2 clamped = Vector2.ClampMagnitude(local, maxRadius);
                if (knob != null) knob.anchoredPosition = clamped;
                OnValueChanged?.Invoke(clamped / maxRadius);
            }
        }

        public void OnPointerUp(PointerEventData eventData)
        {
            if (knob != null) knob.anchoredPosition = Vector2.zero;
            OnValueChanged?.Invoke(Vector2.zero);
        }
    }

    public class LookPadHandler : MonoBehaviour, IDragHandler
    {
        public event System.Action<Vector2> OnDragDelta;
        public void OnDrag(PointerEventData eventData) => OnDragDelta?.Invoke(eventData.delta);
    }

    public class LayoutButtonDragger : MonoBehaviour, IDragHandler
    {
        public string buttonId;
        public TouchControlsUI owner;
        public Vector2 basePosition;

        private RectTransform _rt;
        private void Awake() => _rt = GetComponent<RectTransform>();

        public void OnDrag(PointerEventData eventData)
        {
            if (owner == null || !owner.IsEditLayoutMode) return;
            _rt.anchoredPosition += eventData.delta;
            SaveManager.SetTouchOffset(buttonId, _rt.anchoredPosition - basePosition);
        }
    }
}
