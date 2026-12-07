using _LumenLib.CoreSystem.EventChannelSystem.Runtime;
using NKY.Script;
using NKY.Script.Agent;
using NKY.Script.Manager;
using TMPro;
using UnityEngine;
using UnityEngine.UI;

namespace GGW.game._00.Codes.Ui
{
    public class StageClearUI : MonoBehaviour
    {
        [SerializeField] private EventChannelSO exitEvent;
        [SerializeField] private EventChannelSO catchEvent;
        [SerializeField] private GameObject panel;
        [SerializeField] private TMP_Text title;
        [SerializeField] private Button returnButton;
        [SerializeField] private Button nextStageButton;

        private bool _isShowing;
        private float _previousTimeScale;

        private void Awake()
        {
            panel.SetActive(false);
        }

        private void OnEnable()
        {
            exitEvent.AddListener<ExitEvent>(OnEscaped);
            catchEvent.AddListener<CatchEvt>(OnCaught);
            returnButton.onClick.AddListener(ReturnToStageSelect);
            nextStageButton.onClick.AddListener(NextStage);
        }

        private void OnDisable()
        {
            exitEvent.RemoveListener<ExitEvent>(OnEscaped);
            catchEvent.RemoveListener<CatchEvt>(OnCaught);
            returnButton.onClick.RemoveListener(ReturnToStageSelect);
            nextStageButton.onClick.RemoveListener(NextStage);
            if (!_isShowing) return;

            _isShowing = false;
            if (Time.timeScale == 0f)
                Time.timeScale = _previousTimeScale;
            panel.SetActive(false);
        }

        private void OnEscaped(ExitEvent evt) => ShowPanel("탈출 성공");

        private void OnCaught(CatchEvt evt)
        {
            var target = evt.CatchTarget;
            if (target != null && target.scene == gameObject.scene && target.GetComponentInParent<Player>() != null)
                ShowPanel("탈출 실패");
        }

        private void ShowPanel(string message)
        {
            if (_isShowing) return;

            _isShowing = true;
            _previousTimeScale = Time.timeScale;
            Time.timeScale = 0f;
            title.text = message;
            panel.SetActive(true);
            returnButton.interactable = true;
            returnButton.Select();
        }

        private void ReturnToStageSelect()
        {
            if (!_isShowing || !returnButton.interactable) return;

            returnButton.interactable = false;
            if (!LevelManager.TryReturnToStageSelect())
                returnButton.interactable = true;
        }
        
        private void NextStage()
        {
            if (!_isShowing || !returnButton.interactable) return;

            returnButton.interactable = true;

            LevelManager.Instance.LoadNextStage();
        }
    }
}
