// Glow around a planet. Drawn on a sphere slightly larger than the ground; the strength depends on how
// close each view ray passes to the surface.
Shader "SpaceGame/Atmosphere"
{
    Properties
    {
        _Color("Color", Color) = (0.35, 0.65, 1, 1)
        _Strength("Strength", Range(0, 4)) = 1.3
        _ShellScale("Shell Radius / Planet Radius", Float) = 1.06
    }

    SubShader
    {
        Tags { "Queue" = "Transparent-10" "RenderType" = "Transparent" "IgnoreProjector" = "True" "RenderPipeline" = "UniversalPipeline" }
        Blend One One
        Cull Back
        ZWrite Off

        Pass
        {
            Name "Atmosphere"

            HLSLPROGRAM
            #pragma vertex Vert
            #pragma fragment Frag
            #include "Packages/com.unity.render-pipelines.universal/ShaderLibrary/Core.hlsl"

            CBUFFER_START(UnityPerMaterial)
                float4 _Color;
                float _Strength;
                float _ShellScale;
            CBUFFER_END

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
                float3 center = TransformObjectToWorld(float3(0, 0, 0));
                float shellRadius = length(TransformObjectToWorldDir(float3(1, 0, 0), false));
                float groundRadius = shellRadius / _ShellScale;

                float3 ray = normalize(input.positionWS - _WorldSpaceCameraPos);
                float3 toCenter = center - _WorldSpaceCameraPos;
                float3 closest = _WorldSpaceCameraPos + ray * dot(toCenter, ray) - center;
                float height = length(closest) / groundRadius; // 1 at the horizon

                float overGround = pow(saturate(height), 5.0) * 0.55;
                float aboveHorizon = 1.0 - smoothstep(1.0, _ShellScale, height);
                float density = height < 1.0 ? overGround : aboveHorizon * 0.55;

                float3 normal = normalize(input.positionWS - center);
                float daylight = smoothstep(-0.25, 0.45, dot(normal, _MainLightPosition.xyz));
                return float4(_Color.rgb * _MainLightColor.rgb * (density * daylight * _Strength * 0.4), 0.0);
            }
            ENDHLSL
        }
    }
}
