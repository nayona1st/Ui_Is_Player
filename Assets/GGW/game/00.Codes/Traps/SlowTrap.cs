using System;
using System.Collections;
using _LumenLib.ServiceLocator;
using _LumenLib.SoundSystem.Runtime;
using DG.Tweening;
using UnityEngine;

namespace GGW.game._00.Codes.Traps
{
   public class SlowTrap : Trap
   {
      private static readonly int Trab = Animator.StringToHash("Trab");
      [SerializeField, Range(0f, 1f)] private float speedMultiplier;
      [SerializeField, Min(0f)] private float duration;
      [SerializeField] private SoundClipSO trabSound;
      
      private Animator _animator;

      private void Awake()
      {
         _animator = GetComponent<Animator>();
      }

      protected override void OnTriggerEnter2D(Collider2D other)
      {
         if((layerMask.value & (1 << other.gameObject.layer)) == 0) 
            return;
            
         OnTrapped(other.gameObject);
      }

      public override bool OnTrapped(GameObject target)
      {
         if (target.TryGetComponent(out ISlowable slowable))
         {
            _animator.SetTrigger(Trab);
            slowable.Slowed(speedMultiplier, duration);
            IAudioService audioService = ServiceLocator.Get<IAudioService>();
            audioService?.PlaySfx(trabSound);
            return true;
         }

         return false;
      }
      
      public void OnTrapAnimationEnd()
      {
         if (!isRecycle)
            Destroy(gameObject);
      }

      
   }
}
