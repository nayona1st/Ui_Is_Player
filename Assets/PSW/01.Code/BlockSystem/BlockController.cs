using System.Collections.Generic;
using _LumenLib.CoreSystem.EventChannelSystem.Runtime;
using _LumenLib.ServiceLocator;
using _LumenLib.SoundSystem.Runtime;
using NKY.Script.AStar.Grid;
using PSW._01.Code.CoreSystem;
using UnityEngine;

namespace PSW._01.Code.BlockSystem
{
    public class BlockController : MonoBehaviour
    {
        [SerializeField] private EventChannelSO evtChannel;
        [SerializeField] private MapInputSO input;
        [SerializeField] private LayerMask whatIsBlock;
        [SerializeField] private SoundClipSO selectSound;

        private readonly List<Collider2D> _hits = new();
        private BlockShape _selectedWall;

        // 선택한 벽이 이동 벽인지 회전 벽인지 몰라도 AbstractWall로 똑같이 다룬다.
        private AbstractWall SelectedWall => _selectedWall != null ? _selectedWall.Wall : null;

        private void OnEnable()
        {
            input.SetEnable();

            input.OnMouseDown += HandleMouseDown;
            input.OnMouseUp += HandleMouseUp;
            input.OnRotateInput += HandleRotate;
        }

        private void OnDisable()
        {
            input.OnMouseDown -= HandleMouseDown;
            input.OnMouseUp -= HandleMouseUp;
            input.OnRotateInput -= HandleRotate;

            input.SetDisable();
            ClearSelection();
        }

        private void Update()
        {
            if (SelectedWall != null && SelectedWall.IsDragging)
                SelectedWall.Drag(MouseClass.GetScreenToWorldPos());
        }

        private void HandleMouseDown()
        {
            ClearSelection();

            Vector2 pointer = MouseClass.GetScreenToWorldPos();
            if (!TryFindWall(pointer, out BlockShape wall)) return;

            _selectedWall = wall;
            SelectedWall?.BeginDrag(pointer);
            ServiceLocator.Get<IAudioService>()?.PlaySfx(selectSound, 1);
        }

        private void HandleMouseUp()
        {
            // 회전벽은 클릭 후에도 선택을 유지해 Q/E로 돌릴 수 있다.
            AbstractWall wall = SelectedWall;
            if (wall == null || !wall.IsDragging) return;

            if (wall.EndDrag(MouseClass.GetScreenToWorldPos()))
                NotifyMapChanged();

            ClearSelection();
        }

        private void HandleRotate(int direction)
        {
            if (SelectedWall == null || !_selectedWall.isActiveAndEnabled) return;

            if (SelectedWall.TryRotate(direction))
                NotifyMapChanged();
        }

        private bool TryFindWall(Vector2 pointer, out BlockShape wall)
        {
            var filter = new ContactFilter2D { useTriggers = true, useLayerMask = true, layerMask = whatIsBlock };

            Physics2D.SyncTransforms();
            Physics2D.OverlapPoint(pointer, filter, _hits);

            foreach (var hit in _hits)
            {
                var cell = hit.GetComponentInParent<BlockCell>();
                if (cell == null) continue;

                wall = cell.GetComponentInParent<BlockShape>();
                if (wall != null && wall.isActiveAndEnabled && wall.ContainsCell(cell))
                    return true;
            }

            wall = null;
            return false;
        }

        private void ClearSelection()
        {
            SelectedWall?.Cancel();

            _selectedWall = null;
        }

        private void NotifyMapChanged()
        {
            if (evtChannel != null)
                evtChannel.RaiseEvent(BakeMapEvent.Instance);
        }
    }
}
