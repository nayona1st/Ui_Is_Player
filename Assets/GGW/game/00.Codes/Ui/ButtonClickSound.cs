using System;
using _LumenLib.ServiceLocator;
using _LumenLib.SoundSystem.Runtime;
using UnityEngine;
using UnityEngine.UI;

namespace GGW.game._00.Codes.Ui
{
    public class ButtonClickSound : MonoBehaviour
    {
        [SerializeField] private SoundClipSO sound;
        private Button _button;

        private void Awake() => _button = GetComponent<Button>();

        private void Start() => _button.onClick.AddListener(ButtonSound);
        

        private void ButtonSound()
        {
            IAudioService service;
            try
            {
                service = ServiceLocator.GetRequired<IAudioService>();
            }
            catch (InvalidOperationException exception)
            {
                Debug.LogWarning($"클릭음을 재생할 수 없습니다. {exception.Message}", this);
                return;
            }

            service.PlaySfx(sound);
        }
    }
}
