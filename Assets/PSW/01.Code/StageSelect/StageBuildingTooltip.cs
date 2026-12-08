using NKY.Script.Manager;
using PSW._01.Code.CoreSystem;
using TMPro;
using UnityEngine;
using UnityEngine.InputSystem;
using UnityEngine.UI;

namespace PSW._01.Code.StageSelect
{
    [RequireComponent(typeof(CanvasGroup))]
    [DefaultExecutionOrder(-100)]
    public class StageBuildingTooltip : MonoBehaviour
    {
        private const string StageScenePrefix = "Stage ";
        private const string StartText = "시작하기";
        private const string LockedText = "잠김";
        private const string MoveText = "이동하기";
        private const string EndingTitle = "엔딩으로";
        private const float PanelGap = 1f;

        [SerializeField] private TMP_Text stageName;
        [SerializeField] private TMP_Text stageDescription;
        [SerializeField] private Button startButton;
        [SerializeField] private TMP_Text startButtonLabel;

        private CanvasGroup _group;
        private int _selectedStageNumber;
        private bool _isEndingSelected;

        private RectTransform Panel => (RectTransform)transform;

        private void Awake()
        {
            _group = GetComponent<CanvasGroup>();
        }

        private void OnEnable()
        {
            _group.alpha = 1f;
        }

        private void Update()
        {
            Mouse mouse = Mouse.current;
            if (mouse == null) return;

            if (mouse.leftButton.wasPressedThisFrame && !IsInsidePanel(mouse.position.ReadValue()))
            {
                gameObject.SetActive(false);
                return;
            }

            float alpha = mouse.leftButton.isPressed ? 0f : 1f;
            if (_group.alpha != alpha)
                _group.alpha = alpha;
        }

        public void Show(int number, string description, Vector2 screenPos)
        {
            _selectedStageNumber = number;
            _isEndingSelected = false;

            bool canStart = CanLoadStage(number);
            SetStartButton(canStart, canStart ? StartText : LockedText);

            stageName.SetText("Stage {0}", number);
            stageDescription.text = description;

            ShowPanel(screenPos);
        }

        public void ShowEnding(Vector2 screenPos)
        {
            _isEndingSelected = true;

            LevelManager levelManager = LevelManager.Instance;
            SetStartButton(levelManager != null && levelManager.CanLoadEnding(), MoveText);

            stageName.text = EndingTitle;
            stageDescription.text = string.Empty;

            ShowPanel(screenPos);
        }

        public void StartSelectedStage()
        {
            if (!startButton.interactable) return;

            startButton.interactable = false;

            if (_isEndingSelected)
                LevelManager.Instance.LoadEnding();
            else
                LevelManager.Instance.LoadStage(_selectedStageNumber - 1);
        }

        private void ShowPanel(Vector2 screenPos)
        {
            PositionPanel(screenPos);
            gameObject.SetActive(true);
        }

        private void SetStartButton(bool interactable, string label)
        {
            startButton.interactable = interactable;
            startButtonLabel.text = label;
        }

        private static bool CanLoadStage(int number)
        {
            if (!SaveManager.IsStageUnlocked(number) || LevelManager.Instance == null) return false;

            return Application.CanStreamedLevelBeLoaded(StageScenePrefix + number);
        }

        private bool IsInsidePanel(Vector2 screenPos)
        {
            return RectTransformUtility.RectangleContainsScreenPoint(Panel, screenPos);
        }

        private void PositionPanel(Vector2 screenPos)
        {
            var overlay = (RectTransform)Panel.parent;
            RectTransformUtility.ScreenPointToLocalPointInRectangle(overlay, screenPos, null, out Vector2 point);

            Rect bounds = overlay.rect;
            Vector2 half = Panel.rect.size * 0.5f;

            float side = point.x + Panel.rect.width <= bounds.xMax ? 1f : -1f;
            float x = Mathf.Clamp(point.x + side * (half.x + PanelGap), bounds.xMin + half.x, bounds.xMax - half.x);
            float y = Mathf.Clamp(point.y, bounds.yMin + half.y, bounds.yMax - half.y);

            Panel.localPosition = new Vector3(x, y, 0f);
        }
    }
}
