using UnityEngine;
using UnityEngine.EventSystems;
using UnityEngine.UI;

namespace PSW._01.Code.StageSelect
{
    [RequireComponent(typeof(Image))]
    public class StageBuildingClick : MonoBehaviour, IPointerClickHandler, IDragHandler
    {
        [SerializeField] private StageBuildingTooltip tooltip;
        [SerializeField, Min(1)] private int stageNumber = 1;
        [SerializeField] private StageInfoSO stageInfo;

        private void Awake() => GetComponent<Image>().alphaHitTestMinimumThreshold = 0.1f;

        public void OnPointerClick(PointerEventData eventData)
        {
            if (eventData.button != PointerEventData.InputButton.Left) return;

            // The last movement can arrive in the same input update as the release.
            int threshold = EventSystem.current.pixelDragThreshold;
            Vector2 displacement = eventData.position - eventData.pressPosition;
            if (displacement != Vector2.zero && displacement.sqrMagnitude >= threshold * threshold) return;

            int number = stageInfo != null ? stageInfo.stageID : stageNumber;
            string description = stageInfo != null ? stageInfo.stageDescription : string.Empty;
            tooltip.Show(number, description, eventData.position);
        }

        public void OnDrag(PointerEventData eventData) => eventData.eligibleForClick = false;
    }
}
