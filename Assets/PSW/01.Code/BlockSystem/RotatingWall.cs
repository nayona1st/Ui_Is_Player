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

            Physics2D.SyncTransforms();
            Vector2 pivot = pivotCell.transform.position;
            float degrees = direction * 90f;
            foreach (var cell in _wall.Cells)
            {
                if (!cell.TryGetFootprint(out var center, out var size, out float angle)) continue;
                Vector2 offset = center - pivot;
                float radius = offset.magnitude + size.magnitude * 0.5f;
                float tolerance = Mathf.Min(size.x, size.y) * 0.001f;
                Vector2 innerSize = size - Vector2.one * (2f * tolerance);
                if (ArcHitsObstacle(pivot, offset, innerSize, angle, degrees * 0.5f, 45f, radius, tolerance))
                    return false;
            }

            _wall.transform.RotateAround(pivotCell.transform.position, Vector3.forward, degrees);
            _wall.FinishSnap();
            return true;
        }

        private bool ArcHitsObstacle(Vector2 pivot, Vector2 offset, Vector2 size, float startAngle,
            float midAngle, float halfAngle, float radius, float tolerance)
        {
            float radians = midAngle * Mathf.Deg2Rad;
            float cos = Mathf.Cos(radians);
            float sin = Mathf.Sin(radians);
            Vector2 center = pivot + new Vector2(cos * offset.x - sin * offset.y, sin * offset.x + cos * offset.y);
            float angle = startAngle + midAngle;

            // This enlarged midpoint box encloses every corner for the whole interval, including both endpoints.
            float maxTravel = 2f * radius * Mathf.Sin(halfAngle * Mathf.Deg2Rad * 0.5f);
            if (!OverlapsObstacle(center, size + Vector2.one * (2f * maxTravel), angle)) return false;
            // Once the enlargement fits inside the contact skin, even this outer box lies inside the physical cell.
            if (maxTravel <= tolerance * 0.5f || OverlapsObstacle(center, size, angle)) return true;

            float half = halfAngle * 0.5f;
            return ArcHitsObstacle(pivot, offset, size, startAngle, midAngle - half, half, radius, tolerance)
                || ArcHitsObstacle(pivot, offset, size, startAngle, midAngle + half, half, radius, tolerance);
        }

        private bool OverlapsObstacle(Vector2 center, Vector2 size, float angle)
        {
            Physics2D.OverlapBox(center, size, angle, _wall.ObstacleFilter, _hits);
            foreach (var hit in _hits)
            {
                if (_wall.IsObstacle(hit)) return true;
            }
            return false;
        }
    }
}
