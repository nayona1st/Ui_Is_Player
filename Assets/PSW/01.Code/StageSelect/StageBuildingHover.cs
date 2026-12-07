using UnityEngine;
using UnityEngine.EventSystems;
using UnityEngine.UI;

namespace PSW._01.Code.StageSelect
{
    [RequireComponent(typeof(Image))]
    public class StageBuildingHover : MonoBehaviour, IPointerEnterHandler, IPointerExitHandler
    {
        [SerializeField] private StageBuildingTooltip tooltip;
        [SerializeField, Min(1)] private int stageNumber = 1;
        [SerializeField] private StageInfoSO stageInfo;

        private void Awake() => GetComponent<Image>().alphaHitTestMinimumThreshold = 0.1f;

        public void OnPointerEnter(PointerEventData eventData)
        {
            int number = stageInfo != null ? stageInfo.stageID : stageNumber;
            string description = stageInfo != null ? stageInfo.stageDescription : string.Empty;
            tooltip.Show(this, number, description, eventData.position);
        }

        public void OnPointerExit(PointerEventData eventData)
        {
            tooltip.HideIfPointerLeft(eventData);
        }
    }
}
