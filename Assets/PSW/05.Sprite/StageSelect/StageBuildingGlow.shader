Shader "PSW/UI/Stage Building Glow"
{
    Properties
    {
        [PerRendererData] _MainTex ("Sprite Texture", 2D) = "white" {}
        _Color ("Tint", Color) = (1, 1, 1, 1)
        _GlowColor ("Glow Color", Color) = (1, 0.86, 0.12, 0.88)
        _GlowRadius ("Glow Radius (Sprite Pixels)", Range(0, 12)) = 6
        _GlowEmission ("Glow Emission", Range(0, 4)) = 1
        // 플레이 중 StageBuildingGlowMesh가 스프라이트마다 한 번 구워서 넣는다.
        [HideInInspector][NoScaleOffset] _GlowTex ("Baked Glow", 2D) = "black" {}

        [HideInInspector] _StencilComp ("Stencil Comparison", Float) = 8
        [HideInInspector] _Stencil ("Stencil ID", Float) = 0
        [HideInInspector] _StencilOp ("Stencil Operation", Float) = 0
        [HideInInspector] _StencilWriteMask ("Stencil Write Mask", Float) = 255
        [HideInInspector] _StencilReadMask ("Stencil Read Mask", Float) = 255
        [HideInInspector] _ColorMask ("Color Mask", Float) = 15
        [Toggle(UNITY_UI_ALPHACLIP)] _UseUIAlphaClip ("Use Alpha Clip", Float) = 0
    }

    SubShader
    {
        Tags
        {
            "Queue" = "Transparent"
            "IgnoreProjector" = "True"
            "RenderType" = "Transparent"
            "PreviewType" = "Plane"
            "CanUseSpriteAtlas" = "True"
        }

        Stencil
        {
            Ref [_Stencil]
            Comp [_StencilComp]
            Pass [_StencilOp]
            ReadMask [_StencilReadMask]
            WriteMask [_StencilWriteMask]
        }

        Cull Off
        ZWrite Off
        ZTest [unity_GUIZTestMode]
        Blend One OneMinusSrcAlpha
        ColorMask [_ColorMask]

        Pass
        {
            CGPROGRAM
            #pragma target 3.0
            #pragma vertex vert
            #pragma fragment frag
            #pragma multi_compile_local _ UNITY_UI_CLIP_RECT
            #pragma multi_compile_local _ UNITY_UI_ALPHACLIP
            #pragma multi_compile_local _ _GLOW_BAKED

            #include "UnityCG.cginc"

            struct Attributes
            {
                float4 position : POSITION;
                half4 color : COLOR;
                float2 uv : TEXCOORD0;
                float4 spriteBounds : TEXCOORD1;
                UNITY_VERTEX_INPUT_INSTANCE_ID
            };

            struct Varyings
            {
                float4 position : SV_POSITION;
                half4 color : COLOR;
                float2 uv : TEXCOORD0;
                float4 spriteBounds : TEXCOORD1;
                float4 mask : TEXCOORD2;
                UNITY_VERTEX_OUTPUT_STEREO
            };

            sampler2D _MainTex;
            float4 _MainTex_TexelSize;
            half4 _TextureSampleAdd;
            half4 _Color;
            half4 _GlowColor;
            float _GlowRadius;
            half _GlowEmission;
            float4 _ClipRect;
            float _UIMaskSoftnessX;
            float _UIMaskSoftnessY;
            sampler2D _GlowTex;
            float4 _GlowTex_TexelSize;

            // StageBuildingGlowMesh.PaddingInTexels와 같아야 한다.
            #define GLOW_PADDING 12.0

            Varyings vert(Attributes input)
            {
                Varyings output;
                UNITY_SETUP_INSTANCE_ID(input);
                UNITY_INITIALIZE_VERTEX_OUTPUT_STEREO(output);
                output.position = UnityObjectToClipPos(input.position);
                output.color = input.color * _Color;
                output.uv = input.uv;
                output.spriteBounds = input.spriteBounds;
                #ifdef UNITY_UI_CLIP_RECT
                float4 rect = clamp(_ClipRect, -2e10, 2e10);
                float2 pixelSize = output.position.w / abs(mul((float2x2)UNITY_MATRIX_P, _ScreenParams.xy));
                output.mask.xy = input.position.xy * 2 - rect.xy - rect.zw;
                output.mask.zw = 0.25 / (0.25 * float2(_UIMaskSoftnessX, _UIMaskSoftnessY) + abs(pixelSize));
                #else
                output.mask = 0;
                #endif
                return output;
            }

            float OuterGlow(float2 uv, float4 bounds)
            {
                float radius = min(_GlowRadius, 12.0);
                float2 pixel = uv * _MainTex_TexelSize.zw;
                // Texel centers may only come from this sprite's slice of the shared sheet.
                int2 first = (int2)max(round(bounds.xy * _MainTex_TexelSize.zw), floor(pixel - radius));
                int2 last = (int2)min(round(bounds.zw * _MainTex_TexelSize.zw) - 1, floor(pixel + radius));
                float bestSq = radius * radius;
                [loop] for (int y = first.y; y <= last.y; ++y)
                {
                    float dy = max(abs(pixel.y - (y + 0.5)) - 0.5, 0.0);
                    float dySq = dy * dy;
                    if (dySq >= bestSq) continue;
                    [loop] for (int x = first.x; x <= last.x; ++x)
                    {
                        float dx = max(abs(pixel.x - (x + 0.5)) - 0.5, 0.0);
                        float distSq = dx * dx + dySq;
                        if (distSq >= bestSq) continue;
                        float2 sampleUV = (float2(x, y) + 0.5) * _MainTex_TexelSize.xy;
                        half alpha = tex2Dlod(_MainTex, float4(sampleUV, 0, 0)).a;
                        bestSq = min(bestSq, distSq + (1.0 - alpha) * radius * radius);
                    }
                }
                return 1.0 - smoothstep(0.0, radius, sqrt(bestSq));
            }

            // 미리 구운 글로우 텍스처는 스프라이트 영역 + 사방 GLOW_PADDING 텍셀을 덮는다.
            half BakedGlow(float2 uv, float4 bounds)
            {
                float2 origin = round(bounds.xy * _MainTex_TexelSize.zw) - GLOW_PADDING;
                float2 glowUV = (uv * _MainTex_TexelSize.zw - origin) * _GlowTex_TexelSize.xy;
                return tex2D(_GlowTex, glowUV).r;
            }

            half4 frag(Varyings input) : SV_Target
            {
                half4 sprite = 0;
                if (all(input.uv >= input.spriteBounds.xy) && all(input.uv < input.spriteBounds.zw))
                    sprite = tex2D(_MainTex, input.uv) + _TextureSampleAdd;

                half halo = 0;
                UNITY_BRANCH
                if (sprite.a < 1.0 && _GlowRadius > 0.0 && _GlowColor.a > 0.0)
                {
                    #ifdef _GLOW_BAKED
                    half glow = BakedGlow(input.uv, input.spriteBounds);
                    #else
                    half glow = OuterGlow(input.uv, input.spriteBounds);
                    #endif
                    halo = glow * _GlowColor.a * (1.0 - sprite.a);
                }

                half4 result = half4(sprite.rgb * sprite.a + _GlowColor.rgb * (_GlowEmission * halo), sprite.a + halo);
                result.rgb *= input.color.rgb;
                result *= input.color.a;
                #ifdef UNITY_UI_CLIP_RECT
                half2 mask = saturate((_ClipRect.zw - _ClipRect.xy - abs(input.mask.xy)) * input.mask.zw);
                result *= mask.x * mask.y;
                #endif
                #ifdef UNITY_UI_ALPHACLIP
                clip(result.a - 0.001);
                #endif
                return result;
            }
            ENDCG
        }
    }
}
