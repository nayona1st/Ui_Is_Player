using System;
using System.Globalization;
using UnityEngine;

namespace PSW._01.Code.CoreSystem
{
    public static class SaveManager
    {
        private const string StageScenePrefix = "Stage ";

        public static bool IsStageCleared(int stageId)
        {
            return stageId > 0 && PlayerPrefs.GetInt(GetClearKey(stageId)) == 1;
        }

        public static void RecordStageClear(string sceneName)
        {
            if (string.IsNullOrEmpty(sceneName) || !sceneName.StartsWith(StageScenePrefix, StringComparison.Ordinal))
                return;

            if (!int.TryParse(sceneName.AsSpan(StageScenePrefix.Length), NumberStyles.None,
                    CultureInfo.InvariantCulture, out int stageId) || stageId <= 0)
                return;

            string key = GetClearKey(stageId);
            if (PlayerPrefs.GetInt(key) == 1) return;

            PlayerPrefs.SetInt(key, 1);
            PlayerPrefs.Save();
        }

        private static string GetClearKey(int stageId) => "PSW.StageCleared." + stageId.ToString(CultureInfo.InvariantCulture);
    }
}
