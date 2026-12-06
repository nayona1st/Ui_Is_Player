using System;
using _LumenLib.ServiceLocator;
using _LumenLib.SoundSystem.Runtime;
using UnityEngine;
using UnityEngine.InputSystem;
using UnityEngine.UI;

namespace GGW.game._00.Codes
{
    public class UiManager : MonoBehaviour
    {
        public static UiManager Instance;
        
        [Header("settingPanel")]
        [SerializeField] private GameObject settingPanel;
        [Header("Main BTNs")] 
        [SerializeField] private Image[] selectedImages;
        [Header("Parts")]
        [SerializeField] private GameObject soundPart;
        [SerializeField] private GameObject gamePart;
        [SerializeField] private GameObject mainMenuPart;
        private bool _isOpen;

        private void Awake()
        {
            if (Instance != null)
            {
                Destroy(gameObject);
            }
            try
            {
                Instance = this;
            }
            catch (NullReferenceException e)
            {
                Debug.Log(e.Message);
                throw;
            }
            catch (Exception a)
            {
                Debug.Log(a.Message);
                throw;
            }
            DontDestroyOnLoad(gameObject);
            DontDestroyOnLoad(settingPanel);
            
        }

        private void Start()
        {
            foreach (var t in selectedImages)
            {
                t.enabled = false;
            }
        }

        private void Update()
        {
            if (Keyboard.current.escapeKey.wasPressedThisFrame)
            {
                OnOffPanel();
            }
        }

        public void OnOffPanel()
        {
            _isOpen = !_isOpen;
            switch (_isOpen)
            {
                case true:
                    Open();
                    break;
                case false:
                    Close();
                    break;
            }
        }

        private void Open()
        {
            settingPanel.SetActive(true);
            
        }
        private void Close()
        {
            settingPanel.SetActive(false);
        }

        public void OnSound()
        {
            SelectTap(0);
            soundPart.SetActive(true);
            gamePart.SetActive(false); 
            mainMenuPart.SetActive(false);
        }
        public void OnGame()
        {
            SelectTap(1);
            soundPart.SetActive(false);
            gamePart.SetActive(true); 
            mainMenuPart.SetActive(false);
        }
        public void OnMainMenu()
        {
            SelectTap(2);
            soundPart.SetActive(false);
            gamePart.SetActive(false); 
            mainMenuPart.SetActive(true);
        }

        private void SelectTap(int index)
        {
            for (int i = 0; i < selectedImages.Length; i++)
            {
                selectedImages[i].enabled = (i == index);
            }
        }

       
    }
}