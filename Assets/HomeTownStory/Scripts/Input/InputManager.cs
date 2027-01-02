using UnityEngine;
using UnityEngine.InputSystem;

namespace HomeTownStory.Input
{
    /// <summary>
    /// Unified Input Manager combining Unity's New Input System (keyboard/gamepad)
    /// with touch HUD inputs. Auto-resets held inputs on pause or focus loss.
    /// </summary>
    public class InputManager : MonoBehaviour
    {
        public static InputManager Instance { get; private set; }

        public Vector2 MoveInput { get; private set; }
        public Vector2 LookDelta { get; private set; }
        public bool SprintHeld { get; private set; }
        public bool CrouchHeld { get; private set; }
        public bool AimHeld { get; private set; }
        public bool DiveHeld { get; private set; }

        public bool JumpPressedThisFrame { get; private set; }
        public bool InteractPressedThisFrame { get; private set; }
        public bool CameraTogglePressedThisFrame { get; private set; }
        public bool PausePressedThisFrame { get; private set; }
        public bool FireHeld { get; private set; }
        public bool FirePressedThisFrame { get; private set; }
        public bool ReloadPressedThisFrame { get; private set; }
        public bool NextWeaponPressedThisFrame { get; private set; }

        private Vector2 _touchMove;
        private Vector2 _touchLookBuffer;
        private bool _touchSprint;
        private bool _touchAim;
        private bool _touchCrouch;
        private bool _touchFire;
        private bool _queuedJump;
        private bool _queuedInteract;
        private bool _queuedCamToggle;
        private bool _queuedPause;
        private bool _queuedFireTap;
        private bool _queuedReload;
        private bool _queuedNextWeapon;

        private void Awake()
        {
            if (Instance != null && Instance != this)
            {
                Destroy(gameObject);
                return;
            }
            Instance = this;
        }

        private void Update()
        {
            Vector2 kbMove = Vector2.zero;
            Vector2 kbLook = Vector2.zero;
            bool kbSprint = false;
            bool kbCrouch = false;
            bool kbAim = false;

            var kb = Keyboard.current;
            if (kb != null)
            {
                if (kb.wKey.isPressed || kb.upArrowKey.isPressed) kbMove.y += 1f;
                if (kb.sKey.isPressed || kb.downArrowKey.isPressed) kbMove.y -= 1f;
                if (kb.dKey.isPressed || kb.rightArrowKey.isPressed) kbMove.x += 1f;
                if (kb.aKey.isPressed || kb.leftArrowKey.isPressed) kbMove.x -= 1f;
                kbSprint = kb.leftShiftKey.isPressed;
                kbCrouch = kb.cKey.isPressed || kb.leftCtrlKey.isPressed;
                if (kb.spaceKey.wasPressedThisFrame) _queuedJump = true;
                if (kb.eKey.wasPressedThisFrame || kb.tKey.wasPressedThisFrame) _queuedInteract = true;
                if (kb.vKey.wasPressedThisFrame) _queuedCamToggle = true;
                if (kb.escapeKey.wasPressedThisFrame) _queuedPause = true;
                if (kb.rKey.wasPressedThisFrame) _queuedReload = true;
                if (kb.qKey.wasPressedThisFrame || kb.tabKey.wasPressedThisFrame) _queuedNextWeapon = true;
            }

            var mouse = Mouse.current;
            bool mouseFire = false;
            if (mouse != null)
            {
                if (mouse.rightButton.isPressed) kbAim = true;
                if (mouse.leftButton.isPressed && Cursor.lockState == CursorLockMode.Locked)
                {
                    mouseFire = true;
                    if (mouse.leftButton.wasPressedThisFrame) _queuedFireTap = true;
                }
            }

            var pad = Gamepad.current;
            if (pad != null)
            {
                Vector2 ls = pad.leftStick.ReadValue();
                if (ls.sqrMagnitude > 0.02f) kbMove = ls;
                Vector2 rs = pad.rightStick.ReadValue();
                if (rs.sqrMagnitude > 0.02f) kbLook += rs * 10f;
                if (pad.leftStickButton.isPressed) kbSprint = true;
                if (pad.leftTrigger.isPressed) kbAim = true;
                if (pad.buttonSouth.wasPressedThisFrame) _queuedJump = true;
                if (pad.buttonWest.wasPressedThisFrame) _queuedInteract = true;
                if (pad.selectButton.wasPressedThisFrame) _queuedCamToggle = true;
                if (pad.startButton.wasPressedThisFrame) _queuedPause = true;
            }

            Vector2 combinedMove = _touchMove.sqrMagnitude > 0.002f ? _touchMove : kbMove;
            MoveInput = Vector2.ClampMagnitude(combinedMove, 1f);
            LookDelta = _touchLookBuffer + kbLook;
            _touchLookBuffer = Vector2.zero;

            SprintHeld = _touchSprint || kbSprint;
            CrouchHeld = _touchCrouch || kbCrouch;
            AimHeld = _touchAim || kbAim;
            DiveHeld = kbCrouch || _touchCrouch;

            JumpPressedThisFrame = _queuedJump;
            InteractPressedThisFrame = _queuedInteract;
            CameraTogglePressedThisFrame = _queuedCamToggle;
            PausePressedThisFrame = _queuedPause;
            FireHeld = _touchFire || mouseFire;
            FirePressedThisFrame = _queuedFireTap;
            ReloadPressedThisFrame = _queuedReload;
            NextWeaponPressedThisFrame = _queuedNextWeapon;

            _queuedJump = false;
            _queuedInteract = false;
            _queuedCamToggle = false;
            _queuedPause = false;
            _queuedFireTap = false;
            _queuedReload = false;
            _queuedNextWeapon = false;
        }

        public void SetTouchMove(Vector2 value) => _touchMove = Vector2.ClampMagnitude(value, 1f);
        public void AddTouchLook(Vector2 delta) => _touchLookBuffer += delta;
        public void SetTouchSprint(bool held) => _touchSprint = held;
        public void SetTouchAim(bool held) => _touchAim = held;
        public void SetTouchCrouch(bool held) => _touchCrouch = held;
        public void SetTouchFire(bool held)
        {
            if (held && !_touchFire) _queuedFireTap = true;
            _touchFire = held;
        }
        public void QueueJump() => _queuedJump = true;
        public void QueueInteract() => _queuedInteract = true;
        public void QueueCameraToggle() => _queuedCamToggle = true;
        public void QueuePause() => _queuedPause = true;
        public void QueueReload() => _queuedReload = true;
        public void QueueNextWeapon() => _queuedNextWeapon = true;

        public void ResetAllInputs()
        {
            _touchMove = Vector2.zero;
            _touchLookBuffer = Vector2.zero;
            _touchSprint = false;
            _touchAim = false;
            _touchCrouch = false;
            _touchFire = false;
            _queuedJump = false;
            _queuedInteract = false;
            _queuedCamToggle = false;
            _queuedPause = false;
            _queuedFireTap = false;
            _queuedReload = false;
            _queuedNextWeapon = false;
            MoveInput = Vector2.zero;
            LookDelta = Vector2.zero;
            SprintHeld = false;
            CrouchHeld = false;
            AimHeld = false;
            DiveHeld = false;
            FireHeld = false;
            FirePressedThisFrame = false;
        }

        private void OnApplicationPause(bool pause) { if (pause) ResetAllInputs(); }
        private void OnApplicationFocus(bool focus) { if (!focus) ResetAllInputs(); }
        private void OnDestroy() { if (Instance == this) Instance = null; }
    }
}
