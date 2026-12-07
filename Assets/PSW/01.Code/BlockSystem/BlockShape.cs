using System;
using System.Collections.Generic;
using _LumenLib.ServiceLocator;
using PSW._01.Code.MapSystem;
using UnityEngine;
using UnityEngine.SceneManagement;
using UnityEngine.Serialization;

namespace PSW._01.Code.BlockSystem
{
    public enum WallType
    {
        Moving,
        Rotating
    }

    public enum MovementAxis
    {
        Horizontal,
        Vertical
    }

    [DisallowMultipleComponent, RequireComponent(typeof(Rigidbody2D))]
    public class BlockShape : MonoBehaviour
    {
        private const float RangeRefreshInterval = 0.1f;

        [SerializeField] private WallType wallType;
        [SerializeField] private MovementAxis movementAxis = MovementAxis.Horizontal;
        [SerializeField] private Vector2Int pivotCoordinate;
        [SerializeField] private BlockDataSO blockData;
        [SerializeField] private LayerMask whatIsBlock = Physics2D.DefaultRaycastLayers;
        [SerializeField] private ParticleSystem snapParticle;

        [FormerlySerializedAs("_blocks")]
        [SerializeField, HideInInspector] private List<BlockCell> blocks = new();

        public BlockDataSO BlockData => blockData;
        public IReadOnlyList<BlockCell> Cells => blocks;

        public BlockSnapper Snapper { get; private set; }
        public AbstractWall Wall { get; private set; }

        public bool BuildsCellsFromData => blockData != null && blockData.cells != null
                                           && !blocks.Exists(cell => cell != null && cell.transform != transform);

        public ContactFilter2D ObstacleFilter =>
            new() { useTriggers = true, useLayerMask = true, layerMask = whatIsBlock };

        private readonly HashSet<Vector3Int> _rangeCells = new();
        private BlockCell _pivotCell;
        private WallRangeOutline _rangeOutline;
        private bool _showRange;
        private float _nextRangeRefresh;

        private void OnValidate()
        {
            _pivotCell = null;
        }

        private void OnEnable()
        {
            MinimapBlockEditor.EditingChanged += HandleEditingChanged;
            HandleEditingChanged(gameObject.scene);
        }

        private void Start()
        {
            if (!TryInitSnapper()) return;

            Snapper.Snap(transform);

            InitCells();
            InitWall();
        }

        private void LateUpdate()
        {
            if (!_showRange || Wall == null || Time.unscaledTime < _nextRangeRefresh) return;

            _nextRangeRefresh = Time.unscaledTime + RangeRefreshInterval;
            RefreshRange();
        }

        private void OnDisable()
        {
            MinimapBlockEditor.EditingChanged -= HandleEditingChanged;
            _rangeOutline?.Hide();
            Wall?.Cancel();
        }

        private void OnDestroy()
        {
            _rangeOutline?.Dispose();
        }

        private void HandleEditingChanged(Scene scene)
        {
            if (scene != gameObject.scene) return;

            // 편집 모드일 때만 벽이 움직일 수 있는 범위를 보여준다.
            _showRange = MinimapBlockEditor.IsEditing(scene);
            _nextRangeRefresh = 0f;

            if (!_showRange)
                _rangeOutline?.Hide();
        }

        private void RefreshRange()
        {
            Physics2D.SyncTransforms();

            _rangeCells.Clear();
            Wall.CollectRangeCells(_rangeCells);

            _rangeOutline ??= new WallRangeOutline(this);
            _rangeOutline.Show(_rangeCells);
        }

        private bool TryInitSnapper()
        {
            try
            {
                Snapper = ServiceLocator.GetRequired<BlockSnapper>();
                return true;
            }
            catch (InvalidOperationException e)
            {
                // 씬에 BlockSnapper가 없으면 칸에 맞출 수 없으므로 이 벽은 끈다.
                Debug.LogError($"[BlockShape] {name}: {e.Message} 씬에 BlockSnapper(Grid)를 배치하세요.", this);
                enabled = false;
                return false;
            }
        }

        private void InitCells()
        {
            blocks.RemoveAll(cell => cell == null);

            if (BuildsCellsFromData)
            {
                Vector2 cellSize = Snapper.GetCellSize();
                foreach (var entry in blockData.cells)
                {
                    if (entry.cellPrefab != null)
                        blocks.Add(CreateCell(entry, cellSize));
                }
            }

            foreach (var cell in blocks)
            {
                Snapper.Snap(cell.transform);
            }
        }

        private void InitWall()
        {
            // 벽 종류에 따라 다른 자식 클래스를 만들지만, 사용하는 쪽은 AbstractWall로만 다룬다.
            if (wallType == WallType.Moving)
                Wall = new MovingWall(this, movementAxis);
            else
                Wall = new RotatingWall(this);
        }

        public BlockCell CreateCell(CellData entry, Vector2 cellSize)
        {
            BlockCell cell = Instantiate(entry.cellPrefab, transform);
            cell.transform.localPosition = Vector2.Scale(entry.cellPos, cellSize);

            bool useRotatingSprite = wallType == WallType.Rotating && entry.rotatingWallSprite != null;
            if (useRotatingSprite && cell.TryGetComponent(out SpriteRenderer spriteRenderer))
                spriteRenderer.sprite = entry.rotatingWallSprite;

            return cell;
        }

        public void SetCells(IEnumerable<BlockCell> cells)
        {
            blocks.Clear();
            blocks.AddRange(cells);
            _pivotCell = null;
        }

        public bool ContainsCell(BlockCell cell)
        {
            return blocks.Contains(cell);
        }

        public IEnumerable<(Vector2Int coordinate, BlockCell cell)> GetPlacedPivotCells(Vector2 cellSize)
        {
            foreach (var cell in blocks)
            {
                if (cell == null || !cell.TryGetComponent<Collider2D>(out _)) continue;

                Vector3 local = transform.InverseTransformPoint(cell.transform.position);
                Vector2Int coordinate = Vector2Int.RoundToInt(new Vector2(local.x / cellSize.x, local.y / cellSize.y));
                yield return (coordinate, cell);
            }
        }

        public BlockCell GetRotationPivot()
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

        public bool IsObstacle(Collider2D hit)
        {
            return !hit.transform.IsChildOf(transform);
        }

        public void FinishSnap()
        {
            Snapper.Snap(transform);
            Physics2D.SyncTransforms();

            if (snapParticle != null)
                snapParticle.Play();
        }
    }
}
