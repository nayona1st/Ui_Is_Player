using _LumenLib.ServiceLocator;
using UnityEngine;

namespace PSW._01.Code.BlockSystem
{
    [RequireComponent(typeof(Grid))]
    public class BlockSnapper : MonoBehaviour
    {
        private Grid _grid;

        private void Awake()
        {
            _grid = GetComponent<Grid>();
            ServiceLocator.Register<BlockSnapper>(this);
        }

        private void OnDestroy()
        {
            ServiceLocator.Unregister<BlockSnapper>(this);
        }

        public Vector3Int GetCell(Vector3 position)
        {
            return _grid.WorldToCell(position);
        }

        public Vector3 GetCenter(Vector3Int cell)
        {
            return _grid.GetCellCenterWorld(cell);
        }

        public Vector2 GetCellSize()
        {
            if (_grid == null)
                _grid = GetComponent<Grid>();

            return _grid.cellSize;
        }

        public void Snap(Transform target)
        {
            Vector3 center = GetCenter(GetCell(target.position));
            center.z = target.position.z;
            target.position = center;
        }
    }
}
