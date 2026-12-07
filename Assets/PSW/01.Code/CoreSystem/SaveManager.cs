using System;
using System.Collections.Generic;
using System.Globalization;
using System.IO;
using UnityEngine;

namespace PSW._01.Code.CoreSystem
{
    // 스테이지 클리어 여부를 기록하고, 설정창의 저장/불러오기 버튼으로 .txt 파일에 저장하고 불러온다.
    // 파일 형식: 클리어한 스테이지 번호를 한 줄에 하나씩 적는다.
    public static class SaveManager
    {
        private const string StageScenePrefix = "Stage ";
        private const string SaveFileName = "StageClear.txt";

        // 지금 게임에서 클리어한 스테이지 번호 (저장 버튼을 눌러야 파일에 기록된다)
        private static readonly HashSet<int> ClearedStages = new();

        // 클리어 기록이 바뀌었을 때(클리어, 불러오기) 알린다.
        public static event Action OnClearDataChanged;

        public static string SavePath => Path.Combine(Application.persistentDataPath, SaveFileName);

        [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.SubsystemRegistration)]
        private static void Initialize()
        {
            ClearedStages.Clear();
            OnClearDataChanged = null;
        }

        // 게임을 시작할 때(첫 씬이 열리기 전) 저장 파일을 자동으로 불러온다.
        [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.BeforeSceneLoad)]
        private static void LoadOnGameStart()
        {
            // 처음 실행해서 아직 저장 파일이 없으면 경고 없이 넘어간다.
            if (!File.Exists(SavePath)) return;

            LoadFromFile();
        }

        public static bool IsStageCleared(int stageId)
        {
            return ClearedStages.Contains(stageId);
        }

        // 다음에 깰 차례인 스테이지인지 (1스테이지이거나 바로 앞 스테이지를 깼으면 도전할 수 있다)
        public static bool IsNextStage(int stageId)
        {
            if (stageId <= 0 || IsStageCleared(stageId)) return false;

            return stageId == 1 || IsStageCleared(stageId - 1);
        }

        // 도전할 수 있는 스테이지인지 (이미 클리어했거나 다음 차례인 스테이지)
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

        // 현재 클리어 기록을 .txt 파일에 저장한다.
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
                Debug.Log($"[SaveManager] 스테이지 {stages.Count}개의 클리어 기록을 저장했습니다. ({SavePath})");
                return true;
            }
            catch (DirectoryNotFoundException e)
            {
                Debug.LogWarning($"[SaveManager] 저장할 폴더가 존재하지 않습니다. {e.Message}");
            }
            catch (UnauthorizedAccessException e)
            {
                Debug.LogWarning($"[SaveManager] 파일에 저장할 권한이 없습니다. {e.Message}");
            }
            catch (IOException e)
            {
                Debug.LogWarning($"[SaveManager] 파일을 저장하지 못했습니다. {e.Message}");
            }

            return false;
        }

        // .txt 파일에서 클리어 기록을 불러와 현재 기록을 바꾼다.
        public static bool LoadFromFile()
        {
            string[] lines;

            try
            {
                lines = File.ReadAllLines(SavePath);
            }
            catch (FileNotFoundException e)
            {
                Debug.LogWarning($"[SaveManager] 저장 파일이 존재하지 않습니다. 먼저 저장해 주세요. {e.Message}");
                return false;
            }
            catch (DirectoryNotFoundException e)
            {
                Debug.LogWarning($"[SaveManager] 저장 폴더가 존재하지 않습니다. {e.Message}");
                return false;
            }
            catch (IOException e)
            {
                Debug.LogWarning($"[SaveManager] 파일을 불러오지 못했습니다. {e.Message}");
                return false;
            }

            ClearedStages.Clear();
            foreach (var line in lines)
            {
                // 숫자가 아닌 줄은 건너뛴다.
                if (int.TryParse(line.Trim(), NumberStyles.None, CultureInfo.InvariantCulture, out int stageId)
                    && stageId > 0)
                    ClearedStages.Add(stageId);
            }

            Debug.Log($"[SaveManager] 스테이지 {ClearedStages.Count}개의 클리어 기록을 불러왔습니다.");
            OnClearDataChanged?.Invoke();
            return true;
        }

        // "Stage 3" 같은 씬 이름에서 스테이지 번호를 꺼낸다.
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
