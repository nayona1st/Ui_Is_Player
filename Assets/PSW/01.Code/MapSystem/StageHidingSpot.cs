using NKY.Script.Agent;
using UnityEngine;
using UnityEngine.InputSystem;

namespace PSW._01.Code.MapSystem
{
    public class StageHidingSpot : MonoBehaviour
    {
        [SerializeField] private Player player;
        [SerializeField] private SpriteRenderer visual;
        [SerializeField, Min(0f)] private float interactRange = 1.1f;

        private bool _occupied;

        private void Update()
        {
            if (!IsInteractPressed()) return;

            if (_occupied)
                Leave();
            else
                TryEnter();
        }

        private void OnDisable()
        {
            if (_occupied)
                Leave();
        }

        private bool IsInteractPressed()
        {
            if (Time.timeScale == 0f || MinimapBlockEditor.IsEditing(gameObject.scene)) return false;

            return Keyboard.current != null && Keyboard.current.eKey.wasPressedThisFrame;
        }

        private bool IsPlayerInRange()
        {
            if (player == null || !player.isActiveAndEnabled || visual == null) return false;

            return Vector2.Distance(player.transform.position, transform.position) <= interactRange;
        }

        private void TryEnter()
        {
            if (!IsPlayerInRange()) return;

            var movement = player.GetModule<MovementModule>();
            if (movement == null) return;

            movement.StopMovement();
            SetPlayerHidden(true);
            _occupied = true;
        }

        private void Leave()
        {
            _occupied = false;
            SetPlayerHidden(false);
        }

        // 숨으면 플레이어 조작을 막고 모습을 감춘다.
        private void SetPlayerHidden(bool hidden)
        {
            if (visual != null)
                visual.forceRenderingOff = hidden;

            if (player != null)
            {
                player.enabled = !hidden;
                player.IsHidden = hidden;
            }
        }
    }
}
