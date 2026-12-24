// The sky of a planet, seen from the ground as well as from space. Drawn on the inside of a sphere around the planet.
// Where the ground is behind the air, Planet.shader draws the air.
Shader "SpaceGame/Atmosphere"
{
    Properties
    {
        [HDR] _SunColor("Sun Color, same as the sky", Color) = (14, 12.5, 10.5, 1)
        [HideInInspector] _Planet("Planet", Vector) = (0, 0, 0, 1)
        [HideInInspector] _Turn("Turn", Vector) = (0, 0, 0, 1)
        [HideInInspector] _AirDepth("Air Depth", Vector) = (0, 0, 0, 0)
        [HideInInspector] _AirHeight("Air Height", Float) = 0.02
        [HideInInspector] _Clouds("Clouds", Float) = 0
        [HideInInspector] _CloudHeight("Cloud Height", Float) = 0.04
    }

    SubShader
    {
        Tags { "Queue" = "Transparent-10" "RenderType" = "Transparent" "IgnoreProjector" = "True" "RenderPipeline" = "UniversalPipeline" }
        Blend One OneMinusSrcAlpha
        Cull Front
        ZWrite Off

        Pass
        {
            Name "Atmosphere"

            HLSLPROGRAM
            #pragma target 3.5
            #pragma vertex Vert
            #pragma fragment Frag
            #include "Packages/com.unity.render-pipelines.universal/ShaderLibrary/Core.hlsl"

            CBUFFER_START(UnityPerMaterial)
                float4 _SunColor;
                float4 _Planet;
                float4 _Turn;
                float4 _AirDepth;
                float _AirHeight;
                float _Clouds;
                float _CloudHeight;
            CBUFFER_END

            #include "Air.hlsl"

            struct Varyings
            {
                float4 positionCS : SV_POSITION;
                float3 positionWS : TEXCOORD0;
            };

            Varyings Vert(float4 positionOS : POSITION)
            {
                Varyings output;
                output.positionWS = TransformObjectToWorld(positionOS.xyz);
                output.positionCS = TransformWorldToHClip(output.positionWS);
                return output;
            }

            float4 Frag(Varyings input) : SV_Target
            {
                float3 ray = normalize(input.positionWS - _WorldSpaceCameraPos);
                float3 eye = (_WorldSpaceCameraPos - _Planet.xyz) / _Planet.w;
                float pixel = max(length(ddx(ray)), length(ddy(ray)));

                float3 light, through;
                ThroughAir(eye, ray, 1e6, pixel, 16, light, through);

                // Your eyes get used to a bright sky, and don't see the stars behind it any more. But they do see the sun.
                float dazzle = saturate(dot(light, 0.33) * 9.0);
                float left = dot(through, 0.3333);
                float size = _SunDisc.w, off = length(ray - _ToSun.xyz);
                float disc = (1.0 - smoothstep(size * 0.97, size * 1.02 + pixel, off)) * min(1.0, 0.02 / max(size, 1e-4));
                light += _SunColor.rgb * through * (disc * dazzle);
                return float4(light, 1.0 - left * (1.0 - dazzle));
            }
            ENDHLSL
        }
    }
}
