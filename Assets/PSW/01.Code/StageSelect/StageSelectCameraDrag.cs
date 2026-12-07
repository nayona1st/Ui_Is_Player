using PSW._01.Code.CoreSystem;
using UnityEngine;
using UnityEngine.EventSystems;
using UnityEngine.InputSystem;
using UnityEngine.InputSystem.Controls;
using UnityEngine.InputSystem.UI;
using UnityEngine.Rendering;
using UnityEngine.UI;

namespace PSW._01.Code.StageSelect
{
    // EventSystem이 이번 프레임의 UI 레이캐스트를 끝낸 뒤에 읽어야 하므로 늦게 실행한다.
    [DefaultExecutionOrder(100)]
    public class StageSelectCameraDrag : MonoBehaviour
    {
        // 이 속도보다 느려지면 관성을 멈춘다.
        private const float StopSpeed = 0.02f;

        [SerializeField] private Camera sceneCamera;
        [SerializeField] private RectTransform mapRect;
        [SerializeField, Min(0.01f)] private float accelerationTime = 0.045f;
        [SerializeField, Min(0.01f)] private float decelerationTime = 0.2f;
        [SerializeField, Min(0.1f)] private float maxSpeed = 12f;

        // 씬을 다시 열었을 때 이전에 보던 위치로 돌아가기 위해 저장한다.
        private static Vector2? _lastViewPosition;

        private Vector2 _previousScreenPos;
        private Vector2 _remainingDrag;
        private Vector2 _velocity;
        private bool _isDragging;

        [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.SubsystemRegistration)]
        private static void ResetSavedView()
        {
            _lastViewPosition = null;
        }

        private void Awake()
        {
            if (!_lastViewPosition.HasValue) return;

            Vector2 saved = _lastViewPosition.Value;
            SetTargetPosition(new Vector3(saved.x, saved.y, transform.position.z));
        }

        private void OnEnable()
        {
            RenderPipelineManager.endCameraRendering += HandleEndCameraRendering;
        }

        private void OnDisable()
        {
            RenderPipelineManager.endCameraRendering -= HandleEndCameraRendering;
            StopMovement();
        }

        private void Update()
        {
            Vector2 offset = GetPanOffset(Time.unscaledDeltaTime);
            SetTargetPosition(transform.position + (Vector3)offset);
        }

        private void OnApplicationFocus(bool hasFocus)
        {
            if (!hasFocus)
                StopMovement();
        }

        private void HandleEndCameraRendering(ScriptableRenderContext context, Camera camera)
        {
            // 시네머신 댐핑 때문에 실제 화면은 드래그 목표보다 늦을 수 있어서, 실제 카메라 위치를 저장한다.
            if (camera == sceneCamera)
                _lastViewPosition = camera.transform.position;
        }

        // 카메라가 맵 밖을 보지 않도록 위치를 제한한다.
        private void SetTargetPosition(Vector3 position)
        {
            Vector3 min = mapRect.TransformPoint(mapRect.rect.min);
            Vector3 max = mapRect.TransformPoint(mapRect.rect.max);
            float halfHeight = sceneCamera.orthographicSize;
            float x = ClampAxis(position.x, min.x, max.x, halfHeight * sceneCamera.aspect);
            float y = ClampAxis(position.y, min.y, max.y, halfHeight);

            // 맵 끝에 닿은 축은 남은 드래그와 관성을 없앤다.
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
            Mouse mouse = Mouse.current;
            if (mouse == null)
            {
                StopMovement();
                return Vector2.zero;
            }

            if (deltaTime <= 0f) return Vector2.zero;

            ButtonControl button = mouse.leftButton;
            if (button.wasPressedThisFrame)
            {
                StopMovement();
                _isDragging = button.isPressed && CanStartDrag(mouse.deviceId);
                _previousScreenPos = MouseClass.GetScreenPos();
            }

            if (_isDragging && TryGetDragOffset(button, deltaTime, out Vector2 dragOffset))
                return dragOffset;

            return GetInertiaOffset(deltaTime);
        }

        private bool TryGetDragOffset(ButtonControl button, float deltaTime, out Vector2 offset)
        {
            offset = Vector2.zero;

            Vector2 screenPos = MouseClass.GetScreenPos();
            bool movedOnRelease = button.wasReleasedThisFrame && screenPos != _previousScreenPos;
            _isDragging = button.isPressed;
            if (!_isDragging && !movedOnRelease) return false;

            Vector2 previous = sceneCamera.ScreenToWorldPoint(_previousScreenPos);
            Vector2 current = sceneCamera.ScreenToWorldPoint(screenPos);
            _previousScreenPos = screenPos;

            // 마우스 입력 사이에 다 못 움직인 거리는 다음 프레임으로 넘긴다.
            _remainingDrag += previous - current;
            _remainingDrag = Vector2.ClampMagnitude(_remainingDrag, maxSpeed * accelerationTime);

            offset = Vector2.SmoothDamp(Vector2.zero, _remainingDrag, ref _velocity,
                accelerationTime, maxSpeed, deltaTime);
            _remainingDrag -= offset;
            return true;
        }

        // 손을 뗀 뒤에는 속도를 점점 줄이면서 미끄러지듯 움직인다.
        private Vector2 GetInertiaOffset(float deltaTime)
        {
            if (_velocity.sqrMagnitude < StopSpeed * StopSpeed)
            {
                _velocity = Vector2.zero;
                return Vector2.zero;
            }

            Vector2 previousVelocity = _velocity;
            _velocity *= Mathf.Exp(-deltaTime / decelerationTime);
            return (previousVelocity - _velocity) * decelerationTime;
        }

        // 맵 위(버튼 등이 아닌 곳)를 눌렀을 때만 드래그를 시작한다.
        private bool CanStartDrag(int deviceId)
        {
            EventSystem events = EventSystem.current;
            if (events == null || !(events.currentInputModule is InputSystemUIInputModule input)) return true;

            GameObject hit = input.GetLastRaycastResult(deviceId).gameObject;
            if (hit == null) return true;

            return hit.transform.IsChildOf(mapRect) && hit.GetComponentInParent<Selectable>() == null;
        }

        private static float ClampAxis(float value, float min, float max, float halfView)
        {
            // 맵이 화면보다 작으면 가운데에 고정한다.
            if (max - min <= 2f * halfView) return (min + max) * 0.5f;

            return Mathf.Clamp(value, min + halfView, max - halfView);
        }

        private void StopMovement()
        {
            _isDragging = false;
            _remainingDrag = Vector2.zero;
            _velocity = Vector2.zero;
        }
    }
}
