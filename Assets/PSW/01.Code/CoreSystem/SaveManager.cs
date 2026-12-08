using System;
using System.Collections.Generic;
using System.Globalization;
using System.IO;
using UnityEngine;

namespace PSW._01.Code.CoreSystem
{
    public static class SaveManager
    {
        private const string StageScenePrefix = "Stage ";
        private const string SaveFileName = "StageClear.txt";

        private static readonly HashSet<int> ClearedStages = new();

        public static event Action OnClearDataChanged;

        public static string SavePath => Path.Combine(Application.persistentDataPath, SaveFileName);

        [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.SubsystemRegistration)]
        private static void Initialize()
        {
            ClearedStages.Clear();
            OnClearDataChanged = null;
        }

        [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.BeforeSceneLoad)]
        private static void LoadOnGameStart()
        {
            if (!File.Exists(SavePath)) return;

            LoadFromFile();
        }

        public static bool IsStageCleared(int stageId)
        {
            return ClearedStages.Contains(stageId);
        }

        public static bool IsNextStage(int stageId)
        {
            if (stageId <= 0 || IsStageCleared(stageId)) return false;

            return stageId == 1 || IsStageCleared(stageId - 1);
        }

        public static bool IsStageUnlocked(int stageId)
        {
            return IsStageCleared(stageId) || IsNextStage(stageId);
        }

        public static void RecordStageClear(string sceneName)
        {
            if (!TryGetStageId(sceneName, out int stageId)) return;

            if (ClearedStages.Add(stageId))
                OnClearDataChanged?.Invoke();
        }

        public static bool SaveToFile()
        {
            List<int> stages = new List<int>(ClearedStages);
            stages.Sort();

            string[] lines = new string[stages.Count];
            for (int i = 0; i < stages.Count; i++)
            {
                lines[i] = stages[i].ToString(CultureInfo.InvariantCulture);
            }

            try
            {
                File.WriteAllLines(SavePath, lines);
                Debug.Log($"저장 완료 : {SavePath}");
                return true;
            }
            catch (DirectoryNotFoundException e)
            {
                Debug.LogWarning($"저장 폴더 없음 : {e.Message}");
            }
            catch (UnauthorizedAccessException e)
            {
                Debug.LogWarning($"저장 권한 없음 : {e.Message}");
            }
            catch (IOException e)
            {
                Debug.LogWarning($"저장 실패 : {e.Message}");
            }

            return false;
        }

        public static bool LoadFromFile()
        {
            string[] lines;

            try
            {
                lines = File.ReadAllLines(SavePath);
            }
            catch (FileNotFoundException e)
            {
                Debug.LogWarning($"저장 파일 없음 : {e.Message}");
                return false;
            }
            catch (DirectoryNotFoundException e)
            {
                Debug.LogWarning($"폴더 없음 : {e.Message}");
                return false;
            }
            catch (IOException e)
            {
                Debug.LogWarning($"불러오기 실패 : {e.Message}");
                return false;
            }

            ClearedStages.Clear();
            foreach (var line in lines)
            {
                if (int.TryParse(line.Trim(), NumberStyles.None, CultureInfo.InvariantCulture, out int stageId)
                    && stageId > 0)
                    ClearedStages.Add(stageId);
            }

            Debug.Log($"불러오기 완료 : {ClearedStages.Count}개");
            OnClearDataChanged?.Invoke();
            return true;
        }

        private static bool TryGetStageId(string sceneName, out int stageId)
        {
            stageId = 0;
            if (string.IsNullOrEmpty(sceneName) || !sceneName.StartsWith(StageScenePrefix, StringComparison.Ordinal))
                return false;

            bool parsed = int.TryParse(sceneName.AsSpan(StageScenePrefix.Length), NumberStyles.None,
                CultureInfo.InvariantCulture, out stageId);
            return parsed && stageId > 0;
        }
    }
}
