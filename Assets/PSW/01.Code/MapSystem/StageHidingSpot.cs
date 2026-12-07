using NKY.Script.Agent;
using UnityEngine;
using UnityEngine.InputSystem;

namespace PSW._01.Code.MapSystem
{
    public sealed class StageHidingSpot : MonoBehaviour
    {
        [SerializeField] private Player player;
        [SerializeField] private SpriteRenderer visual;
        [SerializeField, Min(0f)] private float interactRange = 1.1f;

        private bool _occupied;

        private void Update()
        {
            if (Time.timeScale == 0f || Keyboard.current == null || !Keyboard.current.eKey.wasPressedThisFrame ||
                MinimapBlockEditor.IsEditing(gameObject.scene)) return;

            if (_occupied)
            {
                Leave();
                return;
            }

            if (player == null || !player.isActiveAndEnabled || visual == null ||
                Vector2.Distance(player.transform.position, transform.position) > interactRange) return;

            var movement = player.GetModule<MovementModule>();
            if (movement == null) return;

            movement.StopMovement();
            player.enabled = false;
            visual.forceRenderingOff = true;
            _occupied = true;
        }

        private void OnDisable()
        {
            if (_occupied) Leave();
        }

        private void Leave()
        {
            _occupied = false;
            if (visual != null) visual.forceRenderingOff = false;
            if (player != null) player.enabled = true;
        }
    }
}
