using System;
using System.Collections.Generic;
using NKY.Script.Agent;
using PSW._01.Code.BlockSystem;
using UnityEngine;
using UnityEngine.InputSystem;
using UnityEngine.SceneManagement;
using UnityEngine.UI;

namespace PSW._01.Code.MapSystem
{
    [RequireComponent(typeof(Button), typeof(CanvasGroup))]
    public class MinimapBlockEditor : MonoBehaviour
    {
        private const float OverscanScale = 1.12f;
        private const float FadeExtraScale = 1.1f;

        private static readonly List<MinimapBlockEditor> ActiveMinimaps = new();

        public static event Action<Scene> EditingChanged;

        [SerializeField] private BlockController blockController;
        [SerializeField] private Player player;
        [SerializeField, Min(0.01f)] private float duration = 0.4f;
        [Tooltip("최소 확대 배율입니다. 화면이 크면 자동으로 더 커집니다.")]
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

        private bool Editing => _opening || _progress > 0f;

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

            HandleKeyboardInput();
            UpdateProgress();
        }

        private void HandleKeyboardInput()
        {
            Keyboard keyboard = Keyboard.current;
            if (keyboard == null) return;

            if (keyboard.escapeKey.wasPressedThisFrame)
            {
                SetTransition(false, _progress);
            }
            else if (keyboard.mKey.wasPressedThisFrame)
            {
                if (_opening)
                    SetTransition(false, _progress);
                else
                    Open();
            }
        }

        private void UpdateProgress()
        {
            float target = _opening ? 1f : 0f;
            if (_progress == target) return;

            float progress = Mathf.MoveTowards(_progress, target, Time.unscaledDeltaTime / duration);
            SetTransition(_opening, progress);
            ApplyProgress();
        }

        private void Open()
        {
            if (Time.timeScale == 0f) return;

            SetTransition(true, _progress);
        }

        private void SetTransition(bool opening, float progress)
        {
            bool wasEditing = Editing;
            _opening = opening;
            _progress = progress;
            if (Editing == wasEditing) return;

            Scene scene = gameObject.scene;
            SetPlayerMovement(!IsEditing(scene));
            EditingChanged?.Invoke(scene);
        }

        private void SetPlayerMovement(bool canMove)
        {
            if (player == null) return;

            var movement = player.GetModule<MovementModule>();
            if (movement == null) return;

            if (canMove)
                movement.GameStart();
            else
                movement.GameStop();
        }

        private void ApplyProgress()
        {
            Rect viewport = _viewport.rect;
            Vector2 compactSize = Vector2.Scale(_rect.rect.size, _compactScale);
            float cover = Mathf.Max(viewport.width / compactSize.x, viewport.height / compactSize.y);
            float scaleAtFade = Mathf.Max(expandedScale, cover * OverscanScale);

            float grow = Mathf.SmoothStep(0f, 1f, Mathf.InverseLerp(0f, fadeStart, _progress));
            float fade = Mathf.SmoothStep(0f, 1f, Mathf.InverseLerp(fadeStart, 1f, _progress));
            float scale = Mathf.Lerp(1f, scaleAtFade, grow) * Mathf.Lerp(1f, FadeExtraScale, fade);
            _rect.localScale = _compactScale * scale;

            Vector2 anchorOrigin = (Vector2)_rect.localPosition - _rect.anchoredPosition;
            Vector2 centeredPivot = viewport.center - anchorOrigin - Vector2.Scale(_rect.rect.center, _rect.localScale);
            _rect.anchoredPosition = Vector2.Lerp(_compactPosition, centeredPivot, grow);

            bool isClosed = _progress == 0f;
            _group.alpha = 1f - fade;
            _group.interactable = isClosed;
            _group.blocksRaycasts = isClosed;

            if (blockController != null)
                blockController.enabled = _progress == 1f;
        }

        public bool ConsumesPointer(Vector2 screenPosition)
        {
            if (!isActiveAndEnabled) return false;

            return Editing || RectTransformUtility.RectangleContainsScreenPoint(_rect, screenPosition);
        }

        public static bool IsEditing(Scene scene)
        {
            foreach (var minimap in ActiveMinimaps)
            {
                if (minimap.gameObject.scene == scene && minimap.Editing) return true;
            }

            return false;
        }

        public static bool BlocksPlayerClick(Scene scene, Vector2 screenPosition)
        {
            foreach (var minimap in ActiveMinimaps)
            {
                if (minimap.gameObject.scene == scene && minimap.ConsumesPointer(screenPosition)) return true;
            }

            return false;
        }
    }
}
