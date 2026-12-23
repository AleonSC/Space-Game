// Procedural sky: stars, a faint galactic band and the sun. Turns with the ship through _SkyRotation.
Shader "SpaceGame/Starfield"
{
    Properties
    {
        [HDR] _SunColor("Sun Color", Color) = (14, 12.5, 10.5, 1)
        _StarBrightness("Star Brightness", Range(0, 5)) = 1.6
        _NebulaBrightness("Nebula Brightness", Range(0, 2)) = 0.55
        _NebulaColorA("Nebula Color A", Color) = (0.10, 0.16, 0.38, 1)
        _NebulaColorB("Nebula Color B", Color) = (0.38, 0.13, 0.26, 1)
    }

    SubShader
    {
        Tags { "Queue" = "Background" "RenderType" = "Background" "PreviewType" = "Skybox" "RenderPipeline" = "UniversalPipeline" }
        Cull Off
        ZWrite Off

        Pass
        {
            Name "Starfield"

            HLSLPROGRAM
            #pragma target 3.0
            #pragma vertex Vert
            #pragma fragment Frag
            #include "Packages/com.unity.render-pipelines.universal/ShaderLibrary/Core.hlsl"

            CBUFFER_START(UnityPerMaterial)
                float4 _SunColor;
                float4 _NebulaColorA;
                float4 _NebulaColorB;
                float _StarBrightness;
                float _NebulaBrightness;
            CBUFFER_END

            #include "Sky.hlsl"

            struct Attributes
            {
                float4 positionOS : POSITION;
                UNITY_VERTEX_INPUT_INSTANCE_ID
            };

            struct Varyings
            {
                float4 positionCS : SV_POSITION;
                float3 direction : TEXCOORD0;
                UNITY_VERTEX_OUTPUT_STEREO
            };

            Varyings Vert(Attributes input)
            {
                Varyings output;
                UNITY_SETUP_INSTANCE_ID(input);
                UNITY_INITIALIZE_VERTEX_OUTPUT_STEREO(output);
                output.positionCS = TransformObjectToHClip(input.positionOS.xyz);
                // Unity draws the sky after the planets, and not quite as far away as possible: it would cover
                // everything that is more than about 100 km away.
                output.positionCS.z = UNITY_RAW_FAR_CLIP_VALUE * output.positionCS.w;
                output.direction = input.positionOS.xyz;
                return output;
            }

            float4 Frag(Varyings input) : SV_Target
            {
                float3 direction = SkyDirection(input.direction);
                float pixel = max(length(ddx(direction)), length(ddy(direction)));
                return float4(SkyColor(direction, pixel), 1.0);
            }
            ENDHLSL
        }
    }
}
