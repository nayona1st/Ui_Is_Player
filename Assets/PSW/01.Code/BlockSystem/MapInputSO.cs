using System;
using UnityEngine;
using UnityEngine.InputSystem;

namespace PSW._01.Code.BlockSystem
{
    [CreateAssetMenu(fileName = "MiniMap Input", menuName = "So/Map/Input", order = 0)]
    public class MapInputSO : ScriptableObject, MapControls.IPlayerActions
    {
        public event Action<int> OnRotateInput;
        public event Action OnMouseDown;
        public event Action OnMouseUp;

        private MapControls _controls;
        private int _users;

        public void SetEnable()
        {
            if (++_users != 1) return;
            _controls = new MapControls();
            _controls.Player.SetCallbacks(this);
            _controls.Enable();
        }

        public void SetDisable()
        {
            if (_users == 0 || --_users != 0) return;
            _controls.Player.SetCallbacks(null);
            _controls.Disable();
            _controls.Dispose();
            _controls = null;
        }

        public void OnSelect(InputAction.CallbackContext context)
        {
            if (context.started) OnMouseDown?.Invoke();
            if (context.canceled) OnMouseUp?.Invoke();
        }

        public void OnRotate(InputAction.CallbackContext context)
        {
            if (!context.performed) return;
            float value = context.ReadValue<float>();
            if (value != 0f) OnRotateInput?.Invoke(value > 0f ? 1 : -1);
        }
    }
}
