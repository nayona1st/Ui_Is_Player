using _LumenLib.CoreSystem.EventChannelSystem.Runtime;
using _LumenLib.ServiceLocator;
using _LumenLib.SoundSystem.Runtime;
using NKY.Script;
using NKY.Script.Agent;
using NKY.Script.Manager;
using PSW._01.Code.CoreSystem;
using UnityEngine;
using UnityEngine.UI;

namespace GGW.game._00.Codes.Ui
{
    public class StageClearUI : MonoBehaviour
    {
        [SerializeField] private EventChannelSO exitEvent;
        [SerializeField] private EventChannelSO catchEvent;
        [SerializeField] private GameObject gameOverPanel;
        [SerializeField] private GameObject gameClearPanel;
        [SerializeField] private Button retryButton;
        [SerializeField] private Button nextButton;
        [SerializeField] private SoundClipSO gameOverSound;
        [SerializeField] private SoundClipSO gameClearSound;

        private GameObject _visiblePanel;
        private bool _isLoading;
        private float _previousTimeScale;

        private void Awake()
        {
            gameOverPanel.SetActive(false);
            gameClearPanel.SetActive(false);
        }

        private void OnEnable()
        {
            exitEvent.AddListener<ExitEvent>(OnEscaped);
            catchEvent.AddListener<CatchEvt>(OnCaught);
        }

        private void OnDisable()
        {
            exitEvent.RemoveListener<ExitEvent>(OnEscaped);
            catchEvent.RemoveListener<CatchEvt>(OnCaught);
            if (_visiblePanel == null) return;

            if (Time.timeScale == 0f)
                Time.timeScale = _previousTimeScale;
            _visiblePanel.SetActive(false);
            _visiblePanel = null;
            _isLoading = false;
        }

        private void OnEscaped(ExitEvent evt)
        {
            if (evt.Scene == gameObject.scene && TryShowPanel(gameClearPanel, nextButton, gameClearSound))
                SaveManager.RecordStageClear(evt.Scene.name);
        }

        private void OnCaught(CatchEvt evt)
        {
            var target = evt.CatchTarget;
            if (target != null && target.scene == gameObject.scene && target.GetComponentInParent<Player>() != null)
                TryShowPanel(gameOverPanel, retryButton, gameOverSound);
        }

        private bool TryShowPanel(GameObject panel, Button selectedButton, SoundClipSO sound)
        {
            if (_visiblePanel != null) return false;

            _visiblePanel = panel;
            _previousTimeScale = Time.timeScale;
            Time.timeScale = 0f;
            panel.SetActive(true);
            selectedButton.Select();
            if (ServiceLocator.TryGet<IAudioService>(out var audio))
                audio.PlaySfx(sound);
            return true;
        }

        public void RetryStage()
        {
            if (_visiblePanel == gameOverPanel && !_isLoading)
                _isLoading = LevelManager.TryRetryStage(gameObject.scene);
        }

        public void LoadNextStage()
        {
            if (_visiblePanel == gameClearPanel && !_isLoading)
                _isLoading = LevelManager.TryLoadNextStage(gameObject.scene);
        }

        public void ReturnToStageSelect()
        {
            if (_visiblePanel != null && !_isLoading)
                _isLoading = LevelManager.TryReturnToStageSelect();
        }
    }
}
