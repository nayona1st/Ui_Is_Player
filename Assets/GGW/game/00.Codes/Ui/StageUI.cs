using UnityEngine;
using UnityEngine.EventSystems;
using UnityEngine.UI;

namespace GGW.game._00.Codes.Ui
{
    public class StageUI : MonoBehaviour, IPointerEnterHandler,IPointerExitHandler
    {
        [SerializeField]private GameObject stageDescription;
        private StageTypeHolder _stageHolder;

        private void Start()
        {
            StageInfoSO stageID = GetComponent<StageTypeHolder>().StageInfo;
            Image stageImage = GetComponentInChildren<Image>();
            stageImage.sprite = stageID.stageImage;
        }

        public void OnPointerEnter(PointerEventData eventData)
        {
            stageDescription.SetActive(true);
        }

        public void OnPointerExit(PointerEventData eventData)
        {
            stageDescription.SetActive(false);
        }
    }
}
