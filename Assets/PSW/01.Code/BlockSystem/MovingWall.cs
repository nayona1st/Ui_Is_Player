using System.Collections.Generic;
using UnityEngine;

namespace PSW._01.Code.BlockSystem
{
    internal sealed class MovingWall
    {
        private const int MaxOffset = 3;
        private const string PlayerTag = "Player";

        private readonly BlockShape _wall;
        private readonly Vector3Int _origin;
        private readonly Vector3Int _axisStep;
        private readonly List<RaycastHit2D> _hits = new();
        private readonly HashSet<Vector3Int> _occupied = new();
        private readonly List<GameObject> _players = new();
        private readonly List<Collider2D> _body = new();
        private readonly List<Collider2D> _overlaps = new();
        private Vector3 _dragStart;
        private Vector2 _pointerStart;

        internal bool IsDragging { get; private set; }

        internal MovingWall(BlockShape wall, MovementAxis movementAxis)
        {
            _wall = wall;
            _axisStep = movementAxis == MovementAxis.Vertical ? Vector3Int.up : Vector3Int.right;
            _origin = wall.Snapper.GetCell(wall.transform.position);
        }

        internal void BeginDrag(Vector2 pointer)
        {
            _dragStart = _wall.transform.position;
            _pointerStart = pointer;
            IsDragging = true;
        }

        internal void Drag(Vector2 pointer)
        {
            if (!IsDragging) return;
            Vector3 origin = _wall.Snapper.GetCenter(_origin);
            Vector2 step = _wall.Snapper.GetCenter(_origin + _axisStep) - origin;
            Vector2 fromOrigin = (Vector2)(_dragStart - origin) + (pointer - _pointerStart);
            float offset = Mathf.Clamp(Vector2.Dot(fromOrigin, step) / step.sqrMagnitude, -MaxOffset, MaxOffset);
            Vector2 target = (Vector2)origin + step * offset;
            target = LimitDragToOpenCells(target, step.magnitude);
            _wall.transform.position = new Vector3(target.x, target.y, _dragStart.z);
        }

        internal bool EndDrag(Vector2 pointer)
        {
            if (!IsDragging) return false;
            Drag(pointer);
            _wall.Snapper.Snap(_wall.transform);
            Physics2D.SyncTransforms();
            Vector2 travel = _wall.transform.position - _dragStart;
            if (travel.sqrMagnitude == 0f || CoversPlayerAtDestination())
            {
                CancelDrag();
                return false;
            }

            IsDragging = false;
            _wall.FinishSnap();
            return true;
        }

        private Vector2 LimitDragToOpenCells(Vector2 target, float cellLength)
        {
            Vector2 start = _dragStart;
            Vector2 travel = target - start;
            float distance = travel.magnitude;
            if (distance == 0f) return start;

            Vector2 direction = travel / distance;
            // Check through the next cell center so releasing a partial drag can always snap safely.
            float castDistance = Mathf.Ceil(distance / cellLength) * cellLength;
            Vector2 backToStart = start - (Vector2)_wall.transform.position;
            Physics2D.SyncTransforms();
            for (int i = 0; i < _wall.Cells.Count; i++)
            {
                var cell = _wall.Cells[i];
                if (!cell.TryGetFootprint(out var center, out var size, out float angle)) continue;
                // Shrink the test very slightly so a wall can slide flush along an adjacent row.
                float skin = BlockCell.GetQueryInset(size);
                Physics2D.BoxCast(center + backToStart, size - Vector2.one * (2f * skin), angle, direction,
                    _wall.ObstacleFilter, _hits, castDistance);
                foreach (var hit in _hits)
                {
                    if (!_wall.IsObstacle(hit.collider) || BelongsToPlayer(hit.collider)) continue;
                    float lastOpenCenter = Mathf.Floor(hit.distance / cellLength) * cellLength;
                    distance = Mathf.Min(distance, lastOpenCenter);
                }
            }
            return start + direction * distance;
        }

        private static bool BelongsToPlayer(Collider2D collider)
        {
            for (Transform owner = collider.transform; owner != null; owner = owner.parent)
            {
                if (owner.CompareTag(PlayerTag)) return true;
            }
            return false;
        }

        private bool CoversPlayerAtDestination()
        {
            _players.Clear();
            GameObject.FindGameObjectsWithTag(PlayerTag, _players);
            if (_players.Count == 0) return false;

            var grid = _wall.Snapper;
            _occupied.Clear();
            foreach (var cell in _wall.Cells)
                if (cell.TryGetFootprint(out var center, out _, out _))
                    _occupied.Add(grid.GetCell(center));

            Vector2 stepX = grid.GetCenter(_origin + Vector3Int.right) - grid.GetCenter(_origin);
            Vector2 stepY = grid.GetCenter(_origin + Vector3Int.up) - grid.GetCenter(_origin);
            Vector2 tileSize = new Vector2(stepX.magnitude, stepY.magnitude);
            float angle = Mathf.Atan2(stepX.y, stepX.x) * Mathf.Rad2Deg;
            foreach (var player in _players)
            {
                player.GetComponentsInChildren(false, _body);
                bool covered = false;
                foreach (var collider in _body)
                {
                    if (!collider.isActiveAndEnabled || collider.shapeCount == 0) continue;
                    covered = IsCoveredByWallCells(collider, tileSize, angle);
                    if (!covered) break;
                }
                if (covered) return true;
            }
            return false;
        }

        private bool IsCoveredByWallCells(Collider2D body, Vector2 tileSize, float angle)
        {
            var grid = _wall.Snapper;
            Bounds bounds = body.bounds;
            // Ignore edge-only contact when converting the player's bounds to grid coordinates.
            float epsilon = Mathf.Min(tileSize.x, tileSize.y) * 0.0001f;
            Vector2 margin = Vector2.Min(bounds.extents, Vector2.one * epsilon);
            Vector2 low = (Vector2)bounds.min + margin;
            Vector2 high = (Vector2)bounds.max - margin;
            var a = grid.GetCell(low);
            var b = grid.GetCell(high);
            var c = grid.GetCell(new Vector2(low.x, high.y));
            var d = grid.GetCell(new Vector2(high.x, low.y));
            var min = Vector3Int.Min(Vector3Int.Min(a, b), Vector3Int.Min(c, d));
            var max = Vector3Int.Max(Vector3Int.Max(a, b), Vector3Int.Max(c, d));
            var filter = new ContactFilter2D { useTriggers = true };
            filter.SetLayerMask(1 << body.gameObject.layer);
            for (int y = min.y; y <= max.y; y++)
            for (int x = min.x; x <= max.x; x++)
            {
                var cell = new Vector3Int(x, y, min.z);
                if (_occupied.Contains(cell)) continue;
                // Test the actual collider so empty corners of its bounds do not count as exposed.
                Physics2D.OverlapBox(grid.GetCenter(cell), tileSize - Vector2.one * (2f * epsilon),
                    angle, filter, _overlaps);
                if (_overlaps.Contains(body)) return false;
            }
            return true;
        }

        internal void CancelDrag()
        {
            if (!IsDragging) return;
            IsDragging = false;
            _wall.transform.position = _dragStart;
            Physics2D.SyncTransforms();
        }
    }
}
