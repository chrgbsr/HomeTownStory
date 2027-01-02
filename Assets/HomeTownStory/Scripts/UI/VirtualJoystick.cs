using UnityEngine;
using UnityEngine.EventSystems;
using HomeTownStory.Input;

namespace HomeTownStory.UI
{
    public class VirtualJoystick : MonoBehaviour, IPointerDownHandler, IDragHandler, IPointerUpHandler
    {
        [SerializeField] private RectTransform background;
        [SerializeField] private RectTransform handle;
        [SerializeField] private float handleRange = 54f;

        private int _activePointerId = -1;

        public void Setup(RectTransform bg, RectTransform knob, float range = 54f)
        {
            background = bg;
            handle = knob;
            handleRange = range;
        }

        public void OnPointerDown(PointerEventData eventData)
        {
            if (_activePointerId != -1) return;
            _activePointerId = eventData.pointerId;
            OnDrag(eventData);
        }

        public void OnDrag(PointerEventData eventData)
        {
            if (eventData.pointerId != _activePointerId || background == null || handle == null) return;
            RectTransformUtility.ScreenPointToLocalPointInRectangle(background, eventData.position, eventData.pressEventCamera, out Vector2 localPt);
            Vector2 clamped = Vector2.ClampMagnitude(localPt, handleRange);
            handle.anchoredPosition = clamped;
            if (InputManager.Instance != null)
                InputManager.Instance.SetTouchMove(clamped / handleRange);
        }

        public void OnPointerUp(PointerEventData eventData)
        {
            if (eventData.pointerId != _activePointerId) return;
            ResetStick();
        }

        private void OnDisable() => ResetStick();

        private void ResetStick()
        {
            _activePointerId = -1;
            if (handle != null) handle.anchoredPosition = Vector2.zero;
            if (InputManager.Instance != null) InputManager.Instance.SetTouchMove(Vector2.zero);
        }
    }
}
