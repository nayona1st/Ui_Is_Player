using NKY.Script.Manager;
using PSW._01.Code.CoreSystem;
using TMPro;
using UnityEngine;
using UnityEngine.InputSystem;
using UnityEngine.UI;

namespace PSW._01.Code.StageSelect
{
    // EventSystem이 손을 뗄 때 새 툴팁을 열기 전에, 누르는 순간 이전 툴팁을 먼저 닫도록 일찍 실행한다.
    [RequireComponent(typeof(CanvasGroup))]
    [DefaultExecutionOrder(-100)]
    public class StageBuildingTooltip : MonoBehaviour
    {
        private const string StageScenePrefix = "Stage ";
        private const string StartText = "시작하기";
        private const string LockedText = "잠김";
        private const string MoveText = "이동하기";
        private const string EndingTitle = "엔딩으로";
        // 패널과 클릭 위치 사이의 간격
        private const float PanelGap = 1f;

        [SerializeField] private TMP_Text stageName;
        [SerializeField] private TMP_Text stageDescription;
        [SerializeField] private Button startButton;
        [SerializeField] private TMP_Text startButtonLabel;

        private CanvasGroup _group;
        private int _selectedStageNumber;
        private bool _isEndingSelected;

        // Show()는 꺼진 상태(Awake 전)에서도 불리므로 캐싱하지 않고 바로 가져온다.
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

            // 패널 바깥을 누르면 닫는다.
            if (mouse.leftButton.wasPressedThisFrame && !IsInsidePanel(mouse.position.ReadValue()))
            {
                gameObject.SetActive(false);
                return;
            }

            // 패널 안의 버튼을 누르고 있는 동안에는 숨기지만, 버튼이 손 뗌을 받을 수 있게 비활성화하지는 않는다.
            float alpha = mouse.leftButton.isPressed ? 0f : 1f;
            if (_group.alpha != alpha)
                _group.alpha = alpha;
        }

        public void Show(int number, string description, Vector2 screenPos)
        {
            _selectedStageNumber = number;
            _isEndingSelected = false;

            // 툴팁은 어느 스테이지든 열리지만, 시작은 클리어한 스테이지와 다음 스테이지만 할 수 있다.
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

        // 시작 버튼의 OnClick에 연결되어 있다.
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

        // 이미 클리어한 스테이지는 재도전할 수 있다.
        private static bool CanLoadStage(int number)
        {
            if (!SaveManager.IsStageUnlocked(number) || LevelManager.Instance == null) return false;

            return Application.CanStreamedLevelBeLoaded(StageScenePrefix + number);
        }

        private bool IsInsidePanel(Vector2 screenPos)
        {
            return RectTransformUtility.RectangleContainsScreenPoint(Panel, screenPos);
        }

        // 클릭한 위치 옆에 패널을 띄우고, 화면 밖으로 나가지 않게 한다.
        private void PositionPanel(Vector2 screenPos)
        {
            var overlay = (RectTransform)Panel.parent;
            RectTransformUtility.ScreenPointToLocalPointInRectangle(overlay, screenPos, null, out Vector2 point);

            Rect bounds = overlay.rect;
            Vector2 half = Panel.rect.size * 0.5f;

            // 오른쪽에 공간이 없으면 왼쪽에 띄운다.
            float side = point.x + Panel.rect.width <= bounds.xMax ? 1f : -1f;
            float x = Mathf.Clamp(point.x + side * (half.x + PanelGap), bounds.xMin + half.x, bounds.xMax - half.x);
            float y = Mathf.Clamp(point.y, bounds.yMin + half.y, bounds.yMax - half.y);

            Panel.localPosition = new Vector3(x, y, 0f);
        }
    }
}
