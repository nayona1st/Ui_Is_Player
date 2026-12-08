using UnityEngine;
using UnityEngine.EventSystems;
using UnityEngine.UI;

namespace PSW._01.Code.StageSelect
{
    [RequireComponent(typeof(Image))]
    public class StageBuildingClick : MonoBehaviour, IPointerClickHandler, IDragHandler
    {
        private const float HitAlphaThreshold = 0.1f;

        [SerializeField] private StageBuildingTooltip tooltip;
        [SerializeField, Min(1)] private int stageNumber = 1;
        [SerializeField] private StageInfoSO stageInfo;
        [SerializeField] private bool opensEnding;

        public int StageNumber => stageInfo != null ? stageInfo.stageID : stageNumber;

        private void Awake()
        {
            GetComponent<Image>().alphaHitTestMinimumThreshold = HitAlphaThreshold;
        }

        public void OnPointerClick(PointerEventData eventData)
        {
            if (eventData.button != PointerEventData.InputButton.Left) return;
            if (IsDragClick(eventData)) return;

            if (opensEnding)
                tooltip.ShowEnding(eventData.position);
            else if (stageInfo != null)
                tooltip.Show(StageNumber, stageInfo.stageDescription, eventData.position);
        }

        public void OnDrag(PointerEventData eventData)
        {
            eventData.eligibleForClick = false;
        }

        private static bool IsDragClick(PointerEventData eventData)
        {
            int threshold = EventSystem.current.pixelDragThreshold;
            Vector2 displacement = eventData.position - eventData.pressPosition;

            return displacement != Vector2.zero && displacement.sqrMagnitude >= threshold * threshold;
        }
    }
}
