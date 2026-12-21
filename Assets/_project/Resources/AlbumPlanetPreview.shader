Shader "Astropath/Album Planet Preview"
{
    Properties
    {
        [PerRendererData] _MainTex ("Surface Texture", 2D) = "white" {}
        _Color ("Tint", Color) = (1,1,1,1)
        _Ringed ("Ringed planet", Float) = 0
        _PreviewYaw ("Preview rotation yaw", Float) = 0
        _PreviewPitch ("Preview rotation pitch", Float) = 0
        _PreviewLight ("Light direction", Vector) = (-0.5, 0.5, 0.85, 0)
        _PreviewAmbient ("Night brightness", Float) = 0.35
        _PreviewEmission ("Emission", Float) = 0
        _PreviewRim ("Atmospheric rim", Float) = 0
    }
    SubShader
    {
        Tags { "Queue"="Transparent" "RenderType"="Transparent" "IgnoreProjector"="True" }
        Cull Off
        ZWrite Off
        ZTest [unity_GUIZTestMode]
        Blend SrcAlpha OneMinusSrcAlpha
        Pass
        {
            CGPROGRAM
            #pragma target 3.0
            #pragma vertex vert
            #pragma fragment frag
            #pragma multi_compile_local _ UNITY_UI_CLIP_RECT
            #include "UnityCG.cginc"
            #include "UnityUI.cginc"

            sampler2D _MainTex;
            float4 _Color;
            float _Ringed;
            float _PreviewYaw, _PreviewPitch;
            float4 _PreviewLight;
            float _PreviewAmbient, _PreviewEmission, _PreviewRim;
            float4 _ClipRect;
            struct appdata { float4 vertex : POSITION; float2 uv : TEXCOORD0; float4 color : COLOR; };
            struct v2f { float4 vertex : SV_POSITION; float2 uv : TEXCOORD0; float4 color : COLOR; float4 worldPosition : TEXCOORD1; };

            // Passes the UI position, texture coordinates and canvas tint to the preview fragment shader.
            v2f vert(appdata input)
            {
                v2f output;
                output.vertex = UnityObjectToClipPos(input.vertex);
                output.worldPosition = input.vertex;
                output.uv = input.uv;
                output.color = input.color * _Color;
                return output;
            }

            // Projects the existing equirectangular celestial texture onto a lit sphere with a transparent background.
            float4 frag(v2f input) : SV_Target
            {
                float2 imagePoint = input.uv * 2.0 - 1.0;
                float2 p = imagePoint / lerp(1.0, 0.59, _Ringed);
                float radiusSquared = dot(p, p);
                float z = sqrt(max(0.0, 1.0 - radiusSquared));
                float3 n = float3(p, z);
                float sy, cy, sp, cp;
                sincos(_PreviewYaw, sy, cy);
                sincos(_PreviewPitch, sp, cp);
                float3 tilted = float3(n.x, cp * n.y - sp * n.z, sp * n.y + cp * n.z);
                float3 surfaceDirection = float3(cy * tilted.x + sy * tilted.z, tilted.y, -sy * tilted.x + cy * tilted.z);
                float2 uv = float2(frac(0.5 + atan2(surfaceDirection.x, surfaceDirection.z) / 6.2831853),
                    0.5 + asin(clamp(surfaceDirection.y, -1.0, 1.0)) / 3.14159265);
                // Longitude is periodic: remove the artificial derivative jump at the 0/1 texture seam.
                // Explicit gradients keep mip selection consistent on both sides of the same meridian.
                float2 uvDx = ddx(uv);
                float2 uvDy = ddy(uv);
                uvDx.x -= floor(uvDx.x + 0.5);
                uvDy.x -= floor(uvDy.x + 0.5);
                float4 surface = tex2Dgrad(_MainTex, uv, uvDx, uvDy);
                float daylight = saturate(dot(n, normalize(_PreviewLight.xyz)));
                float light = max(_PreviewEmission, lerp(_PreviewAmbient, 1.0, daylight));
                float rim = pow(saturate(1.0 - z), 3.0) * (0.18 + 0.82 * daylight) * _PreviewRim;
                float3 litSurface = surface.rgb * light + float3(0.20, 0.48, 1.0) * rim;
                float edge = 1.0 - smoothstep(0.97, 1.0, radiusSquared);
                float2 ringPoint = float2(0.94 * imagePoint.x + 0.342 * imagePoint.y,
                    -0.342 * imagePoint.x + 0.94 * imagePoint.y);
                float ringRadius = length(float2(ringPoint.x, ringPoint.y / 0.42));
                float ringAlpha = smoothstep(0.65, 0.68, ringRadius) * (1.0 - smoothstep(0.97, 1.0, ringRadius)) * _Ringed;
                ringAlpha *= 0.72 + 0.18 * sin(ringRadius * 105.0);
                float ringOver = ringAlpha * (ringPoint.y < 0.0 ? 1.0 : 1.0 - edge);
                float sphereAlpha = edge * (1.0 - ringOver);
                float alpha = sphereAlpha + ringOver;
                float3 color = (litSurface * sphereAlpha + float3(0.78, 0.67, 0.49) * ringOver) / max(alpha, 0.0001);
                #ifdef UNITY_UI_CLIP_RECT
                alpha *= UnityGet2DClipping(input.worldPosition.xy, _ClipRect);
                #endif
                return float4(color * input.color.rgb, alpha * input.color.a);
            }
            ENDCG
        }
    }
}
