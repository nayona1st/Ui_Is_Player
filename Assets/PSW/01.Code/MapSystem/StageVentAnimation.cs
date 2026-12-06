using GGW.game._00.Codes;
using UnityEngine;

namespace PSW._01.Code.MapSystem
{
    [DisallowMultipleComponent, RequireComponent(typeof(Vent), typeof(Animator))]
    public sealed class StageVentAnimation : MonoBehaviour
    {
        private static readonly int IsIn = Animator.StringToHash("IsIn");
        private Vent _vent;
        private Animator _animator;

        private void Awake()
        {
            _vent = GetComponent<Vent>();
            _animator = GetComponent<Animator>();
        }

        private void OnEnable() => _vent.OnTeleported += CloseSourceVent;
        private void OnDisable() => _vent.OnTeleported -= CloseSourceVent;

        private void CloseSourceVent(Vent source, Vent destination, IUseVentable user)
        {
            // Vent clears its occupant before teleporting, so its normal exit handler skips this reset.
            _animator.SetBool(IsIn, false);
        }
    }
}
