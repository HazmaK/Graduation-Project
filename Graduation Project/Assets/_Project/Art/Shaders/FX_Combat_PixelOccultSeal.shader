// FX_Combat_PixelOccultSeal — RetroFPS URP 17 world-space pixel-art occult summon shader.
// Purpose: renders both the horizontal 64x64 gothic pentagram ground seal and the vertical
//   crossed-quad rising pixel ember column for enemy spawn telegraphs.
// Features:
//   - Inline point-clamped/repeated sampling for razor-sharp pixel silhouettes.
//   - Optional quantized retro UV spin (_SpinSpeed, _SpinSteps) around UV center (0.5, 0.5).
//   - Optional vertical UV scroll (_ScrollSpeedY) + soft vertical edge fade (_VerticalFade)
//     for the rising ember column.
//   - 4x4 Bayer dithered pixel reveal driven by _ChargeProgress.
//   - 3-tone grayscale-to-HDR palette remapping (_CoreColor / _MidColor / _EdgeColor) via
//     MaterialPropertyBlock so all pooled telegraphs share a single material with zero GC.
Shader "RetroFPS/PixelOccultSeal"
{
    Properties
    {
        _MainTex ("Pixel Seal / Column Texture", 2D) = "white" {}
        [HDR] _CoreColor ("Core Pixel Color", Color) = (1.0, 0.90, 0.72, 1)
        [HDR] _MidColor ("Mid Pixel Color", Color) = (0.92, 0.11, 0.12, 1)
        [HDR] _EdgeColor ("Edge Pixel Color", Color) = (0.34, 0.02, 0.05, 1)
        _GlowIntensity ("HDR Glow Multiplier", Range(0.2, 6.0)) = 2.2
        _Alpha ("Opacity Multiplier", Range(0, 1)) = 1.0
        _SpinSpeed ("UV Spin Speed (rad/s)", Float) = 0
        _SpinSteps ("Quantized Spin Steps (0=smooth)", Float) = 16
        _ScrollSpeedY ("Vertical UV Scroll Speed", Float) = 0
        _VerticalFade ("Vertical Column Fade (0/1)", Range(0, 1)) = 0
        _ChargeProgress ("Dither Reveal Progress", Range(0, 1)) = 1
        _PixelGridSize ("Pixel Grid Resolution", Float) = 64
        _RadialReveal ("Radial Dither Mode (0=vertical, 1=radial)", Range(0, 1)) = 1
    }

    SubShader
    {
        Tags
        {
            "RenderPipeline" = "UniversalPipeline"
            "Queue" = "Transparent+15"
            "RenderType" = "Transparent"
            "IgnoreProjector" = "True"
        }

        Pass
        {
            Name "PixelOccultSeal"
            Tags { "LightMode" = "UniversalForward" }

            Cull Off
            ZWrite Off
            ZTest LEqual
            Offset -1, -1
            Blend SrcAlpha OneMinusSrcAlpha

            HLSLPROGRAM
            #pragma vertex Vert
            #pragma fragment Frag
            #pragma target 3.5

            #include "Packages/com.unity.render-pipelines.universal/ShaderLibrary/Core.hlsl"

            TEXTURE2D(_MainTex);
            SamplerState sampler_point_clamp;
            SamplerState sampler_point_repeat;

            CBUFFER_START(UnityPerMaterial)
                float4 _MainTex_ST;
                float4 _CoreColor;
                float4 _MidColor;
                float4 _EdgeColor;
                float _GlowIntensity;
                float _Alpha;
                float _SpinSpeed;
                float _SpinSteps;
                float _ScrollSpeedY;
                float _VerticalFade;
                float _ChargeProgress;
                float _PixelGridSize;
                float _RadialReveal;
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
                output.positionCS = TransformObjectToHClip(input.positionOS.xyz);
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
                float2 uv = input.uv;
                float2 sampleUV = uv;

                // Optional quantized retro spin around center (ground pentagram seal).
                if (abs(_SpinSpeed) > 0.0001)
                {
                    float angle = _Time.y * _SpinSpeed;
                    if (_SpinSteps > 0.5)
                    {
                        float stepRad = 6.2831853 / _SpinSteps;
                        angle = floor(angle / stepRad) * stepRad;
                    }
                    float s = sin(angle);
                    float c = cos(angle);
                    float2 centered = uv - 0.5;
                    sampleUV = float2(centered.x * c - centered.y * s, centered.x * s + centered.y * c) + 0.5;
                    if (sampleUV.x < 0.0 || sampleUV.x > 1.0 || sampleUV.y < 0.0 || sampleUV.y > 1.0)
                    {
                        discard;
                    }
                }

                half4 tex;
                if (abs(_ScrollSpeedY) > 0.0001)
                {
                    float2 scrollUV = float2(sampleUV.x, frac(sampleUV.y + _Time.y * _ScrollSpeedY));
                    tex = SAMPLE_TEXTURE2D(_MainTex, sampler_point_repeat, scrollUV);
                }
                else
                {
                    tex = SAMPLE_TEXTURE2D(_MainTex, sampler_point_clamp, sampleUV);
                }

                clip(tex.a - 0.5h);

                // Optional vertical column top/bottom pixel-dither taper so the ember beam dissolves cleanly.
                float grid = max(8.0, _PixelGridSize);
                int2 px = int2(floor(uv * grid));
                float dither = Bayer4x4(px);

                if (_VerticalFade > 0.5)
                {
                    float bottomIn = saturate(uv.y * 5.0);
                    float topOut = saturate((1.0 - uv.y) * 2.2);
                    float vMask = bottomIn * topOut * _Alpha;
                    clip(vMask - dither - 0.001);
                }

                // Crisp Bayer 4x4 pixel-stepped reveal during telegraph windup.
                if (_ChargeProgress < 0.999)
                {
                    float metric = _RadialReveal > 0.5
                        ? length(uv - 0.5) * 1.45
                        : uv.y;
                    float reveal = saturate(_ChargeProgress * 1.35 - metric * 0.45);
                    clip(reveal - dither - 0.001);
                }

                // 3-tone grayscale pixel encoding: >0.78 Core, >0.42 Mid, else Edge.
                half luma = tex.r;
                half isCore = step(0.78h, luma);
                half isMid = step(0.42h, luma) * (1.0h - isCore);
                half isEdge = (1.0h - isCore) * (1.0h - isMid);

                half4 pal = _CoreColor * isCore + _MidColor * isMid + _EdgeColor * isEdge;
                half glowBoost = lerp(1.0h, (half)_GlowIntensity, saturate(isMid * 0.72h + isCore));
                half3 rgb = pal.rgb * glowBoost;
                half alpha = pal.a * (half)_Alpha;

                return half4(rgb, alpha);
            }
            ENDHLSL
        }
    }

    FallBack Off
}
