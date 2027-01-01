using System.Collections.Generic;
using HomeTownStory.Character;
using HomeTownStory.Core;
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
    /// Full landscape Android touch controls with:
    /// - Virtual joystick (left thumb)
    /// - Camera look drag pad (right side)
    /// - Context buttons: Jump, Sprint, 1P/3P Cam, Enter/Exit Vehicle
    /// - Driving controls: Gas, Brake, Left, Right + optional Tilt Steering toggle
    /// - Adjustable layout mode (drag buttons to customize positions, saved offline)
    /// - Full Keyboard/Mouse fallback inside the Unity Editor for quick testing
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
        private Text _enterExitLabel;
        private Text _tiltLabel;
        private Text _layoutLabel;
        private Vector2 _touchMove;
        private Vector2 _touchLookBuffer;
        private float _touchGas, _touchBrake, _touchLeft, _touchRight;
        private readonly Dictionary<string, RectTransform> _movableButtons = new Dictionary<string, RectTransform>();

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
            IsEditLayoutMode = !IsEditLayoutMode;
            if (_layoutLabel != null)
                _layoutLabel.text = IsEditLayoutMode ? "DONE" : "LAYOUT";
            if (!IsEditLayoutMode)
                SaveManager.Save();
        }

        public void ToggleTiltSteering()
        {
            UseTiltSteering = !UseTiltSteering;
            SaveManager.Data.useTiltSteering = UseTiltSteering;
            SaveManager.Save();
            if (_tiltLabel != null)
                _tiltLabel.text = UseTiltSteering ? "TILT: ON" : "TILT: OFF";
        }

        private void BuildUI(Transform root)
        {
            // Invisible right-half look drag zone behind buttons
            var lookPad = CreateRect("LookPad", root, new Vector2(0.45f, 0f), new Vector2(1f, 1f), Vector2.zero, Vector2.zero);
            var lookImg = lookPad.gameObject.AddComponent<Image>();
            lookImg.color = new Color(0f, 0f, 0f, 0.004f);
            var lookHandler = lookPad.gameObject.AddComponent<LookPadHandler>();
            lookHandler.OnDragDelta += d => _touchLookBuffer += d;

            // On-foot panel
            _onFootPanel = CreateRect("OnFootPanel", root, Vector2.zero, Vector2.one, Vector2.zero, Vector2.zero).gameObject;

            var joyBase = CreateCircleButton("Joystick", _onFootPanel.transform, new Vector2(0f, 0f), new Vector2(150f, 145f), 170f, Palette.PanelDark);
            var joyKnob = CreateCircleButton("Knob", joyBase.transform, new Vector2(0.5f, 0.5f), Vector2.zero, 72f, Palette.AccentMarigold);
            var joyHandler = joyBase.gameObject.AddComponent<VirtualJoystickHandler>();
            joyHandler.knob = joyKnob;
            joyHandler.maxRadius = 60f;
            joyHandler.OnValueChanged += v => _touchMove = v;
            RegisterMovable("Joystick", joyBase);

            var jumpBtn = CreateActionButton("Btn_Jump", _onFootPanel.transform, new Vector2(1f, 0f), new Vector2(-120f, 125f), new Vector2(110f, 110f), "JUMP", Palette.ButtonPositive);
            AddHoldEvents(jumpBtn.gameObject, () => { _jumpQueued = true; IsJumpingHeld = true; }, () => IsJumpingHeld = false);
            RegisterMovable("Btn_Jump", jumpBtn);

            var sprintBtn = CreateActionButton("Btn_Sprint", _onFootPanel.transform, new Vector2(1f, 0f), new Vector2(-245f, 100f), new Vector2(96f, 84f), "RUN", Palette.AccentMarigold);
            AddHoldEvents(sprintBtn.gameObject, () => IsSprinting = true, () => IsSprinting = false);
            RegisterMovable("Btn_Sprint", sprintBtn);

            // Vehicle panel
            _vehiclePanel = CreateRect("VehiclePanel", root, Vector2.zero, Vector2.one, Vector2.zero, Vector2.zero).gameObject;

            var leftBtn = CreateActionButton("Btn_Left", _vehiclePanel.transform, new Vector2(0f, 0f), new Vector2(105f, 115f), new Vector2(108f, 108f), "<", Palette.ButtonNeutral);
            AddHoldEvents(leftBtn.gameObject, () => _touchLeft = 1f, () => _touchLeft = 0f);
            RegisterMovable("Btn_Left", leftBtn);

            var rightBtn = CreateActionButton("Btn_Right", _vehiclePanel.transform, new Vector2(0f, 0f), new Vector2(230f, 115f), new Vector2(108f, 108f), ">", Palette.ButtonNeutral);
            AddHoldEvents(rightBtn.gameObject, () => _touchRight = 1f, () => _touchRight = 0f);
            RegisterMovable("Btn_Right", rightBtn);

            var gasBtn = CreateActionButton("Btn_Gas", _vehiclePanel.transform, new Vector2(1f, 0f), new Vector2(-115f, 125f), new Vector2(116f, 128f), "GAS", Palette.ButtonPositive);
            AddHoldEvents(gasBtn.gameObject, () => _touchGas = 1f, () => _touchGas = 0f);
            RegisterMovable("Btn_Gas", gasBtn);

            var brakeBtn = CreateActionButton("Btn_Brake", _vehiclePanel.transform, new Vector2(1f, 0f), new Vector2(-248f, 100f), new Vector2(104f, 92f), "BRAKE", Palette.ButtonDanger);
            AddHoldEvents(brakeBtn.gameObject, () => _touchBrake = 1f, () => _touchBrake = 0f);
            RegisterMovable("Btn_Brake", brakeBtn);

            var tiltBtn = CreateActionButton("Btn_Tilt", _vehiclePanel.transform, new Vector2(0.5f, 0f), new Vector2(0f, 52f), new Vector2(142f, 44f), UseTiltSteering ? "TILT: ON" : "TILT: OFF", Palette.PanelLight);
            _tiltLabel = tiltBtn.GetComponentInChildren<Text>();
            tiltBtn.GetComponent<Button>().onClick.AddListener(ToggleTiltSteering);
            _vehiclePanel.SetActive(false);

            // Shared context buttons
            var camBtn = CreateActionButton("Btn_Cam", root, new Vector2(1f, 0f), new Vector2(-105f, 255f), new Vector2(96f, 64f), "1P / 3P", Palette.PanelLight);
            camBtn.GetComponent<Button>().onClick.AddListener(() => _camToggleQueued = true);
            RegisterMovable("Btn_Cam", camBtn);

            var enterBtn = CreateActionButton("Btn_EnterExit", root, new Vector2(1f, 0f), new Vector2(-235f, 240f), new Vector2(138f, 68f), "DRIVE", Palette.AccentMarigold);
            _enterExitBtn = enterBtn.gameObject;
            _enterExitLabel = enterBtn.GetComponentInChildren<Text>();
            enterBtn.GetComponent<Button>().onClick.AddListener(() => _enterExitQueued = true);
            RegisterMovable("Btn_EnterExit", enterBtn);
            _enterExitBtn.SetActive(false);

            // Layout adjust toggle (top-right secondary utility)
            var layoutBtn = CreateActionButton("Btn_Layout", root, new Vector2(1f, 1f), new Vector2(-88f, -110f), new Vector2(108f, 42f), "LAYOUT", Palette.PanelLight);
            _layoutLabel = layoutBtn.GetComponentInChildren<Text>();
            layoutBtn.GetComponent<Button>().onClick.AddListener(ToggleLayoutEditMode);
        }

        private void RegisterMovable(string id, RectTransform rt)
        {
            _movableButtons[id] = rt;
            rt.anchoredPosition += SaveManager.GetTouchOffset(id);
            var dragger = rt.gameObject.AddComponent<LayoutButtonDragger>();
            dragger.buttonId = id;
            dragger.owner = this;
            dragger.basePosition = rt.anchoredPosition - SaveManager.GetTouchOffset(id);
        }

        private void Update()
        {
            bool inVehicle = _player != null && _player.IsInVehicle;
            if (_onFootPanel != null) _onFootPanel.SetActive(!inVehicle);
            if (_vehiclePanel != null) _vehiclePanel.SetActive(inVehicle);

            if (_enterExitBtn != null)
            {
                bool show = inVehicle || (_player != null && _player.NearbyVehicle != null);
                _enterExitBtn.SetActive(show);
                if (show && _enterExitLabel != null)
                    _enterExitLabel.text = inVehicle ? "EXIT" : (_player.NearbyVehicle != null ? "RIDE" : "DRIVE");
            }

            // Aggregate touch + Editor keyboard/mouse fallback
            Vector2 move = _touchMove;
            Vector2 look = _touchLookBuffer;
            _touchLookBuffer = Vector2.zero;

            float steer = _touchRight - _touchLeft;
            if (UseTiltSteering && inVehicle)
                steer = Mathf.Clamp(ReadTiltX() * 2.1f, -1f, 1f);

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
            rt.anchorMin = anchorMin;
            rt.anchorMax = anchorMax;
            rt.offsetMin = offsetMin;
            rt.offsetMax = offsetMax;
            return rt;
        }

        private RectTransform CreateCircleButton(string name, Transform parent, Vector2 anchor, Vector2 pos, float size, Color color)
        {
            var go = new GameObject(name);
            var rt = go.AddComponent<RectTransform>();
            rt.SetParent(parent, false);
            rt.anchorMin = anchor;
            rt.anchorMax = anchor;
            rt.anchoredPosition = pos;
            rt.sizeDelta = new Vector2(size, size);
            var img = go.AddComponent<Image>();
            img.color = color;
            return rt;
        }

        private RectTransform CreateActionButton(string name, Transform parent, Vector2 anchor, Vector2 pos, Vector2 size, string label, Color bg)
        {
            var go = new GameObject(name);
            var rt = go.AddComponent<RectTransform>();
            rt.SetParent(parent, false);
            rt.anchorMin = anchor;
            rt.anchorMax = anchor;
            rt.anchoredPosition = pos;
            rt.sizeDelta = size;

            var img = go.AddComponent<Image>();
            img.color = bg;
            go.AddComponent<Button>();

            var txtGo = new GameObject("Label");
            var trt = txtGo.AddComponent<RectTransform>();
            trt.SetParent(rt, false);
            trt.anchorMin = Vector2.zero;
            trt.anchorMax = Vector2.one;
            trt.offsetMin = Vector2.zero;
            trt.offsetMax = Vector2.zero;

            var txt = txtGo.AddComponent<Text>();
            txt.text = label;
            txt.alignment = TextAnchor.MiddleCenter;
            txt.color = Palette.TextPrimary;
            txt.fontSize = 20;
            txt.fontStyle = FontStyle.Bold;
            txt.font = Resources.GetBuiltinResource<Font>("LegacyRuntime.ttf");
            if (txt.font == null) txt.font = Resources.GetBuiltinResource<Font>("Arial.ttf");
            return rt;
        }

        private void AddHoldEvents(GameObject go, System.Action onDown, System.Action onUp)
        {
            var trigger = go.AddComponent<EventTrigger>();
            var down = new EventTrigger.Entry { eventID = EventTriggerType.PointerDown };
            down.callback.AddListener(_ => { if (!IsEditLayoutMode) onDown?.Invoke(); });
            trigger.triggers.Add(down);

            var up = new EventTrigger.Entry { eventID = EventTriggerType.PointerUp };
            up.callback.AddListener(_ => onUp?.Invoke());
            trigger.triggers.Add(up);

            var exit = new EventTrigger.Entry { eventID = EventTriggerType.PointerExit };
            exit.callback.AddListener(_ => onUp?.Invoke());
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
