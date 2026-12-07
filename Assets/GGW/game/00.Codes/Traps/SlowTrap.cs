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
      [Tooltip("일회용(isRecycle 꺼짐) 함정이 발동 후 파괴되기까지의 시간(초)")]
      [SerializeField, Min(0f)] private float destroyDelay = 2f;
      
      private Animator _animator;
      private bool _isTriggered;

      private void Awake()
      {
         _animator = GetComponent<Animator>();
      }

      protected override void OnTriggerEnter2D(Collider2D other)
      {
         if (_isTriggered)
            return;

         if((layerMask.value & (1 << other.gameObject.layer)) == 0) 
            return;
            
         if (OnTrapped(other.gameObject) && !isRecycle)
         {
            // 일회용 함정은 발동 후 일정 시간 뒤 제거한다. (애니메이션 이벤트에 의존하지 않음)
            _isTriggered = true;
            Destroy(gameObject, destroyDelay);
         }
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
      
      // 애니메이션 이벤트용. 파괴는 OnTriggerEnter2D 에서 destroyDelay 후 처리한다.
      public void OnTrapAnimationEnd()
      {
      }

      
   }
}
