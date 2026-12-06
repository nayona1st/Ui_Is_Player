using _LumenLib.ServiceLocator;
using _LumenLib.SoundSystem.Runtime;
using UnityEngine;

namespace ALL
{
    /// <summary>
    /// Test 씬에서 Inspector로 지정한 BGM을 재생한다.
    /// SoundClipSO는 이 컴포넌트에만 연결하면 된다.
    /// </summary>
    [DisallowMultipleComponent]
    public sealed class TestSceneAudioPlayer : MonoBehaviour
    {
        [SerializeField] private SoundClipSO backgroundMusic;
        [SerializeField] private bool playOnStart = true;

        private void Start()
        {
            if (playOnStart)
                PlayBackgroundMusic();
        }

        public void PlayBackgroundMusic()
        {
            if (backgroundMusic == null)
                return;

            IAudioService audioService = ServiceLocator.Get<IAudioService>();
            audioService?.PlayBgm(backgroundMusic);
        }

        public void StopBackgroundMusic()
        {
            IAudioService audioService = ServiceLocator.Get<IAudioService>();
            audioService?.StopBgm();
        }
    }
}
