using System.Collections.Generic;
using _LumenLib.ServiceLocator;
using UnityEngine;
using UnityEngine.Serialization;

namespace PSW._01.Code.BlockSystem
{
    public enum WallType { Moving, Rotating }
    internal enum MovementAxis { Horizontal, Vertical }

    [DisallowMultipleComponent, RequireComponent(typeof(Rigidbody2D))]
    public class BlockShape : MonoBehaviour
    {
        [SerializeField] private WallType wallType;
        [SerializeField] private MovementAxis movementAxis = MovementAxis.Horizontal;
        [SerializeField] private Vector2Int pivotCoordinate;
        [SerializeField] private BlockDataSO blockData;
        [SerializeField] private LayerMask whatIsBlock = Physics2D.DefaultRaycastLayers;
        [SerializeField] private ParticleSystem snapParticle;
        [FormerlySerializedAs("blocks"), SerializeField, HideInInspector] private List<BlockCell> _blocks = new();
        private BlockCell _pivotCell;

        public BlockDataSO BlockData => blockData;
        public bool BuildsCellsFromData => blockData != null && blockData.cells != null
            && !_blocks.Exists(cell => cell != null && cell.transform != transform);
        internal IReadOnlyList<BlockCell> Cells => _blocks;
        internal BlockSnapper Snapper { get; private set; }
        internal MovingWall Movement { get; private set; }
        internal RotatingWall Rotation { get; private set; }
        internal ContactFilter2D ObstacleFilter => new() { useTriggers = true, useLayerMask = true, layerMask = whatIsBlock };

        public void SetCells(IEnumerable<BlockCell> cells)
        {
            _blocks.Clear();
            _blocks.AddRange(cells);
            _pivotCell = null;
        }

        public IEnumerable<(Vector2Int coordinate, BlockCell cell)> GetPlacedPivotCells(Vector2 cellSize)
        {
            foreach (var cell in _blocks)
            {
                if (cell == null || !cell.TryGetComponent<Collider2D>(out _)) continue;
                Vector3 local = transform.InverseTransformPoint(cell.transform.position);
                var coordinate = Vector2Int.RoundToInt(new Vector2(local.x / cellSize.x, local.y / cellSize.y));
                yield return (coordinate, cell);
            }
        }

        internal BlockCell GetRotationPivot()
        {
            if (_pivotCell != null) return _pivotCell;
            foreach (var placed in GetPlacedPivotCells(Snapper.GetCellSize()))
            {
                if (placed.coordinate != pivotCoordinate) continue;
                _pivotCell = placed.cell;
                break;
            }
            return _pivotCell;
        }

        private void OnValidate()
        {
            _pivotCell = null;
        }

        internal bool ContainsCell(BlockCell cell)
        {
            return _blocks.Contains(cell);
        }

        private void Start()
        {
            Snapper = ServiceLocator.Get<BlockSnapper>();
            Snapper.Snap(transform);
            
            _blocks.RemoveAll(cell => cell == null);
            if (BuildsCellsFromData)
            {
                foreach (var entry in blockData.cells)
                {
                    if (entry.cellPrefab != null) _blocks.Add(CreateCell(entry, Snapper.GetCellSize()));
                }
            }

            foreach (var cell in _blocks)
                Snapper.Snap(cell.transform);

            if (wallType == WallType.Moving)
                Movement = new MovingWall(this, movementAxis);
            else
                Rotation = new RotatingWall(this);
        }

        public BlockCell CreateCell(CellData entry, Vector2 cellSize)
        {
            var cell = Instantiate(entry.cellPrefab, transform);
            cell.transform.localPosition = Vector2.Scale(entry.cellPos, cellSize);
            if (wallType == WallType.Rotating && entry.rotatingWallSprite != null
                && cell.TryGetComponent<SpriteRenderer>(out var spriteRenderer))
                spriteRenderer.sprite = entry.rotatingWallSprite;
            return cell;
        }

        private void OnDisable()
        {
            Movement?.CancelDrag();
        }

        internal bool IsObstacle(Collider2D hit)
        {
            return !hit.transform.IsChildOf(transform);
        }

        internal void FinishSnap()
        {
            Snapper.Snap(transform);
            Physics2D.SyncTransforms();
            if (snapParticle != null) snapParticle.Play();
        }
    }
}
