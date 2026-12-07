using UnityEngine;
using UnityEngine.EventSystems;
using UnityEngine.UI;

namespace PSW._01.Code.StageSelect
{
    [RequireComponent(typeof(Image))]
    public class StageBuildingClick : MonoBehaviour, IPointerClickHandler, IDragHandler
    {
        // 이미지의 투명한 부분은 클릭되지 않게 하는 기준 알파값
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
            // 맵을 드래그한 경우에는 클릭으로 처리하지 않는다.
            eventData.eligibleForClick = false;
        }

        // 마지막 움직임이 손을 뗀 프레임에 같이 들어올 수 있어서 이동 거리로 한 번 더 검사한다.
        private static bool IsDragClick(PointerEventData eventData)
        {
            int threshold = EventSystem.current.pixelDragThreshold;
            Vector2 displacement = eventData.position - eventData.pressPosition;

            return displacement != Vector2.zero && displacement.sqrMagnitude >= threshold * threshold;
        }
    }
}
