using UnityEngine;
using UnityEngine.UI;

namespace PSW._01.Code.StageSelect
{
    [RequireComponent(typeof(Image))]
    [DisallowMultipleComponent]
    public class StageBuildingGlowMesh : BaseMeshEffect
    {
        // Reserve the full radius supported by the shared glow material.
        private const float PaddingInTexels = 12f;

        public override void ModifyMesh(VertexHelper mesh)
        {
            if (!IsActive() || mesh.currentVertCount != 4) return;

            // Simple Images emit their bottom-left and top-right corners at 0 and 2.
            UIVertex bottomLeft = default;
            UIVertex topRight = default;
            mesh.PopulateUIVertex(ref bottomLeft, 0);
            mesh.PopulateUIVertex(ref topRight, 2);

            Vector2 uvSize = topRight.uv0 - bottomLeft.uv0;
            if (uvSize.x <= 0f || uvSize.y <= 0f) return;

            var texture = graphic.mainTexture;
            Vector2 uvPadding = new Vector2(PaddingInTexels / texture.width, PaddingInTexels / texture.height);
            Vector2 size = topRight.position - bottomLeft.position;
            Vector2 padding = new Vector2(size.x * uvPadding.x / uvSize.x, size.y * uvPadding.y / uvSize.y);
            Vector4 spriteUV = new Vector4(bottomLeft.uv0.x, bottomLeft.uv0.y, topRight.uv0.x, topRight.uv0.y);

            UIVertex vertex = default;
            for (int i = 0; i < mesh.currentVertCount; i++)
            {
                mesh.PopulateUIVertex(ref vertex, i);
                float x = vertex.uv0.x == spriteUV.x ? -1f : 1f;
                float y = vertex.uv0.y == spriteUV.y ? -1f : 1f;
                vertex.position.x += x * padding.x;
                vertex.position.y += y * padding.y;
                vertex.uv0.x += x * uvPadding.x;
                vertex.uv0.y += y * uvPadding.y;
                vertex.uv1 = spriteUV;
                mesh.SetUIVertex(vertex, i);
            }
        }
    }
}
