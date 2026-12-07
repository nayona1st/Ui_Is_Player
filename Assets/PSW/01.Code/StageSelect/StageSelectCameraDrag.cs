using PSW._01.Code.CoreSystem;
using UnityEngine;
using UnityEngine.EventSystems;
using UnityEngine.InputSystem;
using UnityEngine.InputSystem.UI;
using UnityEngine.UI;

namespace PSW._01.Code.StageSelect
{
    // Read the current frame's UI hit after the EventSystem updates the pointer.
    [DefaultExecutionOrder(100)]
    public class StageSelectCameraDrag : MonoBehaviour
    {
        [SerializeField] private Camera sceneCamera;
        [SerializeField] private RectTransform mapRect;

        private Vector2 _previousScreenPos;
        private bool _isDragging;

        private void Update()
        {
            Vector3 position = transform.position;
            var mouse = Mouse.current;
            if (mouse != null && mouse.leftButton.isPressed)
            {
                Vector2 screenPos = MouseClass.GetScreenPos();
                if (mouse.leftButton.wasPressedThisFrame)
                {
                    _isDragging = CanStartDrag(mouse.deviceId);
                    _previousScreenPos = screenPos;
                }

                if (_isDragging)
                {
                    Vector3 previous = sceneCamera.ScreenToWorldPoint(_previousScreenPos);
                    Vector3 current = sceneCamera.ScreenToWorldPoint(screenPos);
                    position += previous - current;
                    _previousScreenPos = screenPos;
                }
            }
            else
            {
                _isDragging = false;
            }

            Vector3 min = mapRect.TransformPoint(mapRect.rect.min);
            Vector3 max = mapRect.TransformPoint(mapRect.rect.max);
            float halfHeight = sceneCamera.orthographicSize;
            position.x = ClampAxis(position.x, min.x, max.x, halfHeight * sceneCamera.aspect);
            position.y = ClampAxis(position.y, min.y, max.y, halfHeight);
            transform.position = position;
        }

        private bool CanStartDrag(int deviceId)
        {
            var events = EventSystem.current;
            if (events == null || !(events.currentInputModule is InputSystemUIInputModule input)) return true;

            var hit = input.GetLastRaycastResult(deviceId).gameObject;
            return hit == null || (hit.transform.IsChildOf(mapRect) && hit.GetComponentInParent<Selectable>() == null);
        }

        private static float ClampAxis(float value, float min, float max, float halfView)
        {
            if (max - min <= 2f * halfView) return (min + max) * 0.5f;
            return Mathf.Clamp(value, min + halfView, max - halfView);
        }

        private void OnDisable() => _isDragging = false;

        private void OnApplicationFocus(bool hasFocus)
        {
            if (!hasFocus) _isDragging = false;
        }
    }
}
