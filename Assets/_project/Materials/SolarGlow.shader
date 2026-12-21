Shader "Astropath/Solar Glow"
{
    Properties
    {
        _GlowColor ("Glow Color", Color) = (1, 0.45, 0.12, 1)
        _GlowIntensity ("Glow Intensity", Range(0, 2)) = 0.8
    }
    SubShader
    {
        Tags { "RenderPipeline" = "UniversalPipeline" "RenderType" = "Transparent" "Queue" = "Transparent-200" }
        Pass
        {
            Name "SolarGlow"
            Tags { "LightMode" = "UniversalForwardOnly" }
            Cull Off
            // Draw the halo before the opaque celestial surfaces so it remains behind them.
            ZWrite Off
            ZTest LEqual
            Blend One One

            HLSLPROGRAM
            #pragma vertex Vert
            #pragma fragment Frag
            #include "Packages/com.unity.render-pipelines.universal/ShaderLibrary/Core.hlsl"

            CBUFFER_START(UnityPerMaterial)
                float4 _GlowColor;
                float _GlowIntensity;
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

            // Transforms the camera-facing solar halo without particle simulation.
            Varyings Vert(Attributes input)
            {
                Varyings output;
                output.positionCS = TransformObjectToHClip(input.positionOS.xyz);
                output.uv = input.uv;
                return output;
            }

            // Adds a soft amber glow that reaches zero at the outer edge of the billboard.
            float4 Frag(Varyings input) : SV_Target
            {
                float radialDistance = length(input.uv * 2.0 - 1.0);
                float falloff = saturate(1.0 - radialDistance);
                float brightness = falloff * falloff * falloff * _GlowIntensity;
                return float4(_GlowColor.rgb * brightness, 0.0);
            }
            ENDHLSL
        }
    }
    FallBack Off
}
