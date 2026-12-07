using System;
using System.Collections.Generic;
using _LumenLib.CoreSystem.EventChannelSystem.Runtime;
using _LumenLib.ServiceLocator;
using _LumenLib.SoundSystem.Runtime;
using UnityEngine;
using UnityEngine.SceneManagement;

namespace NKY.Script.Manager
{
    public class LevelManager : MonoBehaviour
    {
        public static LevelManager Instance { get; private set; }

        [Header("고정 씬 (Build Settings에 등록된 이름)")]
        [SerializeField] private string menuScene = "Menu";
        [SerializeField] private string stageSelectScene = "StageSelect";
        [SerializeField] private string endingScene = "Ending";

        [Header("스테이지 씬 (순서대로)")]
        [SerializeField] private List<string> stageScenes = new List<string>();

        [Header("bgm")] 
        [SerializeField] private SoundClipSO mainBgm;
        [SerializeField] private SoundClipSO inGameBgm;

        private void Awake()
        {
            if (Instance != null && Instance != this)
            {
                Destroy(gameObject);
                return;
            }

            Instance = this;
            DontDestroyOnLoad(gameObject);
        }

        private void OnDestroy()
        {
            if (Instance == this) Instance = null;
        }

        // 다음 스테이지로. 마지막 스테이지면 엔딩으로.
        public void LoadNextStage()
        {
            int current = stageScenes.IndexOf(SceneManager.GetActiveScene().name);

            if (current < 0)
            {
                Debug.LogWarning("[LevelManager] 현재 씬이 스테이지 목록에 없어 '다음 스테이지'를 실행할 수 없습니다.");
                return;
            }

            if (current + 1 >= stageScenes.Count)
                LoadEnding();
            else
            {
                Load(stageScenes[current + 1]);
                IAudioService audioService = ServiceLocator.Get<IAudioService>();
                audioService?.PlayBgm(inGameBgm);
            }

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
            IAudioService audioService = ServiceLocator.Get<IAudioService>();
            audioService?.PlayBgm(inGameBgm);
        }

        public void LoadMenu()
        {
            Load(menuScene);
            IAudioService audioService = ServiceLocator.Get<IAudioService>();
            audioService?.PlayBgm(mainBgm);
        }

        public void LoadStageSelect()
        {
            Load(stageSelectScene);
            IAudioService audioService = ServiceLocator.Get<IAudioService>();
            audioService?.PlaySfx(mainBgm);
        }
        public void LoadEnding() => Load(endingScene);

        private void Load(string sceneName)
        {
            if (!Application.CanStreamedLevelBeLoaded(sceneName))
            {
                Debug.LogError($"[LevelManager] 로드할 수 없는 씬(Build Settings 확인): {sceneName}");
                return;
            }

            Time.timeScale = 1f; // 일시정지 상태로 넘어가도 다음 씬이 멈추지 않게
            SceneManager.LoadScene(sceneName);
        }
        
        public void ExitGame() => Application.Quit();
    }
}
