using UnityEngine;
using UnityEngine.InputSystem;

namespace PSW._01.Code.CoreSystem
{
    public static class MouseClass
    {
        public static Vector2 GetScreenPos()
        {
            return Mouse.current.position.ReadValue();
        }

        public static Vector2 GetScreenToWorldPos()
        {
            return Camera.main.ScreenToWorldPoint(GetScreenPos());
        }
    }
}
