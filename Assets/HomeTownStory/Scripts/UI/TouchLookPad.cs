using UnityEngine;
using UnityEngine.EventSystems;
using HomeTownStory.Input;

namespace HomeTownStory.UI
{
    public class TouchLookPad : MonoBehaviour, IPointerDownHandler, IDragHandler, IPointerUpHandler
    {
        private int _activePointerId = -1;
        private Vector2 _lastPos;

        public void OnPointerDown(PointerEventData eventData)
        {
            if (_activePointerId != -1) return;
            _activePointerId = eventData.pointerId;
            _lastPos = eventData.position;
        }

        public void OnDrag(PointerEventData eventData)
        {
            if (eventData.pointerId != _activePointerId) return;
            Vector2 delta = eventData.position - _lastPos;
            _lastPos = eventData.position;
            if (InputManager.Instance != null)
                InputManager.Instance.AddTouchLook(delta);
        }

        public void OnPointerUp(PointerEventData eventData)
        {
            if (eventData.pointerId == _activePointerId) _activePointerId = -1;
        }

        private void OnDisable() => _activePointerId = -1;
    }
}
