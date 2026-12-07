using UnityEngine;
using UnityEngine.Audio;
using UnityEngine.UI;

namespace GGW.game._00.Codes.Ui
{
    [DisallowMultipleComponent]
    public sealed class AudioVolumeSettings : MonoBehaviour
    {
        private const string PreferencePrefix = "Audio.";
        private const string MasterVolume = "MasterVolume";
        private const string BgmVolume = "BGMVolume";
        private const string SfxVolume = "SFXVolume";
        private const float MinimumDecibels = -80f;
        private const float MinimumLinearVolume = 0.0001f;

        [SerializeField] private AudioMixer mixer;
        [SerializeField] private Slider masterSlider;
        [SerializeField] private Slider bgmSlider;
        [SerializeField] private Slider sfxSlider;

        private bool _subscribed;

        private void Start()
        {
            if (mixer == null || masterSlider == null || bgmSlider == null || sfxSlider == null)
            {
                Debug.LogError("[AudioVolumeSettings] Assign the mixer and all three volume sliders.", this);
                return;
            }

            RestoreVolume(masterSlider, MasterVolume);
            RestoreVolume(bgmSlider, BgmVolume);
            RestoreVolume(sfxSlider, SfxVolume);

            masterSlider.onValueChanged.AddListener(SetMasterVolume);
            bgmSlider.onValueChanged.AddListener(SetBgmVolume);
            sfxSlider.onValueChanged.AddListener(SetSfxVolume);
            _subscribed = true;
        }

        private void OnDestroy()
        {
            if (!_subscribed) return;

            masterSlider.onValueChanged.RemoveListener(SetMasterVolume);
            bgmSlider.onValueChanged.RemoveListener(SetBgmVolume);
            sfxSlider.onValueChanged.RemoveListener(SetSfxVolume);
        }

        private void RestoreVolume(Slider slider, string parameter)
        {
            if (!mixer.GetFloat(parameter, out float decibels))
            {
                Debug.LogError($"[AudioVolumeSettings] Mixer parameter '{parameter}' is not exposed.", this);
                return;
            }

            float defaultVolume = decibels <= MinimumDecibels ? 0f : Mathf.Pow(10f, decibels / 20f);
            float volume = Mathf.Clamp01(PlayerPrefs.GetFloat(PreferencePrefix + parameter, defaultVolume));
            slider.SetValueWithoutNotify(volume);
            ApplyVolume(parameter, volume);
        }

        private void SetMasterVolume(float volume) => SaveVolume(MasterVolume, volume);
        private void SetBgmVolume(float volume) => SaveVolume(BgmVolume, volume);
        private void SetSfxVolume(float volume) => SaveVolume(SfxVolume, volume);

        private void SaveVolume(string parameter, float volume)
        {
            if (ApplyVolume(parameter, volume))
                PlayerPrefs.SetFloat(PreferencePrefix + parameter, volume);
        }

        private bool ApplyVolume(string parameter, float volume)
        {
            float decibels = 20f * Mathf.Log10(Mathf.Max(volume, MinimumLinearVolume));
            if (mixer.SetFloat(parameter, decibels)) return true;

            Debug.LogError($"[AudioVolumeSettings] Could not set mixer parameter '{parameter}'.", this);
            return false;
        }
    }
}
