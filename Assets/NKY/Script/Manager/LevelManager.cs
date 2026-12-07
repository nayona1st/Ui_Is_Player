using System.Collections.Generic;
using System.Globalization;
using UnityEngine;
using UnityEngine.SceneManagement;

namespace NKY.Script.Manager
{
    public class LevelManager : MonoBehaviour
    {
        private const string DefaultStageSelectScene = "02.Select-Stage";
        private const string DefaultEndingScene = "03.EndingScene";

        public static LevelManager Instance { get; private set; }

        [Header("고정 씬 (Build Settings에 등록된 이름)")]
        [SerializeField] private string menuScene = "01.MainMenu";
        [SerializeField] private string stageSelectScene = DefaultStageSelectScene;
        [SerializeField] private string endingScene = DefaultEndingScene;

        [Header("스테이지 씬 (순서대로)")]
        [SerializeField] private List<string> stageScenes = new List<string>();

        private void Awake()
        {
            // 메인 메뉴에 다시 들어오면 새로 로드된 인스턴스가 이전 인스턴스를 대체한다.
            // (씬 버튼 OnClick 이 새 인스턴스를 참조하므로, 새 쪽을 살려야 종료 버튼 등이 끊기지 않는다.)
            if (Instance != null && Instance != this)
                Destroy(Instance.gameObject);

            Instance = this;
            DontDestroyOnLoad(gameObject);
        }

        private void OnDestroy()
        {
            if (Instance == this) Instance = null;
        }

        public void LoadNextStage() => TryLoadNextStage(SceneManager.GetActiveScene());

        internal static bool TryRetryStage(Scene stage)
        {
#if UNITY_EDITOR
            // Duplicate working scenes outside the build list should retry their own asset.
            if (!string.IsNullOrEmpty(stage.path) && SceneUtility.GetBuildIndexByScenePath(stage.path) < 0)
            {
                Time.timeScale = 1f;
                UnityEditor.SceneManagement.EditorSceneManager.LoadSceneInPlayMode(stage.path,
                    new LoadSceneParameters(LoadSceneMode.Single));
                return true;
            }
#endif
            return Load(stage.name);
        }

        internal static bool TryLoadNextStage(Scene stage)
        {
            if (Instance != null)
            {
                var stages = Instance.stageScenes;
                int current = stages.IndexOf(stage.name);
                if (current < 0)
                {
                    Debug.LogWarning($"[LevelManager] 스테이지 목록에 없는 씬: {stage.name}");
                    return false;
                }

                if (current + 1 < stages.Count)
                    return Load(stages[current + 1]);
            }
            else
            {
                // Direct stage play has no menu manager and therefore no serialized stage list.
                const string prefix = "Stage ";
                if (!stage.name.StartsWith(prefix, System.StringComparison.Ordinal) ||
                    !int.TryParse(stage.name.Substring(prefix.Length), NumberStyles.None, CultureInfo.InvariantCulture, out int number))
                    return false;

                string nextStage = prefix + (number + 1).ToString(CultureInfo.InvariantCulture);
                if (Application.CanStreamedLevelBeLoaded(nextStage))
                    return Load(nextStage);
            }

            string ending = Instance != null ? Instance.endingScene : DefaultEndingScene;
            return !string.IsNullOrEmpty(ending) && Application.CanStreamedLevelBeLoaded(ending)
                ? Load(ending)
                : TryReturnToStageSelect();
        }

        // 원하는 스테이지로. index는 stageScenes 기준 0부터.
        public void LoadStage(int index)
        {
            if (index < 0 || index >= stageScenes.Count)
            {
                Debug.LogError($"[LevelManager] 잘못된 스테이지 인덱스: {index}");
                return;
            }

            Load(stageScenes[index]);
        }

        public void LoadMenu() => Load(menuScene);
        public void LoadStageSelect() => Load(stageSelectScene);
        public void LoadEnding() => Load(endingScene);
        public bool CanLoadEnding() => !string.IsNullOrEmpty(endingScene) && Application.CanStreamedLevelBeLoaded(endingScene);

        internal static bool TryReturnToStageSelect()
        {
            // A stage opened directly in the editor can have no persistent menu manager.
            return Load(Instance != null ? Instance.stageSelectScene : DefaultStageSelectScene);
        }

        private static bool Load(string sceneName)
        {
            if (!Application.CanStreamedLevelBeLoaded(sceneName))
            {
                Debug.LogError($"[LevelManager] 로드할 수 없는 씬(Build Settings 확인): {sceneName}");
                return false;
            }

            Time.timeScale = 1f; // 일시정지 상태로 넘어가도 다음 씬이 멈추지 않게
            SceneManager.LoadScene(sceneName);
            return true;
        }
        
        public void ExitGame() => Application.Quit();
    }
}
