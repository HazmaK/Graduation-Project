// FX_Combat_PixelOrbBillboard — RetroFPS URP 17 pixel-art billboard shader.
// Purpose: camera-facing pixel-art sprite renderer for Bat (Flying Eye) charge telegraphs,
//   rotating occult rune rings, and pooled projectiles (Light Blood-Bolt, Heavy Brimstone Sun,
//   and Deflected Counter-Verdict).
// Features:
//   - View-space billboard with scale extracted from UNITY_MATRIX_M (projectile travel rotation
//     never tilts the sprite).
//   - Optional quantized retro spin (_SpinSpeed, _SpinSteps) for stepped pixel-art ring rotation.
//   - Inline point-clamped sampler for razor-sharp pixel edges at all distances.
//   - 3-tone grayscale-to-HDR palette remapping (_CoreColor / _MidColor / _EdgeColor) driven
//     via MaterialPropertyBlock so all orbs share a single material with zero allocations.
//   - Optional Bayer-dithered pixel coalesce effect during windup (_ChargeProgress < 1).
Shader "RetroFPS/PixelOrbBillboard"
{
    Properties
    {
        _MainTex ("Pixel Sprite Sheet", 2D) = "white" {}
        [HDR] _BaseColor ("Base Tint (Fallback)", Color) = (0.92, 0.10, 0.14, 1)
        [HDR] _CoreColor ("Core Pixel Color", Color) = (1.0, 0.92, 0.80, 1)
        [HDR] _MidColor ("Mid Pixel Color", Color) = (0.92, 0.10, 0.14, 1)
        [HDR] _EdgeColor ("Edge Pixel Color", Color) = (0.38, 0.02, 0.06, 1)
        _UsePalette ("Use 3-Tone Palette (0/1)", Range(0, 1)) = 1
        _GlowIntensity ("HDR Glow Multiplier", Range(0.2, 6.0)) = 2.0
        _FrameCount ("Horizontal Frame Count", Float) = 4
        _FrameRate ("Flipbook FPS", Float) = 12
        _FrameOffset ("Per-Instance Frame Offset", Float) = 0
        _SpinSpeed ("Spin Speed (rad/s)", Float) = 0
        _SpinSteps ("Quantized Spin Steps (0=smooth)", Float) = 16
        _ChargeProgress ("Charge Coalesce Progress", Range(0, 1)) = 1
        _PixelGridSize ("Sprite Pixel Resolution", Float) = 24
        _ViewOffset ("View-Space Depth Bias", Float) = 0
    }

    SubShader
    {
        Tags
        {
            "RenderPipeline" = "UniversalPipeline"
            "Queue" = "Transparent+20"
            "RenderType" = "Transparent"
            "IgnoreProjector" = "True"
        }

        Pass
        {
            Name "PixelOrbBillboard"
            Tags { "LightMode" = "UniversalForward" }

            Cull Off
            ZWrite Off
            ZTest LEqual
            Blend SrcAlpha OneMinusSrcAlpha

            HLSLPROGRAM
            #pragma vertex Vert
            #pragma fragment Frag
            #pragma target 3.5

            #include "Packages/com.unity.render-pipelines.universal/ShaderLibrary/Core.hlsl"

            TEXTURE2D(_MainTex);
            SamplerState sampler_point_clamp;

            CBUFFER_START(UnityPerMaterial)
                float4 _MainTex_ST;
                float4 _BaseColor;
                float4 _CoreColor;
                float4 _MidColor;
                float4 _EdgeColor;
                float _UsePalette;
                float _GlowIntensity;
                float _FrameCount;
                float _FrameRate;
                float _FrameOffset;
                float _SpinSpeed;
                float _SpinSteps;
                float _ChargeProgress;
                float _PixelGridSize;
                float _ViewOffset;
            CBUFFER_END

            struct Attributes
            {
                float4 positionOS : POSITION;
                float2 uv : TEXCOORD0;
            };

            struct Varyings
            {
                float4 positionCS : SV_POSITION;
                float2 uv : TEXCOORD0;
            };

            Varyings Vert(Attributes input)
            {
                Varyings output;

                // Extract world scale from object-to-world matrix so billboard matches Transform scale.
                float3 col0 = float3(UNITY_MATRIX_M[0][0], UNITY_MATRIX_M[1][0], UNITY_MATRIX_M[2][0]);
                float3 col1 = float3(UNITY_MATRIX_M[0][1], UNITY_MATRIX_M[1][1], UNITY_MATRIX_M[2][1]);
                float2 worldScale = float2(length(col0), length(col1));

                float2 localXY = input.positionOS.xy * worldScale;

                // Optional quantized retro rotation in camera plane (for occult rune halos/rings).
                if (abs(_SpinSpeed) > 0.0001)
                {
                    float angle = _Time.y * _SpinSpeed + _FrameOffset * 6.2831853;
                    if (_SpinSteps > 0.5)
                    {
                        float stepRad = 6.2831853 / _SpinSteps;
                        angle = floor(angle / stepRad) * stepRad;
                    }
                    float s = sin(angle);
                    float c = cos(angle);
                    localXY = float2(localXY.x * c - localXY.y * s, localXY.x * s + localXY.y * c);
                }

                float3 worldCenter = TransformObjectToWorld(float3(0.0, 0.0, 0.0));
                float3 viewCenter = TransformWorldToView(worldCenter);
                float3 viewPos = viewCenter + float3(localXY.x, localXY.y, _ViewOffset);

                output.positionCS = TransformWViewToHClip(viewPos);
                output.uv = input.uv;
                return output;
            }

            static const float kBayer4x4[16] =
            {
                 0.0 / 16.0,  8.0 / 16.0,  2.0 / 16.0, 10.0 / 16.0,
                12.0 / 16.0,  4.0 / 16.0, 14.0 / 16.0,  6.0 / 16.0,
                 3.0 / 16.0, 11.0 / 16.0,  1.0 / 16.0,  9.0 / 16.0,
                15.0 / 16.0,  7.0 / 16.0, 13.0 / 16.0,  5.0 / 16.0
            };

            float Bayer4x4(int2 p)
            {
                int x = p.x & 3;
                int y = p.y & 3;
                return kBayer4x4[y * 4 + x];
            }

            half4 Frag(Varyings input) : SV_Target
            {
                float frames = max(1.0, floor(_FrameCount + 0.5));
                float frameIdx = 0.0;
                if (frames > 1.5 && _FrameRate > 0.001)
                {
                    frameIdx = fmod(floor(_Time.y * _FrameRate + _FrameOffset * frames), frames);
                    if (frameIdx < 0.0) frameIdx += frames;
                }

                float2 cellUV = input.uv;
                float2 sheetUV = float2((cellUV.x + frameIdx) / frames, cellUV.y);
                half4 tex = SAMPLE_TEXTURE2D(_MainTex, sampler_point_clamp, sheetUV);

                clip(tex.a - 0.5h);

                // Crisp pixel-stepped dither reveal while charging.
                if (_ChargeProgress < 0.999)
                {
                    float grid = max(4.0, _PixelGridSize);
                    int2 px = int2(floor(cellUV * grid));
                    float dither = Bayer4x4(px);
                    float radial = length(cellUV - 0.5) * 1.45;
                    float reveal = saturate(_ChargeProgress * 1.35 - radial * 0.45);
                    clip(reveal - dither - 0.001);
                }

                half3 rgb;
                half alpha;
                if (_UsePalette >= 0.5)
                {
                    // Grayscale pixel encoding: >0.78 Core, >0.42 Mid, else Edge.
                    half luma = tex.r;
                    half isCore = step(0.78h, luma);
                    half isMid = step(0.42h, luma) * (1.0h - isCore);
                    half isEdge = (1.0h - isCore) * (1.0h - isMid);

                    half4 pal = _CoreColor * isCore + _MidColor * isMid + _EdgeColor * isEdge;
                    // Core and mid glow brightly; dark outer teeth keep gothic contrast.
                    half glowBoost = lerp(1.0h, (half)_GlowIntensity, saturate(isMid * 0.72h + isCore));
                    rgb = pal.rgb * glowBoost;
                    alpha = pal.a;
                }
                else
                {
                    rgb = tex.rgb * _BaseColor.rgb * (half)_GlowIntensity;
                    alpha = tex.a * _BaseColor.a;
                }

                return half4(rgb, alpha);
            }
            ENDHLSL
        }
    }

    FallBack Off
}
