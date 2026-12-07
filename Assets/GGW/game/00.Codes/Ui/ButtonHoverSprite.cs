using TMPro;
using UnityEngine;
using UnityEngine.EventSystems;
using UnityEngine.UI;

namespace GGW.game._00.Codes.Ui
{
    [RequireComponent(typeof(Button), typeof(Image))]
    public sealed class ButtonHoverSprite : MonoBehaviour, IPointerEnterHandler, IPointerExitHandler
    {
        [SerializeField] private Sprite hoverSprite;
        [SerializeField] private TMP_Text label;
        [SerializeField] private Color hoverTextColor = new Color32(0x11, 0x14, 0x19, 0xFF);

        private Button _button;
        private Image _image;
        private bool _pointerInside;
        private bool _showingHover;
        private Color _originalTextColor;

        private void Awake()
        {
            _button = GetComponent<Button>();
            _image = GetComponent<Image>();
        }

        public void OnPointerEnter(PointerEventData eventData)
        {
            _pointerInside = true;
            RefreshHover();
        }

        public void OnPointerExit(PointerEventData eventData) => ClearHover();

        private void OnDisable() => ClearHover();

        private void LateUpdate()
        {
            if (_pointerInside) RefreshHover();
        }

        private void RefreshHover()
        {
            SetHover(hoverSprite != null && _button.isActiveAndEnabled && _button.IsInteractable());
        }

        private void ClearHover()
        {
            _pointerInside = false;
            SetHover(false);
        }

        private void SetHover(bool show)
        {
            if (_showingHover == show) return;
            _showingHover = show;
            _image.overrideSprite = show ? hoverSprite : null;

            if (label == null) return;
            if (show) _originalTextColor = label.color;
            label.color = show ? hoverTextColor : _originalTextColor;
        }
    }
}
