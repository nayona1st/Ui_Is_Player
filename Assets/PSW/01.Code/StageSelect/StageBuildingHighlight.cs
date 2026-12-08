using PSW._01.Code.CoreSystem;
using UnityEngine;

namespace PSW._01.Code.StageSelect
{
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

            glowObject.SetActive(SaveManager.IsStageUnlocked(_building.StageNumber));
        }
    }
}
