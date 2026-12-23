// Streaks of light that race past while the warp drive is on. Drawn on the inside of a tube around the ship.
Shader "SpaceGame/Warp"
{
    Properties
    {
        _Color("Color", Color) = (0.55, 0.8, 1, 1)
        _Length("Tube Length (m)", Float) = 600
        _Intensity("Intensity", Range(0, 1)) = 1
        _Travelled("Travelled", Float) = 0
    }

    SubShader
    {
        Tags { "Queue" = "Transparent" "RenderType" = "Transparent" "IgnoreProjector" = "True" "RenderPipeline" = "UniversalPipeline" }
        Blend One One
        Cull Off
        ZWrite Off

        Pass
        {
            Name "Warp"

            HLSLPROGRAM
            #pragma vertex Vert
            #pragma fragment Frag
            #include "Packages/com.unity.render-pipelines.universal/ShaderLibrary/Core.hlsl"

            CBUFFER_START(UnityPerMaterial)
                float4 _Color;
                float _Length;
                float _Intensity;
                float _Travelled;
            CBUFFER_END

            #include "Noise.hlsl"

            struct Varyings
            {
                float4 positionCS : SV_POSITION;
                float3 positionOS : TEXCOORD0;
            };

            Varyings Vert(float4 positionOS : POSITION)
            {
                Varyings output;
                output.positionOS = positionOS.xyz;
                output.positionCS = TransformObjectToHClip(positionOS.xyz);
                return output;
            }

            float4 Frag(Varyings input) : SV_Target
            {
                const float lanes = 260.0;
                float lane = (atan2(input.positionOS.y, input.positionOS.x) / TWO_PI + 0.5) * lanes;
                float along = input.positionOS.z / _Length + 0.5; // 0 is behind the ship, 1 is far ahead
                float light = 0.0;
                for (int i = 0; i < 2; i++)
                {
                    float number = floor(lane + i * 0.5);
                    float3 random = Hash3(float3(number, i * 31.0, 5.0));
                    float place = along * 1.6 + _Travelled * (0.8 + 0.6 * random.x) + random.y * 13.0;
                    float3 streak = Hash3(float3(number, floor(place), i * 17.0 + 3.0));
                    float inside = frac(place) / (0.2 + 0.6 * streak.y);
                    float shape = smoothstep(0.0, 0.1, inside) * smoothstep(1.0, 0.1, inside);
                    float across = abs(frac(lane + i * 0.5) - 0.5) * 2.0;
                    light += shape * smoothstep(0.7, 0.0, across) * step(streak.x, 0.3) * (0.3 + 0.7 * streak.z);
                }
                // Out of nothing far ahead, and gone behind the ship
                light *= smoothstep(1.0, 0.75, along) * smoothstep(0.0, 0.2, along);
                return float4(_Color.rgb * (light * _Intensity), 0.0);
            }
            ENDHLSL
        }
    }
}
