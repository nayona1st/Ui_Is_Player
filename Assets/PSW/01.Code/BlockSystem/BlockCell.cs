using UnityEngine;

namespace PSW._01.Code.BlockSystem
{
    public class BlockCell : MonoBehaviour
    {
        private Collider2D _collider;

        private void Awake()
        {
            _collider = GetComponent<Collider2D>();
        }

        internal static float GetQueryInset(Vector2 size)
        {
            // Composite tilemaps have a physics contact margin even on perfectly flush grid edges.
            float narrowSide = Mathf.Min(size.x, size.y);
            return Mathf.Min(narrowSide * 0.1f, Physics2D.defaultContactOffset * 2f + narrowSide * 0.001f);
        }

        // The root of older wall prefabs is also a BlockCell, but has no physical footprint.
        internal bool TryGetFootprint(out Vector2 center, out Vector2 size, out float angle)
        {
            center = transform.position;
            size = Vector2.zero;
            angle = 0f;
            if (_collider == null || !_collider.isActiveAndEnabled) return false;

            if (_collider is BoxCollider2D box)
            {
                center = transform.TransformPoint(box.offset);
                Vector3 scale = transform.lossyScale;
                size = Vector2.Scale(box.size + Vector2.one * (2f * box.edgeRadius),
                    new Vector2(Mathf.Abs(scale.x), Mathf.Abs(scale.y)));
                angle = transform.eulerAngles.z;
            }
            else
            {
                center = _collider.bounds.center;
                size = _collider.bounds.size;
            }

            return size.x > 0f && size.y > 0f;
        }
    }
}
