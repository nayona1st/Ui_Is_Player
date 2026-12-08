using System;
using DG.Tweening;
using UnityEngine;
using UnityEngine.InputSystem;

namespace GGW.game._00.Codes
{
    public class Vent : MonoBehaviour
    {
        private static readonly int IsIn = Animator.StringToHash("IsIn");
        [SerializeField] private Vent targetVent;
        [SerializeField] private float cooltime = 2f;

        public event Action<Vent, Vent, IUseVentable> OnTeleported;

        private bool _canTeleport = true;
        private IUseVentable _currentUser;
        private Animator _animator;

        public bool CanUse => _canTeleport && targetVent != null;

        private void Awake()
        {
            _animator = GetComponent<Animator>();
        }

        private void Update()
        {
            if (Time.timeScale == 0f || !CanUse || _currentUser == null) return;

            if (Keyboard.current.eKey.wasPressedThisFrame)
            {
                UseCurrentVent();
            }
        }

        private void UseCurrentVent()
        {
            IUseVentable user = _currentUser;
            _currentUser = null;
            // 사용자가 즉시 순간이동하므로 출발 쪽 점유 상태를 여기서 해제한다.
            // (이후 OnTriggerExit2D 에서는 _currentUser 가 이미 비어 있어 해제되지 않음)
            _animator.SetBool(IsIn, false);
            
            user.UseVent(targetVent.transform);
            StartCooldown();

            if (targetVent.targetVent != null)
            {
                targetVent.StartCooldown();
            }
            OnTeleported?.Invoke(this, targetVent, user);
            _animator.SetBool(IsIn, false);
        }

        private void OnTriggerEnter2D(Collider2D other)
        {
            if (other.TryGetComponent(out IUseVentable useVent))
            {
                _currentUser = useVent;
                _animator.SetBool(IsIn, true);
            }
        }

        private void OnTriggerExit2D(Collider2D other)
        {
            if (!other.TryGetComponent(out IUseVentable useVent))
                return;

            // 순간이동으로 이미 사용자가 비워진 경우에도 점유 표시는 꺼 둔다.
            if (_currentUser == useVent || _currentUser == null)
            {
                _currentUser = null;
                _animator.SetBool(IsIn, false);
            }
        }

        public void StartCooldown()
        {
            _canTeleport = false;
            DOVirtual.DelayedCall(cooltime, () => _canTeleport = true)
                     .SetLink(gameObject);
        }
    }
}
