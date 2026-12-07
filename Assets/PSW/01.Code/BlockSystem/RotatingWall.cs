using System.Collections.Generic;
using UnityEngine;

namespace PSW._01.Code.BlockSystem
{
    public class RotatingWall : AbstractWall
    {
        private const float RotateAngle = 90f;
        // 현재 자세를 빼고 나머지 세 방향(90, 180, 270도)
        private const int OtherPoseCount = 3;

        private readonly List<Collider2D> _hits = new();
        private readonly List<Vector3Int> _poseCells = new();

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

        public override void CollectRangeCells(HashSet<Vector3Int> cells)
        {
            // 지금 자세가 차지하는 칸은 항상 범위에 넣는다.
            Vector3 root = _wall.transform.position;
            TryAppendPose(cells, root, 0);

            BlockCell pivot = _wall.GetRotationPivot();
            if (pivot == null || !pivot.isActiveAndEnabled) return;

            // 막힌 자세를 건너뛸 수 없으므로 양쪽에서 차례로 90도씩 검사한다.
            Vector3 pivotOffset = pivot.transform.position - root;
            int reachableTurns = CollectTurns(cells, pivotOffset, 1, OtherPoseCount);
            if (reachableTurns < OtherPoseCount)
                CollectTurns(cells, pivotOffset, -1, OtherPoseCount - reachableTurns);
        }

        // direction 방향으로 90도씩 돌려 보면서 막히기 전까지의 자세를 모으고, 성공한 회전 수를 반환한다.
        private int CollectTurns(HashSet<Vector3Int> cells, Vector3 pivotOffset, int direction, int maxTurns)
        {
            Vector3 root = _wall.transform.position;
            Quaternion quarterTurn = Quaternion.AngleAxis(direction * RotateAngle, Vector3.forward);

            for (int turn = 1; turn <= maxTurns; turn++)
            {
                // 축 셀을 중심으로 돌렸을 때 벽 루트가 가는 위치를 칸 중심에 맞춘다.
                Vector3 nextOffset = quarterTurn * pivotOffset;
                Vector3 rotatedRoot = root + pivotOffset - nextOffset;
                root = _wall.Snapper.GetCenter(_wall.Snapper.GetCell(rotatedRoot));
                root.z = rotatedRoot.z;

                if (!TryAppendPose(cells, root, direction * turn)) return turn - 1;

                pivotOffset = nextOffset;
            }

            return maxTurns;
        }

        // root 위치에서 turns번 돌린 자세가 장애물에 막히지 않으면 그 칸들을 cells에 추가한다.
        private bool TryAppendPose(HashSet<Vector3Int> cells, Vector3 root, int turns)
        {
            _poseCells.Clear();
            float degrees = turns * RotateAngle;
            Quaternion rotation = Quaternion.AngleAxis(degrees, Vector3.forward);

            for (int i = 0; i < _wall.Cells.Count; i++)
            {
                BlockCell cell = _wall.Cells[i];
                if (!cell.TryGetFootprint(out Vector2 center, out Vector2 size, out float angle)) continue;

                Vector2 target = root + rotation * ((Vector3)center - _wall.transform.position);
                if (turns != 0 && HasObstacle(target, size, angle + degrees)) return false;

                _poseCells.Add(_wall.Snapper.GetCell(target));
            }

            cells.UnionWith(_poseCells);
            return true;
        }

        protected override bool CanPlaceAtDestination()
        {
            foreach (var cell in _wall.Cells)
            {
                if (!cell.TryGetFootprint(out Vector2 center, out Vector2 size, out float angle)) continue;

                if (HasObstacle(center, size, angle)) return false;
            }

            return true;
        }

        private bool HasObstacle(Vector2 center, Vector2 size, float angle)
        {
            Physics2D.OverlapBox(center, GetInnerSize(size), angle, _wall.ObstacleFilter, _hits);

            foreach (var hit in _hits)
            {
                if (_wall.IsObstacle(hit)) return true;
            }

            return false;
        }
    }
}
