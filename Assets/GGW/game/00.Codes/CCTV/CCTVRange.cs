using System;
using NUnit.Framework;
using UnityEngine;

namespace GGW.game._00.Codes.CCTV
{
    public class CctvRange : MonoBehaviour
    {
        [SerializeField] private LayerMask obstacleLayer;
        [SerializeField] private float coolTime = 0.2f;
        [SerializeField, UnityEngine.Range(0,360)] private float fov = 60f;
        [SerializeField] private  float viewDistance = 5f;
        [SerializeField] private int raycastCount = 50;
        
        private LayerMask _targetLayer;
        private Mesh mesh;
        private bool isIn = true;
        private float curCoolTime;
        
        public Transform CurrentTarget {get; private set;}
        
        public bool HasTarget { get; private set; }
        public float LastDetectTime { get; private set; } = float.NegativeInfinity;
        
        public event Action<Transform> FindPlayer;

        public void InitRange(float fovRange, float distance, LayerMask targetLayer)
        {
            fov = fovRange;
            viewDistance = distance;
            _targetLayer = targetLayer;
        }

        private void Start()
        {
            mesh = new Mesh();
            GetComponent<MeshFilter>().mesh = mesh;
            curCoolTime = coolTime;
        }

        private void Update()
        {
            curCoolTime -= Time.deltaTime;
            if (curCoolTime <= 0)
            {
                isIn = true;
                curCoolTime = coolTime;
            }
        }

        private void LateUpdate()
        {
            HasTarget = false;
            DrawFov();
        }


        public void DrawFov()
        {
            LayerMask fovLayer = obstacleLayer | _targetLayer;
            float angle = fov * 0.5f;
            float angleIncrease = fov / raycastCount;

            Vector3[] vertices = new Vector3[raycastCount + 1 + 1];
            Vector2[] uv = new Vector2[vertices.Length];
            int[] triangles = new int[raycastCount * 3];
        
            Vector2 origin = transform.position;
            vertices[0] = Vector3.zero;

            int vertexIndex = 1;
            int trianglesIndex = 0;

            for (int i = 0; i <= raycastCount; i++)
            {
                Vector3 vertex;

                Vector2 direction = UtilsClass.GetVectorFromAngle(transform.eulerAngles.z + angle).normalized;
                
                RaycastHit2D hit = Physics2D.Raycast(origin, direction, viewDistance, fovLayer);

                // 숨어 있는 대상은 시야를 막지도, 감지되지도 않는다. 뒤의 장애물까지 다시 쏜다.
                if (hit.collider != null && IsHiddenTarget(hit.collider))
                    hit = Physics2D.Raycast(origin, direction, viewDistance, obstacleLayer);
                
                bool hitSomething = hit.collider != null;
                
                // 레이캐스트는 월드 단위, 메시는 로컬 단위라서 끝점을 로컬로 변환해야
                // 오브젝트 스케일이 1이 아니어도 보이는 범위와 감지 범위가 일치한다.
                Vector2 endPoint = hitSomething ? hit.point : origin + direction * viewDistance;
                vertex = transform.InverseTransformPoint(endPoint);
                vertex.z = 0f;

                if (hitSomething)
                {
                    bool isTarget = (_targetLayer.value & (1 << hit.collider.gameObject.layer)) != 0;
                    
                    if (isTarget)
                    {
                        HasTarget = true;
                        LastDetectTime = Time.time;
                        
                        if (isIn)
                        {
                            CurrentTarget = hit.collider.transform;
                            FindPlayer?.Invoke(CurrentTarget);
                            isIn = false;
                        }
                    }
                }
                vertices[vertexIndex] = vertex;
                if (i > 0)
                {
                    triangles[trianglesIndex + 0] = 0;
                    triangles[trianglesIndex + 1] = vertexIndex - 1;
                    triangles[trianglesIndex + 2] = vertexIndex;

                    trianglesIndex += 3;
                }
            
                ++vertexIndex;
                angle -= angleIncrease;
            }
            
            if (isIn)
                CurrentTarget = null;
        
            mesh.vertices = vertices;
            mesh.triangles = triangles;
            mesh.uv = uv;
        
        }

        private static bool IsHiddenTarget(Collider2D col)
        {
            var hideable = col.GetComponentInParent<IHideable>();
            return hideable != null && hideable.IsHidden;
        }
    }
}


