using System;
using UnityEngine;

[CreateAssetMenu(fileName = "StageInfoSO", menuName = "Scriptable Objects/StageInfoSO")]
public class StageInfoSO : ScriptableObject
{
    public int stageID;
    [TextArea(3,15)]
    public string stageDescription;

    private void OnValidate()
    {
        this.name = $"Stage{stageID}";
    }
}
