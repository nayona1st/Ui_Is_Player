using TMPro;
using UnityEngine;
using UnityEngine.EventSystems;

namespace PSW._01.Code.StageSelect
{
    public class StageBuildingTooltip : MonoBehaviour, IPointerExitHandler
    {
        [SerializeField] private TMP_Text stageName;
        [SerializeField] private TMP_Text stageDescription;

        private StageBuildingHover _owner;

        public void Show(StageBuildingHover building, int number, string description, Vector2 screenPos)
        {
            if (_owner == building) return;

            _owner = building;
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

        public void OnPointerExit(PointerEventData eventData) => HideIfPointerLeft(eventData);

        public void HideIfPointerLeft(PointerEventData eventData)
        {
            if (_owner == null) return;

            var hit = eventData.pointerCurrentRaycast.gameObject;
            if (hit != null && (hit.transform.IsChildOf(transform) || hit.transform.IsChildOf(_owner.transform)))
                return;

            gameObject.SetActive(false);
        }

        private void OnDisable() => _owner = null;
    }
}
