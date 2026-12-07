using System.Collections.Generic;
using UnityEngine;
using UnityEngine.Rendering;

namespace PSW._01.Code.BlockSystem
{
    // 벽이 움직일 수 있는 칸들의 바깥 테두리를 빛나는 선(메시)으로 그린다.
    public class WallRangeOutline
    {
        private const string OutlineName = "Wall Range Outline";

        // 테두리 선의 단면 (거리는 칸의 짧은 변 길이에 대한 비율, 바깥으로 갈수록 투명해진다)
        private static readonly (float distance, Color32 color)[] Stroke =
        {
            (-0.065f, new Color32(255, 200, 24, 0)),
            (-0.023f, new Color32(255, 216, 36, 85)),
            (-0.013f, new Color32(255, 235, 76, 250)),
            ( 0.013f, new Color32(255, 235, 76, 250)),
            ( 0.023f, new Color32(255, 216, 36, 85)),
            ( 0.065f, new Color32(255, 200, 24, 0))
        };

        private static readonly Vector3Int[] Neighbors =
            { Vector3Int.down, Vector3Int.right, Vector3Int.up, Vector3Int.left };

        private readonly BlockSnapper _grid;
        private readonly MeshRenderer _renderer;
        private readonly Mesh _mesh;

        private readonly HashSet<Vector3Int> _cells = new();
        private readonly List<Vector3> _vertices = new();
        private readonly List<Color32> _colors = new();
        private readonly List<int> _triangles = new();

        public WallRangeOutline(BlockShape owner)
        {
            _grid = owner.Snapper;
            _mesh = new Mesh { name = OutlineName };

            var outline = new GameObject(OutlineName) { layer = owner.gameObject.layer };
            outline.transform.SetParent(_grid.transform, false);
            outline.AddComponent<MeshFilter>().sharedMesh = _mesh;

            _renderer = outline.AddComponent<MeshRenderer>();
            InitRenderer(owner);
        }

        private void InitRenderer(BlockShape owner)
        {
            // UI 기본 머티리얼은 텍스처나 2D 조명 없이 버텍스 색만 섞어서 그려준다.
            _renderer.sharedMaterial = Canvas.GetDefaultCanvasMaterial();
            _renderer.shadowCastingMode = ShadowCastingMode.Off;
            _renderer.receiveShadows = false;

            // 벽 스프라이트보다 한 칸 위에 그린다.
            SpriteRenderer sprite = owner.GetComponentInChildren<SpriteRenderer>();
            _renderer.sortingLayerID = sprite != null ? sprite.sortingLayerID : 0;
            _renderer.sortingOrder = (sprite != null ? sprite.sortingOrder : 0) + 1;
            _renderer.enabled = false;
        }

        public void Show(HashSet<Vector3Int> cells)
        {
            if (cells.Count == 0)
            {
                Hide();
                return;
            }

            // 칸 구성이 바뀌었을 때만 메시를 다시 만든다.
            if (!_cells.SetEquals(cells))
            {
                _cells.Clear();
                _cells.UnionWith(cells);
                Rebuild();
            }

            _renderer.enabled = true;
        }

        public void Hide()
        {
            if (_renderer != null)
                _renderer.enabled = false;
        }

        public void Dispose()
        {
            if (_renderer != null)
                Object.Destroy(_renderer.gameObject);

            Object.Destroy(_mesh);
        }

        private void Rebuild()
        {
            _vertices.Clear();
            _colors.Clear();
            _triangles.Clear();

            Transform gridTrm = _grid.transform;
            Vector3 origin = _grid.GetCenter(Vector3Int.zero);
            Vector3 stepX = gridTrm.InverseTransformVector(_grid.GetCenter(Vector3Int.right) - origin);
            Vector3 stepY = gridTrm.InverseTransformVector(_grid.GetCenter(Vector3Int.up) - origin);
            float cellSize = Mathf.Min(stepX.magnitude, stepY.magnitude);

            foreach (Vector3Int cell in _cells)
            {
                Vector3 center = gridTrm.InverseTransformPoint(_grid.GetCenter(cell));
                AddCellEdges(cell, center, stepX, stepY, cellSize);
            }

            _mesh.Clear();
            _mesh.SetVertices(_vertices);
            _mesh.SetColors(_colors);
            _mesh.SetTriangles(_triangles, 0);
        }

        // 옆 칸이 범위 밖인 변에만 테두리를 그린다.
        private void AddCellEdges(Vector3Int cell, Vector3 center, Vector3 stepX, Vector3 stepY, float cellSize)
        {
            foreach (Vector3Int outside in Neighbors)
            {
                if (_cells.Contains(cell + outside)) continue;

                var along = new Vector3Int(-outside.y, outside.x, 0);
                Vector3 normal = stepX * outside.x + stepY * outside.y;
                Vector3 tangent = stepX * along.x + stepY * along.y;

                Vector3 middle = center + normal * 0.5f;
                Vector3 start = middle - tangent * 0.5f;
                Vector3 end = middle + tangent * 0.5f;

                Vector3 sideways = tangent.normalized;
                Vector3 outward = normal.normalized;
                Vector3 startJoin = outward - sideways * Join(cell, outside, -along);
                Vector3 endJoin = outward + sideways * Join(cell, outside, along);

                AddEdge(start, end, startJoin, endJoin, cellSize);
            }
        }

        // 꺾이는 모서리는 대각선으로, 곧게 이어지는 변은 수직으로 이어 붙인다.
        private int Join(Vector3Int cell, Vector3Int outside, Vector3Int along)
        {
            if (!_cells.Contains(cell + along)) return 1;

            return _cells.Contains(cell + along + outside) ? -1 : 0;
        }

        private void AddEdge(Vector3 start, Vector3 end, Vector3 startJoin, Vector3 endJoin, float cellSize)
        {
            int first = _vertices.Count;

            foreach (var band in Stroke)
            {
                float offset = band.distance * cellSize;
                _vertices.Add(start + startJoin * offset);
                _vertices.Add(end + endJoin * offset);
                _colors.Add(band.color);
                _colors.Add(band.color);
            }

            // 이웃한 두 단면 사이를 사각형(삼각형 2개)으로 채운다.
            for (int i = first; i < _vertices.Count - 2; i += 2)
            {
                _triangles.Add(i);
                _triangles.Add(i + 1);
                _triangles.Add(i + 2);

                _triangles.Add(i + 2);
                _triangles.Add(i + 1);
                _triangles.Add(i + 3);
            }
        }
    }
}
