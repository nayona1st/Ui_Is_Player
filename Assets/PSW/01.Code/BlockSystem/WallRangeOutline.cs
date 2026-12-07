using System.Collections.Generic;
using UnityEngine;
using UnityEngine.Rendering;

namespace PSW._01.Code.BlockSystem
{
    internal sealed class WallRangeOutline
    {
        // Distances are fractions of the shorter side of a grid cell.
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
            var outline = new GameObject("Wall Range Outline") { layer = owner.gameObject.layer };
            outline.transform.SetParent(_grid.transform, false);
            _mesh = new Mesh { name = "Wall Range Outline" };
            outline.AddComponent<MeshFilter>().sharedMesh = _mesh;
            _renderer = outline.AddComponent<MeshRenderer>();
            // The shared unlit UI material blends mesh vertex colors without a texture or 2D lights.
            _renderer.sharedMaterial = Canvas.GetDefaultCanvasMaterial();
            _renderer.shadowCastingMode = ShadowCastingMode.Off;
            _renderer.receiveShadows = false;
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
            if (_renderer != null) _renderer.enabled = false;
        }

        public void Dispose()
        {
            if (_renderer != null) Object.Destroy(_renderer.gameObject);
            Object.Destroy(_mesh);
        }

        private void Rebuild()
        {
            _vertices.Clear();
            _colors.Clear();
            _triangles.Clear();
            Transform gridTransform = _grid.transform;
            Vector3 origin = _grid.GetCenter(Vector3Int.zero);
            Vector3 stepX = gridTransform.InverseTransformVector(_grid.GetCenter(Vector3Int.right) - origin);
            Vector3 stepY = gridTransform.InverseTransformVector(_grid.GetCenter(Vector3Int.up) - origin);
            float cellSize = Mathf.Min(stepX.magnitude, stepY.magnitude);

            foreach (Vector3Int cell in _cells)
            {
                Vector3 center = gridTransform.InverseTransformPoint(_grid.GetCenter(cell));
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
                    AddEdge(start, end, outward - sideways * Join(cell, outside, -along),
                        outward + sideways * Join(cell, outside, along), cellSize);
                }
            }

            _mesh.Clear();
            _mesh.SetVertices(_vertices);
            _mesh.SetColors(_colors);
            _mesh.SetTriangles(_triangles, 0);
        }

        // Adjacent strips share a diagonal at corners and a perpendicular cross-section on straight runs.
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
