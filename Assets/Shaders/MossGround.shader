// 바닥 이끼 셰이더 (URP)
// MossSurface.cs가 넘겨주는 _MossMask(1=이끼, 0=깨끗)를 월드 XZ 좌표로 읽어서
// 돌바닥과 이끼를 섞어 그린다. 이끼 경계는 노이즈로 울퉁불퉁하게 만든다.
Shader "CleanMOBA/MossGround"
{
    Properties
    {
        [Header(Ground)]
        _GroundColor ("Ground Color", Color) = (0.55, 0.55, 0.53, 1)
        _GroundMap ("Ground Texture (optional)", 2D) = "white" {}
        _GroundTiling ("Ground Tiling (m)", Float) = 2

        [Header(Moss)]
        _MossColorA ("Moss Color A", Color) = (0.18, 0.32, 0.10, 1)
        _MossColorB ("Moss Color B", Color) = (0.30, 0.45, 0.14, 1)
        _MossOpacity ("Moss Opacity", Range(0, 1)) = 0.6
        _MossNoiseScale ("Moss Noise Scale", Float) = 1.5
        _EdgeBlur ("Edge Blur (m)", Range(0, 1)) = 0.2
        _EdgeNoise ("Edge Roughness", Range(0, 1)) = 0.35
        _EdgeSharpness ("Edge Sharpness", Range(0.01, 0.5)) = 0.12
        _CutEdgeDarken ("Cut Edge Darken", Range(0, 1)) = 0.35

        [Header(Cut Preview)]
        _PreviewColor ("Preview Color", Color) = (1, 0.95, 0.6, 1)
        _PreviewLineWidth ("Preview Line Width (m)", Range(0.005, 0.2)) = 0.04
        _PreviewFill ("Preview Fill Strength", Range(0, 1)) = 0.12

        // MossSurface.cs가 런타임에 채움
        [HideInInspector] _MossMask ("Moss Mask", 2D) = "white" {}
        [HideInInspector] _MossBounds ("Moss Bounds (minX, minZ, sizeX, sizeZ)", Vector) = (-20, -20, 40, 40)
    }

    SubShader
    {
        Tags { "RenderType" = "Opaque" "RenderPipeline" = "UniversalPipeline" "Queue" = "Geometry" }

        HLSLINCLUDE
        #include "Packages/com.unity.render-pipelines.universal/ShaderLibrary/Core.hlsl"

        CBUFFER_START(UnityPerMaterial)
            float4 _GroundColor;
            float4 _GroundMap_ST;
            float _GroundTiling;
            float4 _MossColorA;
            float4 _MossColorB;
            float _MossOpacity;
            float _MossNoiseScale;
            float _EdgeBlur;
            float _EdgeNoise;
            float _EdgeSharpness;
            float _CutEdgeDarken;
            float4 _MossMask_ST;
            float4 _MossBounds;
            float4 _PreviewColor;
            float _PreviewLineWidth;
            float _PreviewFill;
        CBUFFER_END

        // CutPreview.cs가 전역으로 설정 (머티리얼 값이 아님)
        float4 _CutPreviewCenter; // xyz = 플레이어 위치, w = 보임 정도(0~1)
        float4 _CutPreviewShape;  // xy = 정면 방향(XZ), z = 안쪽 반경, w = 바깥 반경
        float  _CutPreviewHalfAngle; // 라디안
        ENDHLSL

        Pass
        {
            Name "ForwardLit"
            Tags { "LightMode" = "UniversalForward" }

            HLSLPROGRAM
            #pragma vertex vert
            #pragma fragment frag
            #pragma multi_compile _ _MAIN_LIGHT_SHADOWS _MAIN_LIGHT_SHADOWS_CASCADE _MAIN_LIGHT_SHADOWS_SCREEN
            #pragma multi_compile_fragment _ _SHADOWS_SOFT _SHADOWS_SOFT_LOW _SHADOWS_SOFT_MEDIUM _SHADOWS_SOFT_HIGH
            #pragma multi_compile_fog

            #include "Packages/com.unity.render-pipelines.universal/ShaderLibrary/Lighting.hlsl"

            TEXTURE2D(_GroundMap);  SAMPLER(sampler_GroundMap);
            TEXTURE2D(_MossMask);   SAMPLER(sampler_MossMask);

            struct Attributes
            {
                float4 positionOS : POSITION;
                float3 normalOS   : NORMAL;
            };

            struct Varyings
            {
                float4 positionCS : SV_POSITION;
                float3 positionWS : TEXCOORD0;
                float3 normalWS   : TEXCOORD1;
                float  fogFactor  : TEXCOORD2;
            };

            // 간단한 value noise
            float hash21(float2 p)
            {
                p = frac(p * float2(123.34, 456.21));
                p += dot(p, p + 45.32);
                return frac(p.x * p.y);
            }

            float valueNoise(float2 p)
            {
                float2 i = floor(p);
                float2 f = frac(p);
                float2 u = f * f * (3.0 - 2.0 * f);
                float a = hash21(i);
                float b = hash21(i + float2(1, 0));
                float c = hash21(i + float2(0, 1));
                float d = hash21(i + float2(1, 1));
                return lerp(lerp(a, b, u.x), lerp(c, d, u.x), u.y);
            }

            float fbm(float2 p)
            {
                float v = 0.0;
                float amp = 0.5;
                for (int k = 0; k < 4; k++)
                {
                    v += valueNoise(p) * amp;
                    p *= 2.03;
                    amp *= 0.5;
                }
                return v;
            }

            // 마스크를 원형으로 흐리게 읽음 → 벤 자리 모서리가 둥글고 뭉툭하게 보임 (데이터는 그대로)
            float SampleMaskBlurred(float2 uv)
            {
                float center = SAMPLE_TEXTURE2D_LOD(_MossMask, sampler_MossMask, uv, 0).r;
                if (_EdgeBlur <= 0.0001) return center;

                float2 radiusUV = _EdgeBlur / _MossBounds.zw;
                float sum = center;
                const int TAPS = 16;
                [unroll]
                for (int k = 0; k < TAPS; k++)
                {
                    // 해바라기 배치로 원 안을 고르게 샘플링
                    float a = k * 2.39996;
                    float r = sqrt((k + 0.5) / TAPS);
                    float2 offset = float2(cos(a), sin(a)) * r * radiusUV;
                    sum += SAMPLE_TEXTURE2D_LOD(_MossMask, sampler_MossMask, uv + offset, 0).r;
                }
                return sum / (TAPS + 1);
            }

            // 다음에 벨 호 영역까지의 거리 (안쪽이면 음수, 바깥이면 양수, 단위 m)
            float CutPreviewDistance(float2 xz)
            {
                float2 d = xz - _CutPreviewCenter.xz;
                float dist = length(d);
                float inner = _CutPreviewShape.z;
                float outer = _CutPreviewShape.w;
                float radial = max(inner - dist, dist - outer);

                float2 fwd = normalize(_CutPreviewShape.xy + 1e-5);
                float angle = acos(clamp(dot(d / max(dist, 1e-4), fwd), -1.0, 1.0));
                float side = dist * sin(clamp(angle - _CutPreviewHalfAngle, -1.5707, 1.5707));
                return max(radial, side);
            }

            Varyings vert(Attributes v)
            {
                Varyings o;
                VertexPositionInputs pos = GetVertexPositionInputs(v.positionOS.xyz);
                o.positionCS = pos.positionCS;
                o.positionWS = pos.positionWS;
                o.normalWS = TransformObjectToWorldNormal(v.normalOS);
                o.fogFactor = ComputeFogFactor(pos.positionCS.z);
                return o;
            }

            half4 frag(Varyings i) : SV_Target
            {
                float2 xz = i.positionWS.xz;

                // 바닥
                float3 ground = _GroundColor.rgb * SAMPLE_TEXTURE2D(_GroundMap, sampler_GroundMap, xz / max(_GroundTiling, 0.001)).rgb;

                // 마스크 (월드 XZ → 마스크 UV)
                float2 maskUV = (xz - _MossBounds.xy) / _MossBounds.zw;
                float mask = SampleMaskBlurred(maskUV);

                // 경계를 노이즈로 울퉁불퉁하게
                float n = fbm(xz * _MossNoiseScale);
                float m = mask + (n - 0.5) * _EdgeNoise;
                float moss = smoothstep(0.5 - _EdgeSharpness, 0.5 + _EdgeSharpness, m);

                // 이끼 색 얼룩
                float n2 = fbm(xz * _MossNoiseScale * 3.1 + 17.0);
                float3 mossCol = lerp(_MossColorA.rgb, _MossColorB.rgb, n2);

                // 벤 경계 바로 바깥 바닥을 살짝 어둡게 (젖은/눌린 자국)
                float edge = saturate(1.0 - abs(m - 0.5) / 0.25) * (1.0 - moss);
                ground *= 1.0 - edge * _CutEdgeDarken;

                // 이끼 불투명도: 낮을수록 이끼 사이로 바닥이 비쳐 얇아 보임
                float3 albedo = lerp(ground, mossCol, moss * _MossOpacity);

                // 조명 (메인 라이트 + 그림자 + 환경광)
                float3 normalWS = normalize(i.normalWS);
                float4 shadowCoord = TransformWorldToShadowCoord(i.positionWS);
                Light mainLight = GetMainLight(shadowCoord);
                float ndl = saturate(dot(normalWS, mainLight.direction));
                float3 lit = albedo * (mainLight.color * ndl * mainLight.shadowAttenuation + SampleSH(normalWS));

                // 다음에 벨 범위 미리보기 (테두리 선 + 옅은 채우기, 조명 영향 없이 빛나게)
                float previewVisible = _CutPreviewCenter.w;
                if (previewVisible > 0.001)
                {
                    float sd = CutPreviewDistance(xz);
                    float aa = fwidth(sd) + 1e-4;
                    float outline = 1.0 - smoothstep(_PreviewLineWidth * 0.5, _PreviewLineWidth * 0.5 + aa, abs(sd));
                    float fillMask = (1.0 - smoothstep(0.0, aa, sd)) * _PreviewFill;
                    float amount = saturate(max(outline, fillMask)) * previewVisible * _PreviewColor.a;
                    lit = lerp(lit, _PreviewColor.rgb, amount);
                }

                lit = MixFog(lit, i.fogFactor);
                return half4(lit, 1);
            }
            ENDHLSL
        }

        Pass
        {
            Name "DepthOnly"
            Tags { "LightMode" = "DepthOnly" }
            ZWrite On
            ColorMask R

            HLSLPROGRAM
            #pragma vertex vert
            #pragma fragment frag

            struct Attributes { float4 positionOS : POSITION; };
            struct Varyings { float4 positionCS : SV_POSITION; };

            Varyings vert(Attributes v)
            {
                Varyings o;
                o.positionCS = TransformObjectToHClip(v.positionOS.xyz);
                return o;
            }

            half frag(Varyings i) : SV_Target { return 0; }
            ENDHLSL
        }

        Pass
        {
            Name "DepthNormals"
            Tags { "LightMode" = "DepthNormals" }
            ZWrite On

            HLSLPROGRAM
            #pragma vertex vert
            #pragma fragment frag

            struct Attributes { float4 positionOS : POSITION; float3 normalOS : NORMAL; };
            struct Varyings { float4 positionCS : SV_POSITION; float3 normalWS : TEXCOORD0; };

            Varyings vert(Attributes v)
            {
                Varyings o;
                o.positionCS = TransformObjectToHClip(v.positionOS.xyz);
                o.normalWS = TransformObjectToWorldNormal(v.normalOS);
                return o;
            }

            half4 frag(Varyings i) : SV_Target { return half4(normalize(i.normalWS), 0); }
            ENDHLSL
        }
    }

    FallBack "Hidden/Universal Render Pipeline/FallbackError"
}
