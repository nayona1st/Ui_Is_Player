using System;
using System.Collections.Generic;
using _LumenLib.ServiceLocator;
using _LumenLib.SoundSystem.Runtime;
using NKY.Script.Agent;
using PSW._01.Code.BlockSystem;
using UnityEngine;
using UnityEngine.InputSystem;
using UnityEngine.SceneManagement;
using UnityEngine.UI;

namespace PSW._01.Code.MapSystem
{
    [RequireComponent(typeof(Button), typeof(CanvasGroup))]
    public sealed class MinimapBlockEditor : MonoBehaviour
    {
        private static readonly List<MinimapBlockEditor> ActiveMinimaps = new();
        internal static event Action<Scene> EditingChanged;

        [SerializeField] private BlockController blockController;
        [SerializeField] private Player player;
        [SerializeField] private SoundClipSO openSound;
        [SerializeField, Min(0.01f)] private float duration = 0.4f;
        [Tooltip("Minimum zoom. Larger viewports automatically increase the scale.")]
        [SerializeField, Min(1f)] private float expandedScale = 3f;
        [SerializeField, Range(0.05f, 0.95f)] private float fadeStart = 0.55f;

        private Button _button;
        private CanvasGroup _group;
        private RectTransform _rect;
        private RectTransform _viewport;
        private Vector2 _compactPosition;
        private Vector3 _compactScale;
        private float _progress;
        private bool _opening;

        private void Awake()
        {
            _button = GetComponent<Button>();
            _group = GetComponent<CanvasGroup>();
            _rect = (RectTransform)transform;
            _viewport = (RectTransform)_rect.parent;
            _compactPosition = _rect.anchoredPosition;
            _compactScale = _rect.localScale;
        }

        private void OnEnable()
        {
            ActiveMinimaps.Add(this);
            _button.onClick.AddListener(Open);
            ApplyProgress();
        }

        private void OnDisable()
        {
            ActiveMinimaps.Remove(this);
            _button.onClick.RemoveListener(Open);
            SetTransition(false, 0f);
            ApplyProgress();
        }

        private bool Editing => _opening || _progress > 0f;

        private void SetTransition(bool opening, float progress)
        {
            bool wasEditing = Editing;
            _opening = opening;
            _progress = progress;
            if (Editing == wasEditing) return;

            var scene = gameObject.scene;
            if (player != null)
            {
                var movement = player.GetModule<MovementModule>();
                if (movement != null)
                {
                    if (IsEditing(scene)) movement.GameStop();
                    else movement.GameStart();
                }
            }
            EditingChanged?.Invoke(scene);
        }

        private void Open()
        {
            if (Time.timeScale == 0f) return;

            SetTransition(true, _progress);
        }

        private void Update()
        {
            if (Time.timeScale == 0f)
            {
                if (Editing)
                {
                    SetTransition(false, 0f);
                    ApplyProgress();
                }
                return;
            }

            var keyboard = Keyboard.current;
            if (keyboard != null)
            {
                if (keyboard.escapeKey.wasPressedThisFrame) SetTransition(false, _progress);
                else if (keyboard.mKey.wasPressedThisFrame)
                {
                    if (_opening) SetTransition(false, _progress);
                    else Open();
                }
            }

            float target = _opening ? 1f : 0f;
            if (_progress == target) return;

            SetTransition(_opening, Mathf.MoveTowards(_progress, target, Time.unscaledDeltaTime / duration));
            ApplyProgress();
        }

        private void ApplyProgress()
        {
            Rect viewport = _viewport.rect;
            Vector2 compactSize = Vector2.Scale(_rect.rect.size, _compactScale);
            float cover = Mathf.Max(viewport.width / compactSize.x, viewport.height / compactSize.y);
            // Overscan keeps the inset map image and its frame beyond all four edges before fading.
            float scaleAtFade = Mathf.Max(expandedScale, cover * 1.12f);
            float grow = Mathf.SmoothStep(0f, 1f, Mathf.InverseLerp(0f, fadeStart, _progress));
            float fade = Mathf.SmoothStep(0f, 1f, Mathf.InverseLerp(fadeStart, 1f, _progress));
            float scale = Mathf.Lerp(1f, scaleAtFade, grow) * Mathf.Lerp(1f, 1.1f, fade);
            _rect.localScale = _compactScale * scale;

            // anchoredPosition locates the bottom-right pivot, while the viewport targets the map's center.
            Vector2 anchorOrigin = (Vector2)_rect.localPosition - _rect.anchoredPosition;
            Vector2 centeredPivot = viewport.center - anchorOrigin - Vector2.Scale(_rect.rect.center, _rect.localScale);
            _rect.anchoredPosition = Vector2.Lerp(_compactPosition, centeredPivot, grow);
            _group.alpha = 1f - fade;
            _group.interactable = _group.blocksRaycasts = _progress == 0f;
            if (blockController != null) blockController.enabled = _progress == 1f;
        }

        public bool ConsumesPointer(Vector2 screenPosition)
        {
            return isActiveAndEnabled && (Editing ||
                RectTransformUtility.RectangleContainsScreenPoint(_rect, screenPosition));
        }

        internal static bool IsEditing(Scene scene)
        {
            foreach (var minimap in ActiveMinimaps)
                if (minimap.gameObject.scene == scene && minimap.Editing)
                    return true;
            return false;
        }

        public static bool BlocksPlayerClick(Scene scene, Vector2 screenPosition)
        {
            foreach (var minimap in ActiveMinimaps)
                if (minimap.gameObject.scene == scene && minimap.ConsumesPointer(screenPosition))
                    return true;
            return false;
        }
    }
}
