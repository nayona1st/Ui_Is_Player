using System;
using _LumenLib.CoreSystem.EventChannelSystem.Runtime;
using _LumenLib.ServiceLocator;
using _LumenLib.SoundSystem.Runtime;
using UnityEngine;
using UnityEngine.InputSystem;
using UnityEngine.UI;

namespace GGW.game._00.Codes
{
    public class UiEvent : GameEvent
    {
        
    }
    public class UiManager : MonoBehaviour
    {
        public static UiManager Instance;
        
        [Header("settingPanel")]
        [SerializeField] private GameObject settingPanel;
        [SerializeField] private CanvasGroup settingPanelCanvas;

        [Header("Main BTNs")] 
        [SerializeField] private Image[] selectedImages;
        [Header("Parts")]
        [SerializeField] private GameObject soundPart;
        [SerializeField] private GameObject gamePart;
        [SerializeField] private GameObject mainMenuPart;
        
        [Header("game")]
        [SerializeField] private CanvasGroup gameOverPanel;
        [SerializeField] private CanvasGroup gameClearPanel;

        [Header("Sound")] 
        [SerializeField] private SoundClipSO gameOverSound;
        [SerializeField] private SoundClipSO gameClearSound;
        
        [Header("event")]
        [SerializeField] private EventChannelSO gameOverEvent;
        [SerializeField] private EventChannelSO gameClearEvent;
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
            settingPanelCanvas.alpha = 0;
        }

        private void Start()
        {
            foreach (var t in selectedImages)
            {
                t.enabled = false;
            }

            gameOverPanel.alpha = 0;
            gameClearPanel.alpha = 0;
            
            gameOverEvent.AddListener<UiEvent>(GameOver);
            gameClearEvent.AddListener<UiEvent>(GameClear);
        }

        private void GameOver(UiEvent evt)
        {
            gameOverPanel.alpha = 1;
            IAudioService audioService = ServiceLocator.Get<IAudioService>();
            audioService?.PlaySfx(gameOverSound);
        }
        
        private void GameClear(UiEvent evt)
        {
            gameClearPanel.alpha = 1;
            IAudioService audioService = ServiceLocator.Get<IAudioService>();
            audioService?.PlaySfx(gameClearSound);
        }

        private void Update()
        {
            if (Time.timeScale > 0f && Keyboard.current != null && Keyboard.current.escapeKey.wasPressedThisFrame)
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
            settingPanelCanvas.alpha = 1;
            //settingPanel.SetActive(true);
            
        }
        private void Close()
        {
            settingPanelCanvas.alpha = 0;
            //settingPanel.SetActive(false);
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
