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
            if (other.TryGetComponent(out IUseVentable useVent) && _currentUser == useVent)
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
