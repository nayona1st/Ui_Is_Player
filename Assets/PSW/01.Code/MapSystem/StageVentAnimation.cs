using GGW.game._00.Codes;
using UnityEngine;

namespace PSW._01.Code.MapSystem
{
    [DisallowMultipleComponent, RequireComponent(typeof(Vent), typeof(Animator))]
    public class StageVentAnimation : MonoBehaviour
    {
        private static readonly int IsInHash = Animator.StringToHash("IsIn");

        private Vent _vent;
        private Animator _animator;

        private void Awake()
        {
            _vent = GetComponent<Vent>();
            _animator = GetComponent<Animator>();
        }

        private void OnEnable()
        {
            _vent.OnTeleported += HandleTeleported;
        }

        private void OnDisable()
        {
            _vent.OnTeleported -= HandleTeleported;
        }

        private void HandleTeleported(Vent source, Vent destination, IUseVentable user)
        {
            _animator.SetBool(IsInHash, false);
        }
    }
}
