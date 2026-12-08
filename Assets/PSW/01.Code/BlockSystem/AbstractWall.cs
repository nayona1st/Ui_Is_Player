using System.Collections.Generic;
using UnityEngine;

namespace PSW._01.Code.BlockSystem
{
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

        public virtual void BeginDrag(Vector2 pointer) { }
        public virtual void Drag(Vector2 pointer) { }
        public virtual bool EndDrag(Vector2 pointer) => false;
        public virtual bool TryRotate(int direction) => false;
        public virtual void Cancel() { }

        public abstract void CollectRangeCells(HashSet<Vector3Int> cells);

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

        protected static Vector2 GetInnerSize(Vector2 size)
        {
            return size - Vector2.one * (2f * BlockCell.GetQueryInset(size));
        }
    }
}
