using System;
using UnityEngine;
using UnityEngine.EventSystems;

public class StageUI : MonoBehaviour, IPointerEnterHandler,IPointerExitHandler
{
    [SerializeField]private GameObject stageDescription;
    private StageTypeHolder stageId;
    

    public void OnPointerEnter(PointerEventData eventData)
    {
        stageDescription.SetActive(true);
    }

    public void OnPointerExit(PointerEventData eventData)
    {
        stageDescription.SetActive(false);
    }
}
