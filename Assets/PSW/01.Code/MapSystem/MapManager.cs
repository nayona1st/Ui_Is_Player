using PSW._01.Code.BlockSystem;
using PSW._01.Code.CoreSystem;
using UnityEngine;
using UnityEngine.Serialization;

namespace PSW._01.Code.MapSystem
{
    public class MapManager : MonoBehaviour
    {
        private const int ChunkCount = 3;

        [FormerlySerializedAs("Input")]
        [SerializeField] private MapInputSO input;
        [SerializeField] private LayerMask chunkLayerMask;
        [SerializeField] private GridPlacement chunkPrefab;
        [SerializeField] private Transform chunkParent;
        [SerializeField] private Grid grid;

        private GridPlacement _holdChunk;

        private void OnEnable()
        {
            input.SetEnable();

            input.OnMouseDown += HandleMouseDown;
            input.OnMouseUp += HandleMouseUp;
        }

        private void OnDisable()
        {
            input.OnMouseDown -= HandleMouseDown;
            input.OnMouseUp -= HandleMouseUp;

            input.SetDisable();
        }

        private void Start()
        {
            SpawnChunks();
        }

        private void Update()
        {
            if (_holdChunk == null) return;

            _holdChunk.transform.position = MouseClass.GetScreenToWorldPos();
        }

        private void SpawnChunks()
        {
            for (int x = 0; x < ChunkCount; x++)
            {
                for (int y = 0; y < ChunkCount; y++)
                {
                    GridPlacement chunk = Instantiate(chunkPrefab, chunkParent);
                    chunk.Init(grid);
                    chunk.Place(chunk.transform, new Vector2Int(x, y));
                }
            }
        }

        private void HandleMouseDown()
        {
            RaycastHit2D hit = Physics2D.Raycast(MouseClass.GetScreenToWorldPos(), Vector2.zero);
            if (hit.collider == null) return;

            _holdChunk = hit.collider.GetComponent<GridPlacement>();
        }

        private void HandleMouseUp()
        {
            if (_holdChunk == null) return;

            _holdChunk.Snap(_holdChunk.transform);
            _holdChunk = null;
        }
    }
}
