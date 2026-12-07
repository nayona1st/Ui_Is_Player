using PSW._01.Code.CoreSystem;
using UnityEngine;

namespace PSW._01.Code.StageSelect
{
    // 클리어한 스테이지와 다음에 깰 스테이지 건물에만 노란 테두리(글로우 자식 오브젝트)를 켠다.
    [RequireComponent(typeof(StageBuildingClick))]
    public class StageBuildingHighlight : MonoBehaviour
    {
        [SerializeField] private GameObject glowObject;

        private StageBuildingClick _building;

        private void Awake()
        {
            _building = GetComponent<StageBuildingClick>();
        }

        private void OnEnable()
        {
            SaveManager.OnClearDataChanged += HandleClearDataChanged;
            HandleClearDataChanged();
        }

        private void OnDisable()
        {
            SaveManager.OnClearDataChanged -= HandleClearDataChanged;
        }

        private void HandleClearDataChanged()
        {
            if (glowObject == null) return;

            int stage = _building.StageNumber;
            bool showGlow = SaveManager.IsStageCleared(stage) || SaveManager.IsNextStage(stage);
            glowObject.SetActive(showGlow);
        }
    }
}
