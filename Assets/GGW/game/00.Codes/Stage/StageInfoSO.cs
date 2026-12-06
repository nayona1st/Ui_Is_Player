using System;
using UnityEngine;
using UnityEngine.UI;

[CreateAssetMenu(fileName = "StageInfoSO", menuName = "Scriptable Objects/StageInfoSO")]
public class StageInfoSO : ScriptableObject
{
    public Sprite stageImage;
    public int stageID;
    [TextArea(3,15)]
    public string stageDescription;

    private void OnValidate()
    {
        this.name = $"Stage{stageID}";
    }
}
