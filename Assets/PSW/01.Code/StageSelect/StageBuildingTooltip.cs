using TMPro;
using UnityEngine;
using UnityEngine.InputSystem;

namespace PSW._01.Code.StageSelect
{
    // Dismiss the previous selection on press before the EventSystem opens a new one on release.
    [RequireComponent(typeof(CanvasGroup))]
    [DefaultExecutionOrder(-100)]
    public class StageBuildingTooltip : MonoBehaviour
    {
        [SerializeField] private TMP_Text stageName;
        [SerializeField] private TMP_Text stageDescription;

        private CanvasGroup _group;

        private void Awake() => _group = GetComponent<CanvasGroup>();

        private void OnEnable() => _group.alpha = 1f;

        private void Update()
        {
            var mouse = Mouse.current;
            if (mouse == null) return;

            var button = mouse.leftButton;
            if (button.wasPressedThisFrame && !RectTransformUtility.RectangleContainsScreenPoint(
                    (RectTransform)transform, mouse.position.ReadValue()))
            {
                gameObject.SetActive(false);
                return;
            }

            // A button pressed inside the panel still needs to receive its release.
            float alpha = button.isPressed ? 0f : 1f;
            if (_group.alpha != alpha) _group.alpha = alpha;
        }

        public void Show(int number, string description, Vector2 screenPos)
        {
            stageName.SetText("Stage {0}", number);
            stageDescription.text = description;
            PositionPanel(screenPos);
            gameObject.SetActive(true);
        }

        private void PositionPanel(Vector2 screenPos)
        {
            var panel = (RectTransform)transform;
            var overlay = (RectTransform)panel.parent;
            RectTransformUtility.ScreenPointToLocalPointInRectangle(overlay, screenPos, null, out Vector2 point);

            Rect bounds = overlay.rect;
            Vector2 half = panel.rect.size * 0.5f;
            float side = point.x + panel.rect.width <= bounds.xMax ? 1f : -1f;
            float x = Mathf.Clamp(point.x + side * (half.x + 1f), bounds.xMin + half.x, bounds.xMax - half.x);
            float y = Mathf.Clamp(point.y, bounds.yMin + half.y, bounds.yMax - half.y);
            panel.localPosition = new Vector3(x, y, 0f);
        }
    }
}
