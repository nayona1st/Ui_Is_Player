using System.Collections.Generic;
using UnityEngine;

namespace PSW._01.Code.BlockSystem
{
    public class RotatingWall : AbstractWall
    {
        private const float RotateAngle = 90f;

        private readonly List<Collider2D> _hits = new();

        public RotatingWall(BlockShape wall) : base(wall)
        {
        }

        public override bool TryRotate(int direction)
        {
            if (direction != 1 && direction != -1) return false;

            BlockCell pivotCell = _wall.GetRotationPivot();
            if (pivotCell == null || !pivotCell.isActiveAndEnabled) return false;

            SaveStartPose();
            _wall.transform.RotateAround(pivotCell.transform.position, Vector3.forward, direction * RotateAngle);

            // 회전한 자리에 장애물이 있으면 원래대로 되돌린다.
            return TryPlaceAtDestination();
        }

        protected override bool CanPlaceAtDestination()
        {
            foreach (var cell in _wall.Cells)
            {
                if (!cell.TryGetFootprint(out Vector2 center, out Vector2 size, out float angle)) continue;

                Physics2D.OverlapBox(center, GetInnerSize(size), angle, _wall.ObstacleFilter, _hits);

                foreach (var hit in _hits)
                {
                    if (_wall.IsObstacle(hit)) return false;
                }
            }

            return true;
        }
    }
}
