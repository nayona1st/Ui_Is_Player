using TMPro;
using UnityEngine;
using UnityEngine.SceneManagement;

namespace PSW._01.Code.MapSystem
{
    [RequireComponent(typeof(TextMeshProUGUI))]
    public class MinimapModeLabel : MonoBehaviour
    {
        private const string EditModeText = "편집 모드";
        private const string DefaultModeText = "기본 모드";

        private TextMeshProUGUI _label;

        private void Awake()
        {
            _label = GetComponent<TextMeshProUGUI>();
        }

        private void OnEnable()
        {
            MinimapBlockEditor.EditingChanged += HandleEditingChanged;
            HandleEditingChanged(gameObject.scene);
        }

        private void OnDisable()
        {
            MinimapBlockEditor.EditingChanged -= HandleEditingChanged;
        }

        private void HandleEditingChanged(Scene scene)
        {
            if (scene != gameObject.scene) return;

            _label.text = MinimapBlockEditor.IsEditing(scene) ? EditModeText : DefaultModeText;
        }
    }
}
