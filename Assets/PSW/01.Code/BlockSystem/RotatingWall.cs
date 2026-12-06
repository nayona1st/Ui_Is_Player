using System.Collections.Generic;
using UnityEngine;

namespace PSW._01.Code.BlockSystem
{
    internal sealed class RotatingWall
    {
        private readonly BlockShape _wall;
        private readonly List<Collider2D> _hits = new();

        internal RotatingWall(BlockShape wall)
        {
            _wall = wall;
        }

        internal bool TryRotate(int direction)
        {
            if (direction != 1 && direction != -1) return false;
            var pivotCell = _wall.GetRotationPivot();
            if (pivotCell == null || !pivotCell.isActiveAndEnabled) return false;

            var wallTransform = _wall.transform;
            wallTransform.GetPositionAndRotation(out var startPosition, out var startRotation);
            wallTransform.RotateAround(pivotCell.transform.position, Vector3.forward, direction * 90f);
            _wall.Snapper.Snap(wallTransform);
            Physics2D.SyncTransforms();
            if (OverlapsObstacleAtDestination())
            {
                wallTransform.SetPositionAndRotation(startPosition, startRotation);
                Physics2D.SyncTransforms();
                return false;
            }

            _wall.FinishSnap();
            return true;
        }

        private bool OverlapsObstacleAtDestination()
        {
            foreach (var cell in _wall.Cells)
            {
                if (!cell.TryGetFootprint(out var center, out var size, out float angle)) continue;
                Vector2 innerSize = size - Vector2.one * (2f * BlockCell.GetQueryInset(size));
                Physics2D.OverlapBox(center, innerSize, angle, _wall.ObstacleFilter, _hits);
                foreach (var hit in _hits)
                    if (_wall.IsObstacle(hit)) return true;
            }
            return false;
        }
    }
}
