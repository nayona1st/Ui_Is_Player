using System;
using NKY.Script.Manager;
using UnityEngine;
using UnityEngine.UI;

namespace GGW.game._00.Codes.Ui
{
    public class SceneLoadButton : MonoBehaviour
    {
        private Button _button;

        private void Awake()
        {
            _button = GetComponent<Button>();
        }

        private void OnEnable() => _button.onClick.AddListener(OnClick);
        private void OnDisable() => _button.onClick.RemoveListener(OnClick);

        private void OnClick()
        {
            LevelManager.Instance.LoadStageSelect();
        }
    }
}