using System;
using TMPro;
using UnityEngine;

namespace GGW.game._00.Codes
{
    public class StageDescription : MonoBehaviour
    {
        [SerializeField]private TextMeshProUGUI stageName;
        [SerializeField]private TextMeshProUGUI stageDescription;
        
        private StageInfoSO stageInfo;
        private void Start()
        {
            ShowStageDescription();
        }
        
        private void ShowStageDescription()
        {
            stageInfo = GetComponentInParent<StageTypeHolder>().StageInfo;
            stageName.SetText($"Stage {stageInfo.stageID}");
            stageDescription.SetText(stageInfo.stageDescription);
        }
    }
}