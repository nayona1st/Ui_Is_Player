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

        public static float GetQueryInset(Vector2 size)
        {
            float narrowSide = Mathf.Min(size.x, size.y);
            return Mathf.Min(narrowSide * 0.1f, Physics2D.defaultContactOffset * 2f + narrowSide * 0.001f);
        }

        public bool TryGetFootprint(out Vector2 center, out Vector2 size, out float angle)
        {
            center = transform.position;
            size = Vector2.zero;
            angle = 0f;

            if (_collider == null || !_collider.isActiveAndEnabled) return false;

            if (_collider is BoxCollider2D box)
            {
                Vector3 scale = transform.lossyScale;
                Vector2 absScale = new Vector2(Mathf.Abs(scale.x), Mathf.Abs(scale.y));

                center = transform.TransformPoint(box.offset);
                size = Vector2.Scale(box.size + Vector2.one * (2f * box.edgeRadius), absScale);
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
