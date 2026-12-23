// Engine plume: bright at the nozzle, fading along its length and towards its edges.
Shader "SpaceGame/Exhaust"
{
    Properties
    {
        _Color("Outer Color", Color) = (0.12, 0.4, 1, 1)
        _CoreColor("Core Color", Color) = (0.7, 0.92, 1, 1)
        _Intensity("Intensity", Float) = 1
        _PlumeLength("Plume Length (m)", Float) = 7
    }

    SubShader
    {
        Tags { "Queue" = "Transparent" "RenderType" = "Transparent" "IgnoreProjector" = "True" "RenderPipeline" = "UniversalPipeline" }
        Blend One One
        Cull Off
        ZWrite Off

        Pass
        {
            Name "Exhaust"

            HLSLPROGRAM
            #pragma vertex Vert
            #pragma fragment Frag
            #include "Packages/com.unity.render-pipelines.universal/ShaderLibrary/Core.hlsl"

            CBUFFER_START(UnityPerMaterial)
                float4 _Color;
                float4 _CoreColor;
                float _Intensity;
                float _PlumeLength;
            CBUFFER_END

            struct Attributes
            {
                float4 positionOS : POSITION;
                float3 normalOS : NORMAL;
                float2 uv : TEXCOORD0; // y is metres from the nozzle
            };

            struct Varyings
            {
                float4 positionCS : SV_POSITION;
                float3 normalWS : TEXCOORD0;
                float3 viewWS : TEXCOORD1;
                float along : TEXCOORD2;
            };

            Varyings Vert(Attributes input)
            {
                Varyings output;
                float3 positionWS = TransformObjectToWorld(input.positionOS.xyz);
                output.positionCS = TransformWorldToHClip(positionWS);
                output.normalWS = TransformObjectToWorldNormal(input.normalOS);
                output.viewWS = GetWorldSpaceViewDir(positionWS);
                output.along = input.uv.y / _PlumeLength;
                return output;
            }

            float4 Frag(Varyings input) : SV_Target
            {
                float facing = abs(dot(normalize(input.normalWS), normalize(input.viewWS)));
                float fade = saturate(1.0 - input.along);
                float strength = fade * fade * facing * facing;
                float3 color = lerp(_Color.rgb, _CoreColor.rgb, strength);
                return float4(color * (strength * _Intensity), 0.0);
            }
            ENDHLSL
        }
    }
}
