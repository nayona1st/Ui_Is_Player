using TMPro;
using UnityEngine;
using UnityEngine.SceneManagement;

namespace PSW._01.Code.MapSystem
{
    [RequireComponent(typeof(TextMeshProUGUI))]
    public sealed class MinimapModeLabel : MonoBehaviour
    {
        private TextMeshProUGUI _label;

        private void Awake() => _label = GetComponent<TextMeshProUGUI>();

        private void OnEnable()
        {
            MinimapBlockEditor.EditingChanged += Refresh;
            Refresh(gameObject.scene);
        }

        private void OnDisable() => MinimapBlockEditor.EditingChanged -= Refresh;

        private void Refresh(Scene scene)
        {
            if (scene == gameObject.scene)
                _label.text = MinimapBlockEditor.IsEditing(scene) ? "편집 모드" : "기본 모드";
        }
    }
}
