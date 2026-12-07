using System.Collections.Generic;
using UnityEngine;

namespace PSW._01.Code.BlockSystem
{
    // 이동 벽과 회전 벽의 공통 부분을 모은 추상 클래스
    // 시작 위치 저장 → 목표 위치로 옮기기 → 놓을 수 있는지 검사 → 실패하면 되돌리기 흐름을 공유한다.
    public abstract class AbstractWall
    {
        protected readonly BlockShape _wall;

        private Vector3 _startPosition;
        private Quaternion _startRotation;

        public virtual bool IsDragging => false;

        protected Vector3 StartPosition => _startPosition;

        protected AbstractWall(BlockShape wall)
        {
            _wall = wall;
        }

        // 입력 처리는 필요한 벽만 재정의한다. (기본은 아무것도 하지 않음)
        public virtual void BeginDrag(Vector2 pointer) { }
        public virtual void Drag(Vector2 pointer) { }
        public virtual bool EndDrag(Vector2 pointer) => false;
        public virtual bool TryRotate(int direction) => false;
        public virtual void Cancel() { }

        // 편집 모드에서 이 벽이 갈 수 있는 모든 칸을 cells에 모은다. (범위 표시용)
        public abstract void CollectRangeCells(HashSet<Vector3Int> cells);

        // 목표 위치에 벽을 놓을 수 있는지는 벽마다 다르게 검사한다.
        protected abstract bool CanPlaceAtDestination();

        protected void SaveStartPose()
        {
            _wall.transform.GetPositionAndRotation(out _startPosition, out _startRotation);
        }

        protected void RestoreStartPose()
        {
            _wall.transform.SetPositionAndRotation(_startPosition, _startRotation);
            Physics2D.SyncTransforms();
        }

        protected bool TryPlaceAtDestination()
        {
            _wall.Snapper.Snap(_wall.transform);
            Physics2D.SyncTransforms();

            if (!CanPlaceAtDestination())
            {
                RestoreStartPose();
                return false;
            }

            _wall.FinishSnap();
            return true;
        }

        // 셀 크기보다 아주 살짝 작은 검사 크기 (딱 붙어 있는 옆 벽은 충돌로 치지 않기 위해)
        protected static Vector2 GetInnerSize(Vector2 size)
        {
            return size - Vector2.one * (2f * BlockCell.GetQueryInset(size));
        }
    }
}
