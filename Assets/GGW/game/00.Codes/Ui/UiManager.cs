using _LumenLib.CoreSystem.EventChannelSystem.Runtime;
using _LumenLib.ServiceLocator;
using _LumenLib.SoundSystem.Runtime;
using NKY.Script.Manager;
using UnityEngine;
using UnityEngine.InputSystem;
using UnityEngine.SceneManagement;
using UnityEngine.UI;

namespace GGW.game._00.Codes
{
    public class UiEvent : GameEvent
    {
    }

    /// <summary>
    /// 설정 UI(Setting-Canvas)를 관리하는 영속 매니저.
    /// MainMenu 씬에 다시 들어오면 새로 로드된 인스턴스가 이전 인스턴스를 대체한다.
    /// (씬의 버튼 OnClick 이 새 인스턴스를 참조하므로, 새 쪽을 살려야 버튼이 끊기지 않는다.)
    /// </summary>
    public class UiManager : MonoBehaviour
    {
        private enum SettingTab
        {
            Sound = 0,
            Game = 1,
            MainMenu = 2,
        }

        public static UiManager Instance { get; private set; }

        [Header("settingPanel")]
        [SerializeField] private GameObject settingPanel;       // 설정 UI 루트 (Setting-Canvas)
        [SerializeField] private CanvasGroup settingPanelCanvas; // 설정 창 (SettingPanel)

        [Header("Main BTNs")]
        [SerializeField] private Image[] selectedImages;        // 탭 선택 표시 (Sound, Game, MainMenu 순)

        [Header("Parts")]
        [SerializeField] private GameObject soundPart;
        [SerializeField] private GameObject gamePart;
        [SerializeField] private GameObject mainMenuPart;

        [Header("game")]
        [SerializeField] private CanvasGroup gameOverPanel;
        [SerializeField] private CanvasGroup gameClearPanel;

        [Header("Sound")]
        [SerializeField] private SoundClipSO gameOverSound;
        [SerializeField] private SoundClipSO gameClearSound;

        [Header("event")]
        [SerializeField] private EventChannelSO gameOverEvent;
        [SerializeField] private EventChannelSO gameClearEvent;

        [Header("scene")]
        [Tooltip("LevelManager 가 없을 때(스테이지 직접 실행 등) 사용할 메인 메뉴 씬 이름")]
        [SerializeField] private string fallbackMenuScene = "MainMenu";

        private bool _isOpen;
        private bool _isResultShown;

        public bool IsOpen => _isOpen;

        #region Unity Lifecycle

        private void Awake()
        {
            if (Instance != null && Instance != this)
                Instance.DestroySelf();

            Instance = this;
            MakePersistent(gameObject);
            if (settingPanel != null)
            {
                // 표시 여부는 CanvasGroup 으로만 제어한다.
                // 씬에 비활성으로 저장돼 있어도 UI 가 뜨도록 루트는 항상 켜 둔다.
                settingPanel.SetActive(true);
                MakePersistent(settingPanel);
            }

            ResetUi();
        }

        private void OnEnable()
        {
            SceneManager.sceneLoaded += HandleSceneLoaded;
            if (gameOverEvent != null) gameOverEvent.AddListener<UiEvent>(GameOver);
            if (gameClearEvent != null) gameClearEvent.AddListener<UiEvent>(GameClear);
        }

        private void OnDisable()
        {
            SceneManager.sceneLoaded -= HandleSceneLoaded;
            if (gameOverEvent != null) gameOverEvent.RemoveListener<UiEvent>(GameOver);
            if (gameClearEvent != null) gameClearEvent.RemoveListener<UiEvent>(GameClear);
        }

        private void OnDestroy()
        {
            if (Instance == this)
                Instance = null;
        }

        private void Update()
        {
            if (Keyboard.current == null || !Keyboard.current.escapeKey.wasPressedThisFrame)
                return;

            // 닫기는 언제나 허용, 열기는 게임이 멈춰있지 않고 결과창이 없을 때만.
            if (_isOpen)
                ClosePanel();
            else if (CanOpen())
                OpenPanel();
        }

        #endregion

        #region Setting Panel

        /// <summary>버튼 OnClick 용 토글.</summary>
        public void OnOffPanel()
        {
            if (_isOpen)
                ClosePanel();
            else
                OpenPanel();
        }

        public void OpenPanel()
        {
            _isOpen = true;
            SetPanelVisible(settingPanelCanvas, true);
            OnSound(); // 열 때마다 기본 탭(사운드)부터 보여준다.
        }

        public void ClosePanel()
        {
            _isOpen = false;
            SetPanelVisible(settingPanelCanvas, false);
        }

        /// <summary>
        /// 메인 메뉴로 이동 (MainMenu 탭의 YES 버튼용).
        /// 씬에 박힌 LevelManager 참조는 MainMenu 재진입 시 파괴된 중복 인스턴스를 가리킬 수 있어 Instance 로 호출한다.
        /// </summary>
        public void GoToMainMenu()
        {
            ClosePanel();

            if (LevelManager.Instance != null)
            {
                LevelManager.Instance.LoadMenu();
                return;
            }

            Time.timeScale = 1f;
            SceneManager.LoadScene(fallbackMenuScene);
        }

        private bool CanOpen() => Time.timeScale > 0f && !_isResultShown;

        #endregion

        #region Tabs

        public void OnSound() => SelectTab(SettingTab.Sound);
        public void OnGame() => SelectTab(SettingTab.Game);
        public void OnMainMenu() => SelectTab(SettingTab.MainMenu);

        private void SelectTab(SettingTab tab)
        {
            SetActiveSafe(soundPart, tab == SettingTab.Sound);
            SetActiveSafe(gamePart, tab == SettingTab.Game);
            SetActiveSafe(mainMenuPart, tab == SettingTab.MainMenu);
            HighlightTab((int)tab);
        }

        private void HighlightTab(int index)
        {
            if (selectedImages == null) return;

            for (int i = 0; i < selectedImages.Length; i++)
            {
                if (selectedImages[i] != null)
                    selectedImages[i].enabled = (i == index);
            }
        }

        #endregion

        #region Game Result

        private void GameOver(UiEvent evt) => ShowResult(gameOverPanel, gameOverSound);
        private void GameClear(UiEvent evt) => ShowResult(gameClearPanel, gameClearSound);

        private void ShowResult(CanvasGroup panel, SoundClipSO sound)
        {
            ClosePanel();
            _isResultShown = true;
            SetPanelVisible(panel, true);

            if (sound != null && ServiceLocator.TryGet<IAudioService>(out var audioService))
                audioService.PlaySfx(sound);
        }

        #endregion

        #region Helpers

        private void HandleSceneLoaded(Scene scene, LoadSceneMode mode)
        {
            // 씬이 바뀌면 이전 씬에서 열어둔 설정창/결과창이 남지 않도록 초기화.
            if (mode == LoadSceneMode.Single)
                ResetUi();
        }

        private void ResetUi()
        {
            ClosePanel();
            _isResultShown = false;
            SetPanelVisible(gameOverPanel, false);
            SetPanelVisible(gameClearPanel, false);
            SetActiveSafe(soundPart, false);
            SetActiveSafe(gamePart, false);
            SetActiveSafe(mainMenuPart, false);
            HighlightTab(-1);
        }

        private void DestroySelf()
        {
            if (settingPanel != null && settingPanel != gameObject)
                Destroy(settingPanel);
            Destroy(gameObject);
        }

        private static void MakePersistent(GameObject target)
        {
            // DontDestroyOnLoad 는 루트 오브젝트에만 동작한다.
            DontDestroyOnLoad(target.transform.root.gameObject);
        }

        private static void SetPanelVisible(CanvasGroup panel, bool visible)
        {
            if (panel == null) return;

            panel.alpha = visible ? 1f : 0f;
            panel.interactable = visible;
            panel.blocksRaycasts = visible;
        }

        private static void SetActiveSafe(GameObject target, bool active)
        {
            if (target != null && target.activeSelf != active)
                target.SetActive(active);
        }

        #endregion
    }
}
