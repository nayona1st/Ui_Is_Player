using PSW._01.Code.CoreSystem;
using UnityEngine;
using UnityEngine.EventSystems;
using UnityEngine.InputSystem;
using UnityEngine.InputSystem.UI;
using UnityEngine.Rendering;
using UnityEngine.UI;

namespace PSW._01.Code.StageSelect
{
    // Read the current frame's UI hit after the EventSystem updates the pointer.
    [DefaultExecutionOrder(100)]
    public class StageSelectCameraDrag : MonoBehaviour
    {
        [SerializeField] private Camera sceneCamera;
        [SerializeField] private RectTransform mapRect;
        [SerializeField, Min(0.01f)] private float accelerationTime = 0.045f;
        [SerializeField, Min(0.01f)] private float decelerationTime = 0.2f;
        [SerializeField, Min(0.1f)] private float maxSpeed = 12f;

        private static Vector2? _lastViewPosition;

        private Vector2 _previousScreenPos;
        private Vector2 _remainingDrag;
        private Vector2 _velocity;
        private bool _isDragging;

        [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.SubsystemRegistration)]
        private static void ResetSavedView() => _lastViewPosition = null;

        private void Awake()
        {
            if (!_lastViewPosition.HasValue) return;

            Vector2 saved = _lastViewPosition.Value;
            SetTargetPosition(new Vector3(saved.x, saved.y, transform.position.z));
        }

        private void OnEnable() => RenderPipelineManager.endCameraRendering += RememberView;

        private void RememberView(ScriptableRenderContext context, Camera camera)
        {
            // Cinemachine damping can leave the visible camera behind the drag target.
            if (camera == sceneCamera) _lastViewPosition = camera.transform.position;
        }

        private void Update() => SetTargetPosition(transform.position + (Vector3)GetPanOffset(Time.unscaledDeltaTime));

        private void SetTargetPosition(Vector3 position)
        {
            Vector3 min = mapRect.TransformPoint(mapRect.rect.min);
            Vector3 max = mapRect.TransformPoint(mapRect.rect.max);
            float halfHeight = sceneCamera.orthographicSize;
            float x = ClampAxis(position.x, min.x, max.x, halfHeight * sceneCamera.aspect);
            float y = ClampAxis(position.y, min.y, max.y, halfHeight);
            if (x != position.x)
            {
                _remainingDrag.x = 0f;
                _velocity.x = 0f;
            }
            if (y != position.y)
            {
                _remainingDrag.y = 0f;
                _velocity.y = 0f;
            }
            transform.position = new Vector3(x, y, position.z);
        }

        private Vector2 GetPanOffset(float deltaTime)
        {
            var mouse = Mouse.current;
            if (mouse == null)
            {
                StopMovement();
                return Vector2.zero;
            }
            if (deltaTime <= 0f) return Vector2.zero;

            var button = mouse.leftButton;
            if (button.wasPressedThisFrame)
            {
                StopMovement();
                _isDragging = button.isPressed && CanStartDrag(mouse.deviceId);
                _previousScreenPos = MouseClass.GetScreenPos();
            }

            if (_isDragging)
            {
                Vector2 screenPos = MouseClass.GetScreenPos();
                bool movedOnRelease = button.wasReleasedThisFrame && screenPos != _previousScreenPos;
                _isDragging = button.isPressed;
                if (_isDragging || movedOnRelease)
                {
                    Vector2 previous = sceneCamera.ScreenToWorldPoint(_previousScreenPos);
                    Vector2 current = sceneCamera.ScreenToWorldPoint(screenPos);
                    _previousScreenPos = screenPos;

                    // Carry unconsumed drag distance across frames between mouse samples.
                    _remainingDrag += previous - current;
                    _remainingDrag = Vector2.ClampMagnitude(_remainingDrag, maxSpeed * accelerationTime);
                    Vector2 step = Vector2.SmoothDamp(Vector2.zero, _remainingDrag, ref _velocity,
                        accelerationTime, maxSpeed, deltaTime);
                    _remainingDrag -= step;
                    return step;
                }
            }

            if (_velocity.sqrMagnitude < 0.02f * 0.02f)
            {
                _velocity = Vector2.zero;
                return Vector2.zero;
            }

            Vector2 previousVelocity = _velocity;
            _velocity *= Mathf.Exp(-deltaTime / decelerationTime);
            return (previousVelocity - _velocity) * decelerationTime;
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

        private void StopMovement()
        {
            _isDragging = false;
            _remainingDrag = Vector2.zero;
            _velocity = Vector2.zero;
        }

        private void OnDisable()
        {
            RenderPipelineManager.endCameraRendering -= RememberView;
            StopMovement();
        }

        private void OnApplicationFocus(bool hasFocus)
        {
            if (!hasFocus) StopMovement();
        }
    }
}
