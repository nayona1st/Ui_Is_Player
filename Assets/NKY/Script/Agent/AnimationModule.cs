using System.Collections.Generic;
using _LumenLib.AnimatorSystem;
using _LumenLib.ModuleSystem;
using _LumenLib.ServiceLocator;
using _LumenLib.SoundSystem.Runtime;
using UnityEngine;

namespace NKY.Script.Agent
{
    public class AnimationModule : MonoModule
    {
        [SerializeField] private List<AnimationHashSO> animHashList;
        [SerializeField] private SoundClipSO walkSound;
        public Animator AnimCompo { get; private set; }
        public override void Initialize(ModuleOwner owner)
        {
            base.Initialize(owner);
            AnimCompo = owner.GetComponentInChildren<Animator>();
            if(AnimCompo == null)
                Debug.LogError($"not found Animator in {owner.name}");
        }

        public void SetAnimParm(string animName)
        {
            foreach (var hashData in animHashList)
            {
                if (hashData.HashName == animName)
                {
                    AnimCompo.Play(hashData.HashValue);
                }
            }
        }

        public void WalkSound()
        {
            IAudioService audioService = ServiceLocator.Get<IAudioService>();
            audioService?.PlaySfx(walkSound);
        }
    }
}
