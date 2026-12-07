using System.Collections.Generic;
using UnityEngine;
using UnityEngine.UI;

namespace PSW._01.Code.StageSelect
{
    // 건물 이미지 주위에 빛(글로우)이 그려질 여백을 만들기 위해 UI 메시를 바깥으로 넓힌다.
    // 플레이 중에는 글로우 모양을 스프라이트마다 한 번만 텍스처로 구워서, 셰이더가 매 프레임
    // 픽셀마다 주변 텍셀을 수백 번 샘플링하지 않도록 한다.
    [RequireComponent(typeof(Image))]
    [DisallowMultipleComponent]
    public class StageBuildingGlowMesh : BaseMeshEffect
    {
        // 글로우 머티리얼이 쓰는 최대 반지름만큼 여백을 둔다. 셰이더의 GLOW_PADDING과 같아야 한다.
        private const float PaddingInTexels = 12f;
        private const int Padding = (int)PaddingInTexels;
        private const string BakedKeyword = "_GLOW_BAKED";
        private static readonly int GlowTexId = Shader.PropertyToID("_GlowTex");
        private static readonly int GlowRadiusId = Shader.PropertyToID("_GlowRadius");

        // 같은 스프라이트를 쓰는 글로우끼리, 그리고 씬을 다시 열 때도 구운 결과를 재사용한다.
        private static readonly Dictionary<(Material, Sprite), Material> BakedMaterials = new();

        private Material _sourceMaterial;

        [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.SubsystemRegistration)]
        private static void ResetCache()
        {
            BakedMaterials.Clear();
        }

        protected override void OnEnable()
        {
            base.OnEnable();

            if (Application.isPlaying)
                ApplyBakedGlow();
        }

        public override void ModifyMesh(VertexHelper mesh)
        {
            if (!IsActive() || mesh.currentVertCount != 4) return;

            // Simple 타입 Image는 0번이 왼쪽 아래, 2번이 오른쪽 위 꼭짓점이다.
            UIVertex bottomLeft = default;
            UIVertex topRight = default;
            mesh.PopulateUIVertex(ref bottomLeft, 0);
            mesh.PopulateUIVertex(ref topRight, 2);

            Vector2 uvSize = topRight.uv0 - bottomLeft.uv0;
            if (uvSize.x <= 0f || uvSize.y <= 0f) return;

            Texture texture = graphic.mainTexture;
            Vector2 uvPadding = new Vector2(PaddingInTexels / texture.width, PaddingInTexels / texture.height);
            Vector2 size = topRight.position - bottomLeft.position;
            Vector2 padding = new Vector2(size.x * uvPadding.x / uvSize.x, size.y * uvPadding.y / uvSize.y);
            Vector4 spriteUV = new Vector4(bottomLeft.uv0.x, bottomLeft.uv0.y, topRight.uv0.x, topRight.uv0.y);

            UIVertex vertex = default;
            for (int i = 0; i < mesh.currentVertCount; i++)
            {
                mesh.PopulateUIVertex(ref vertex, i);

                // 왼쪽/아래 꼭짓점은 -1, 오른쪽/위 꼭짓점은 +1 방향으로 넓힌다.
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

        private void ApplyBakedGlow()
        {
            var image = (Image)graphic;
            if (_sourceMaterial == null)
                _sourceMaterial = image.material;

            Sprite sprite = image.sprite;
            if (sprite == null || _sourceMaterial == null || !_sourceMaterial.HasProperty(GlowTexId)) return;

            if (!TryGetBakedMaterial(sprite, out Material baked)) return;

            image.material = baked;
        }

        private bool TryGetBakedMaterial(Sprite sprite, out Material baked)
        {
            var key = (_sourceMaterial, sprite);
            if (BakedMaterials.TryGetValue(key, out baked) && baked != null) return true;

            Texture2D glowTexture = BakeGlowTexture(sprite, _sourceMaterial.GetFloat(GlowRadiusId));
            // 구울 수 없는 스프라이트는 기존 실시간 셰이더 경로를 그대로 쓴다.
            if (glowTexture == null) return false;

            baked = new Material(_sourceMaterial) { name = _sourceMaterial.name + " (Baked)" };
            baked.SetTexture(GlowTexId, glowTexture);
            baked.EnableKeyword(BakedKeyword);
            BakedMaterials[key] = baked;
            return true;
        }

        // 셰이더의 OuterGlow와 같은 결과를 계산한다.
        // 거리 = min(dx² + dy² + (1 - alpha) * r²)은 x, y로 분리되므로 가로/세로 두 번에 나눠 계산한다.
        private static Texture2D BakeGlowTexture(Sprite sprite, float radius)
        {
            if (!CanBake(sprite)) return null;

            radius = Mathf.Min(radius, PaddingInTexels);
            if (radius <= 0f) return null;

            RectInt rect = GetPixelRect(sprite.textureRect);
            if (rect.width <= 0 || rect.height <= 0) return null;

            float[] cost = GetAlphaCost(sprite.texture, rect, radius * radius);
            int outWidth = rect.width + Padding * 2;
            int outHeight = rect.height + Padding * 2;

            float[] horizontal = GetHorizontalMin(cost, rect.width, rect.height, outWidth, radius);
            byte[] glow = GetVerticalGlow(horizontal, rect.height, outWidth, outHeight, radius);
            return CreateGlowTexture(sprite.name, glow, outWidth, outHeight);
        }

        // 픽셀을 읽을 수 있고, 타이트하게 패킹되지 않은 스프라이트만 구울 수 있다.
        private static bool CanBake(Sprite sprite)
        {
            Texture2D source = sprite.texture;
            if (source == null || !source.isReadable) return false;

            return !(sprite.packed && sprite.packingMode == SpritePackingMode.Tight);
        }

        private static RectInt GetPixelRect(Rect rect)
        {
            return new RectInt(Mathf.RoundToInt(rect.x), Mathf.RoundToInt(rect.y),
                Mathf.RoundToInt(rect.width), Mathf.RoundToInt(rect.height));
        }

        // 투명한 픽셀일수록 비용이 커서, 불투명한 픽셀 근처만 빛나게 된다.
        private static float[] GetAlphaCost(Texture2D source, RectInt rect, float radiusSq)
        {
            Color[] pixels = source.GetPixels(rect.x, rect.y, rect.width, rect.height);
            var cost = new float[pixels.Length];

            for (int i = 0; i < cost.Length; i++)
            {
                cost[i] = (1f - pixels[i].a) * radiusSq;
            }

            return cost;
        }

        // 1단계: 각 원본 줄마다, 출력 열 기준으로 가로 방향 최솟값을 구한다.
        private static float[] GetHorizontalMin(float[] cost, int width, int height, int outWidth, float radius)
        {
            float radiusSq = radius * radius;
            var horizontal = new float[height * outWidth];

            for (int column = 0; column < outWidth; column++)
            {
                int q = column - Padding;
                int x0 = Mathf.Max(0, Mathf.FloorToInt(q + 0.5f - radius));
                int x1 = Mathf.Min(width - 1, Mathf.FloorToInt(q + 0.5f + radius));

                for (int y = 0; y < height; y++)
                {
                    float best = radiusSq;
                    int row = y * width;

                    for (int x = x0; x <= x1; x++)
                    {
                        float dx = Mathf.Max(Mathf.Abs(q - x) - 0.5f, 0f);
                        best = Mathf.Min(best, dx * dx + cost[row + x]);
                    }

                    horizontal[y * outWidth + column] = best;
                }
            }

            return horizontal;
        }

        // 2단계: 세로 방향 최솟값을 구해 글로우 세기(0~255)로 바꾼다.
        private static byte[] GetVerticalGlow(float[] horizontal, int height, int outWidth, int outHeight, float radius)
        {
            float radiusSq = radius * radius;
            var result = new byte[outWidth * outHeight];

            for (int row = 0; row < outHeight; row++)
            {
                int q = row - Padding;
                int y0 = Mathf.Max(0, Mathf.FloorToInt(q + 0.5f - radius));
                int y1 = Mathf.Min(height - 1, Mathf.FloorToInt(q + 0.5f + radius));

                for (int column = 0; column < outWidth; column++)
                {
                    float best = radiusSq;

                    for (int y = y0; y <= y1; y++)
                    {
                        float dy = Mathf.Max(Mathf.Abs(q - y) - 0.5f, 0f);
                        best = Mathf.Min(best, dy * dy + horizontal[y * outWidth + column]);
                    }

                    result[row * outWidth + column] = ToGlowByte(best, radius);
                }
            }

            return result;
        }

        // 셰이더의 1 - smoothstep(0, radius, 거리)와 같은 값
        private static byte ToGlowByte(float distanceSq, float radius)
        {
            float t = Mathf.Clamp01(Mathf.Sqrt(distanceSq) / radius);
            float glow = 1f - t * t * (3f - 2f * t);
            return (byte)Mathf.RoundToInt(glow * 255f);
        }

        private static Texture2D CreateGlowTexture(string spriteName, byte[] glow, int width, int height)
        {
            var texture = new Texture2D(width, height, TextureFormat.R8, false, true)
            {
                name = spriteName + " Glow",
                wrapMode = TextureWrapMode.Clamp,
                filterMode = FilterMode.Bilinear,
            };

            texture.SetPixelData(glow, 0);
            // CPU 쪽 사본은 더 필요 없으므로 버린다.
            texture.Apply(false, true);
            return texture;
        }
    }
}
