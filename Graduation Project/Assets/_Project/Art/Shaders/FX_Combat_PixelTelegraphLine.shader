// FX_Combat_PixelTelegraphLine — RetroFPS URP 17 scrolling pixel-dashed sightline shader.
// Purpose: renders the Bat Heavy Attack ("Hüküm Koru") aim telegraph as a crisp, scrolling
//   pixel-art chevron/dash beam that accelerates during charge and flashes bone-white on lock.
Shader "RetroFPS/PixelTelegraphLine"
{
    Properties
    {
        _MainTex ("Pixel Dash Pattern", 2D) = "white" {}
        [HDR] _BaseColor ("Outer Beam Color", Color) = (1.0, 0.35, 0.05, 0.92)
        [HDR] _CoreColor ("Core Spine Color", Color) = (1.0, 0.94, 0.72, 1.0)
        _ScrollSpeed ("UV Scroll Speed", Float) = 3.5
        _TileDensity ("Pattern Tile Scale", Float) = 1.4
        _GlowIntensity ("HDR Glow Multiplier", Range(0.2, 6.0)) = 2.1
    }

    SubShader
    {
        Tags
        {
            "RenderPipeline" = "UniversalPipeline"
            "Queue" = "Transparent+18"
            "RenderType" = "Transparent"
            "IgnoreProjector" = "True"
        }

        Pass
        {
            Name "PixelTelegraphLine"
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
            SamplerState sampler_point_repeat;

            CBUFFER_START(UnityPerMaterial)
                float4 _MainTex_ST;
                float4 _BaseColor;
                float4 _CoreColor;
                float _ScrollSpeed;
                float _TileDensity;
                float _GlowIntensity;
            CBUFFER_END

            struct Attributes
            {
                float4 positionOS : POSITION;
                float2 uv : TEXCOORD0;
                half4 color : COLOR;
            };

            struct Varyings
            {
                float4 positionCS : SV_POSITION;
                float2 uv : TEXCOORD0;
                half4 color : COLOR;
            };

            Varyings Vert(Attributes input)
            {
                Varyings output;
                output.positionCS = TransformObjectToHClip(input.positionOS.xyz);
                output.uv = input.uv;
                output.color = input.color;
                return output;
            }

            half4 Frag(Varyings input) : SV_Target
            {
                float2 uv = float2(input.uv.x * max(0.1, _TileDensity) - _Time.y * _ScrollSpeed, input.uv.y);
                half4 tex = SAMPLE_TEXTURE2D(_MainTex, sampler_point_repeat, uv);
                clip(tex.a - 0.5h);

                half isCore = step(0.75h, tex.r);
                half4 col = lerp(_BaseColor, _CoreColor, isCore);
                half3 rgb = col.rgb * input.color.rgb * (half)_GlowIntensity;
                half alpha = col.a * input.color.a;
                return half4(rgb, alpha);
            }
            ENDHLSL
        }
    }

    FallBack Off
}
