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
            if (_selectedWall != null && _selectedWall.Movement != null && _selectedWall.Movement.IsDragging)
                _selectedWall.Movement.Drag(MouseClass.GetScreenToWorldPos());
        }

        private void HandleMouseDown()
        {
            ClearSelection();
            Vector2 pointer = MouseClass.GetScreenToWorldPos();
            var filter = new ContactFilter2D { useTriggers = true, useLayerMask = true, layerMask = whatIsBlock };
            Physics2D.SyncTransforms();
            Physics2D.OverlapPoint(pointer, filter, _hits);
            foreach (var hit in _hits)
            {
                var cell = hit.GetComponentInParent<BlockCell>();
                if (cell == null) continue;
                var wall = cell.GetComponentInParent<BlockShape>();
                if (wall == null || !wall.isActiveAndEnabled || !wall.ContainsCell(cell)) continue;

                _selectedWall = wall;
                wall.Movement?.BeginDrag(pointer);
                ServiceLocator.Get<IAudioService>()?.PlaySfx(selectSound, 1);
                return;
            }
        }

        private void HandleMouseUp()
        {
            if (_selectedWall == null || _selectedWall.Movement == null) return;
            if (_selectedWall.Movement.EndDrag(MouseClass.GetScreenToWorldPos()))
                NotifyMapChanged();
            ClearSelection();
        }

        private void ClearSelection()
        {
            if (_selectedWall != null) _selectedWall.Movement?.CancelDrag();
            _selectedWall = null;
        }

        private void HandleRotate(int direction)
        {
            if (_selectedWall == null || !_selectedWall.isActiveAndEnabled || _selectedWall.Rotation == null) return;
            if (_selectedWall.Rotation.TryRotate(direction))
                NotifyMapChanged();
        }

        private void NotifyMapChanged()
        {
            if (evtChannel != null) evtChannel.RaiseEvent(BakeMapEvent.Instance);
        }
    }
}
