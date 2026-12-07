using UnityEngine;
using UnityEngine.UI;

namespace PSW._01.Code.CoreSystem
{
    // 설정창 GAME 탭의 저장/불러오기 버튼을 SaveManager와 연결한다.
    public class SaveLoadButtons : MonoBehaviour
    {
        [SerializeField] private Button saveButton;
        [SerializeField] private Button loadButton;

        private void OnEnable()
        {
            saveButton.onClick.AddListener(HandleSaveClick);
            loadButton.onClick.AddListener(HandleLoadClick);
        }

        private void OnDisable()
        {
            saveButton.onClick.RemoveListener(HandleSaveClick);
            loadButton.onClick.RemoveListener(HandleLoadClick);
        }

        private void HandleSaveClick()
        {
            SaveManager.SaveToFile();
        }

        private void HandleLoadClick()
        {
            SaveManager.LoadFromFile();
        }
    }
}
