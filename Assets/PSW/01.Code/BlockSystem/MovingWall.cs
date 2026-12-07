using System.Collections.Generic;
using UnityEngine;

namespace PSW._01.Code.BlockSystem
{
    public class MovingWall : AbstractWall
    {
        private const int MaxOffset = 3;
        private const string PlayerTag = "Player";

        public override bool IsDragging => _isDragging;

        private readonly Vector3Int _origin;
        private readonly Vector3Int _axisStep;

        private readonly List<RaycastHit2D> _hits = new();
        private readonly HashSet<Vector3Int> _occupied = new();
        private readonly List<GameObject> _players = new();
        private readonly List<Collider2D> _body = new();
        private readonly List<Collider2D> _overlaps = new();

        private Vector2 _pointerStart;
        private bool _isDragging;

        public MovingWall(BlockShape wall, MovementAxis movementAxis) : base(wall)
        {
            _axisStep = movementAxis == MovementAxis.Vertical ? Vector3Int.up : Vector3Int.right;
            _origin = wall.Snapper.GetCell(wall.transform.position);
        }

        public override void BeginDrag(Vector2 pointer)
        {
            SaveStartPose();
            _pointerStart = pointer;
            _isDragging = true;
        }

        public override void Drag(Vector2 pointer)
        {
            if (!_isDragging) return;

            Vector3 origin = _wall.Snapper.GetCenter(_origin);
            Vector2 step = _wall.Snapper.GetCenter(_origin + _axisStep) - origin;

            Vector2 fromOrigin = (Vector2)(StartPosition - origin) + (pointer - _pointerStart);
            float offset = Mathf.Clamp(Vector2.Dot(fromOrigin, step) / step.sqrMagnitude, -MaxOffset, MaxOffset);

            Vector2 target = (Vector2)origin + step * offset;
            Physics2D.SyncTransforms();
            target = LimitDragToOpenCells(StartPosition, target, step.magnitude);

            _wall.transform.position = new Vector3(target.x, target.y, StartPosition.z);
        }

        public override bool EndDrag(Vector2 pointer)
        {
            if (!_isDragging) return false;

            Drag(pointer);
            _isDragging = false;

            // 움직이지 않았거나 플레이어를 덮으면 원래 자리로 되돌린다.
            return TryPlaceAtDestination();
        }

        public override void Cancel()
        {
            if (!_isDragging) return;

            _isDragging = false;
            RestoreStartPose();
        }

        public override void CollectRangeCells(HashSet<Vector3Int> cells)
        {
            // 드래그 중이면 드래그를 시작한 자리 기준으로 범위를 계산한다.
            Vector2 start = _isDragging ? StartPosition : _wall.transform.position;
            Vector2 toStart = start - (Vector2)_wall.transform.position;
            AddOccupiedCells(toStart, cells);

            BlockSnapper grid = _wall.Snapper;
            Vector2 origin = grid.GetCenter(_origin);
            Vector2 step = (Vector2)grid.GetCenter(_origin + _axisStep) - origin;
            if (step.magnitude <= 0f) return;

            FindPlayers();
            CollectRangeInDirection(cells, start, toStart, origin, step, -1);
            CollectRangeInDirection(cells, start, toStart, origin, step, 1);
        }

        // 한 방향(-1 또는 1)으로 막히기 전까지 한 칸씩 가 보면서 놓을 수 있는 칸을 모은다.
        private void CollectRangeInDirection(HashSet<Vector3Int> cells, Vector2 start, Vector2 toStart,
            Vector2 origin, Vector2 step, int direction)
        {
            float cellLength = step.magnitude;
            Vector2 end = LimitDragToOpenCells(start, origin + direction * MaxOffset * step, cellLength);
            int openSteps = Mathf.RoundToInt(Vector2.Distance(start, end) / cellLength);

            for (int i = 1; i <= openSteps; i++)
            {
                Vector2 offset = toStart + direction * i * step;
                if (CanOccupyOffset(offset))
                    cells.UnionWith(_occupied);
            }
        }

        protected override bool CanPlaceAtDestination()
        {
            Vector2 travel = _wall.transform.position - StartPosition;
            if (travel.sqrMagnitude == 0f) return false;

            FindPlayers();
            return _players.Count == 0 || CanOccupyOffset(Vector2.zero);
        }

        private Vector2 LimitDragToOpenCells(Vector2 start, Vector2 target, float cellLength)
        {
            Vector2 travel = target - start;
            float distance = travel.magnitude;
            if (distance == 0f) return start;

            Vector2 direction = travel / distance;
            // 중간에 놓아도 항상 안전하게 스냅되도록 다음 칸 중심까지 검사한다.
            float castDistance = Mathf.Ceil(distance / cellLength) * cellLength;
            Vector2 backToStart = start - (Vector2)_wall.transform.position;

            // 드래그 중 매 프레임 호출되므로 foreach 대신 for를 써서 GC를 줄인다.
            for (int i = 0; i < _wall.Cells.Count; i++)
            {
                BlockCell cell = _wall.Cells[i];
                if (!cell.TryGetFootprint(out Vector2 center, out Vector2 size, out float angle)) continue;

                // 옆 줄에 딱 붙어서도 미끄러지듯 움직일 수 있게 검사 크기를 아주 살짝 줄인다.
                Physics2D.BoxCast(center + backToStart, GetInnerSize(size), angle, direction,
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

        private void FindPlayers()
        {
            _players.Clear();
            GameObject.FindGameObjectsWithTag(PlayerTag, _players);
        }

        // 벽을 offset만큼 옮겼을 때 플레이어를 덮지 않는지 검사한다. (차지하는 칸은 _occupied에 남는다)
        private bool CanOccupyOffset(Vector2 offset)
        {
            _occupied.Clear();
            AddOccupiedCells(offset, _occupied);
            if (_players.Count == 0) return true;

            BlockSnapper grid = _wall.Snapper;
            Vector2 stepX = grid.GetCenter(_origin + Vector3Int.right) - grid.GetCenter(_origin);
            Vector2 stepY = grid.GetCenter(_origin + Vector3Int.up) - grid.GetCenter(_origin);
            Vector2 tileSize = new Vector2(stepX.magnitude, stepY.magnitude);
            float angle = Mathf.Atan2(stepX.y, stepX.x) * Mathf.Rad2Deg;

            foreach (var player in _players)
            {
                if (IsPlayerCovered(player, tileSize, angle)) return false;
            }

            return true;
        }

        private void AddOccupiedCells(Vector2 offset, HashSet<Vector3Int> destination)
        {
            for (int i = 0; i < _wall.Cells.Count; i++)
            {
                BlockCell cell = _wall.Cells[i];
                if (cell.TryGetFootprint(out Vector2 center, out _, out _))
                    destination.Add(_wall.Snapper.GetCell(center + offset));
            }
        }

        private bool IsPlayerCovered(GameObject player, Vector2 tileSize, float angle)
        {
            player.GetComponentsInChildren(false, _body);

            bool covered = false;
            foreach (var collider in _body)
            {
                if (!collider.isActiveAndEnabled || collider.shapeCount == 0) continue;

                covered = IsCoveredByWallCells(collider, tileSize, angle);
                if (!covered) break;
            }

            return covered;
        }

        private bool IsCoveredByWallCells(Collider2D body, Vector2 tileSize, float angle)
        {
            BlockSnapper grid = _wall.Snapper;
            Bounds bounds = body.bounds;

            // 플레이어 영역을 칸 좌표로 바꿀 때 테두리만 닿은 칸은 무시한다.
            float epsilon = Mathf.Min(tileSize.x, tileSize.y) * 0.0001f;
            Vector2 margin = Vector2.Min(bounds.extents, Vector2.one * epsilon);
            Vector2 low = (Vector2)bounds.min + margin;
            Vector2 high = (Vector2)bounds.max - margin;

            Vector3Int a = grid.GetCell(low);
            Vector3Int b = grid.GetCell(high);
            Vector3Int c = grid.GetCell(new Vector2(low.x, high.y));
            Vector3Int d = grid.GetCell(new Vector2(high.x, low.y));
            Vector3Int min = Vector3Int.Min(Vector3Int.Min(a, b), Vector3Int.Min(c, d));
            Vector3Int max = Vector3Int.Max(Vector3Int.Max(a, b), Vector3Int.Max(c, d));

            var filter = new ContactFilter2D { useTriggers = true };
            filter.SetLayerMask(1 << body.gameObject.layer);
            Vector2 checkSize = tileSize - Vector2.one * (2f * epsilon);

            for (int y = min.y; y <= max.y; y++)
            {
                for (int x = min.x; x <= max.x; x++)
                {
                    var cell = new Vector3Int(x, y, min.z);
                    if (_occupied.Contains(cell)) continue;

                    // 영역의 빈 모서리까지 노출로 치지 않도록 실제 콜라이더와 겹치는지 검사한다.
                    Physics2D.OverlapBox(grid.GetCenter(cell), checkSize, angle, filter, _overlaps);
                    if (_overlaps.Contains(body)) return false;
                }
            }

            return true;
        }
    }
}
