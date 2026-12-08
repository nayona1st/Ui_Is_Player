using UnityEngine;
using UnityEngine.UI;

namespace PSW._01.Code.CoreSystem
{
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
