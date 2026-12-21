Shader "Astropath/Celestial Surface"
{
    Properties
    {
        _BaseMap ("Surface Texture", 2D) = "white" {}
        _BaseColor ("Tint", Color) = (1, 1, 1, 1)
        _NightBrightness ("Night Brightness", Range(0, 1)) = 0.18
        [HideInInspector] _SolarDirection ("Solar Direction", Vector) = (0, 0, 0, 0)
        _SolarEmission ("Solar Emission", Range(0, 3)) = 0
    }
    SubShader
    {
        Tags { "RenderPipeline" = "UniversalPipeline" "RenderType" = "Opaque" "Queue" = "Transparent-100" }
        Pass
        {
            Name "CelestialSurface"
            Tags { "LightMode" = "UniversalForwardOnly" }
            Cull Back
            // Draw opaque celestial surfaces after the skybox to keep distant geometry visible.
            ZWrite On
            ZTest LEqual
            Blend One Zero

            HLSLPROGRAM
            #pragma vertex Vert
            #pragma fragment Frag
            #include "Packages/com.unity.render-pipelines.universal/ShaderLibrary/Core.hlsl"

            TEXTURE2D(_BaseMap);
            SAMPLER(sampler_BaseMap);
            CBUFFER_START(UnityPerMaterial)
                float4 _BaseMap_ST;
                float4 _BaseColor;
                float _NightBrightness;
                float4 _SolarDirection;
                float _SolarEmission;
            CBUFFER_END

            struct Attributes
            {
                float4 positionOS : POSITION;
                float3 normalOS : NORMAL;
                float2 uv : TEXCOORD0;
            };

            struct Varyings
            {
                float4 positionCS : SV_POSITION;
                float3 normalWS : TEXCOORD0;
                float2 uv : TEXCOORD1;
            };

            // Transforms the sphere geometry and its surface normal for diffuse lighting.
            Varyings Vert(Attributes input)
            {
                Varyings output;
                output.positionCS = TransformObjectToHClip(input.positionOS.xyz);
                output.normalWS = TransformObjectToWorldNormal(input.normalOS);
                output.uv = TRANSFORM_TEX(input.uv, _BaseMap);
                return output;
            }

            // Uses the body-specific sunlight direction so the illuminated hemisphere does not depend on camera position.
            float4 Frag(Varyings input) : SV_Target
            {
                float4 surface = SAMPLE_TEXTURE2D(_BaseMap, sampler_BaseMap, input.uv) * _BaseColor;
                if (_SolarEmission > 0.0) return float4(surface.rgb * _SolarEmission, 1.0);
                float3 solarDirection = _SolarDirection.w > 0.5 ? _SolarDirection.xyz : _MainLightPosition.xyz;
                float daylight = saturate(dot(normalize(input.normalWS), solarDirection));
                float illumination = lerp(_NightBrightness, 1.0, daylight);
                return float4(surface.rgb * illumination, 1.0);
            }
            ENDHLSL
        }
    }
    FallBack Off
}
