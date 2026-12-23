// The ground of a planet. Used for the whole planet as a smooth ball, seen from far away, and for the patches of
// detailed ground around the ship. Both show the same map, so one can take over from the other.
Shader "SpaceGame/Planet"
{
    Properties
    {
        [NoScaleOffset] _BaseMap("Map (alpha: land)", 2D) = "gray" {}
        [NoScaleOffset][Normal] _BumpMap("Hills on the Map", 2D) = "bump" {}
        [NoScaleOffset] _DetailMap("Ground up close", 2D) = "gray" {}
        [NoScaleOffset][Normal] _DetailBump("Ground up close, bumps", 2D) = "bump" {}
        _DetailStrength("Detail Strength", Range(0, 2)) = 1
        [HideInInspector] _Planet("Planet", Vector) = (0, 0, 0, 1)
        [HideInInspector] _AirDepth("Air Depth", Vector) = (0, 0, 0, 0)
        [HideInInspector] _AirHeight("Air Height", Float) = 0.02
        [HideInInspector] _Clouds("Clouds", Float) = 0
        [HideInInspector] _CloudHeight("Cloud Height", Float) = 0.04
    }

    SubShader
    {
        Tags { "Queue" = "Geometry+10" "RenderType" = "Opaque" "RenderPipeline" = "UniversalPipeline" }

        Pass
        {
            Name "Planet"
            Tags { "LightMode" = "UniversalForward" }

            HLSLPROGRAM
            #pragma target 3.5
            #pragma vertex Vert
            #pragma fragment Frag
            #pragma shader_feature_local _GROUND
            #pragma multi_compile _ _MAIN_LIGHT_SHADOWS _MAIN_LIGHT_SHADOWS_CASCADE _MAIN_LIGHT_SHADOWS_SCREEN
            #pragma multi_compile_fragment _ _ADDITIONAL_LIGHTS
            #pragma multi_compile_fragment _ _SHADOWS_SOFT _SHADOWS_SOFT_LOW _SHADOWS_SOFT_MEDIUM _SHADOWS_SOFT_HIGH
            #pragma multi_compile_fragment _ _CLUSTER_LIGHT_LOOP
            #include "Packages/com.unity.render-pipelines.universal/ShaderLibrary/Core.hlsl"
            #include "Packages/com.unity.render-pipelines.universal/ShaderLibrary/Lighting.hlsl"

            CBUFFER_START(UnityPerMaterial)
                float4 _Planet;
                float4 _AirDepth;
                float _AirHeight;
                float _Clouds;
                float _CloudHeight;
                float _DetailStrength;
            CBUFFER_END

            #include "Air.hlsl"

            TEXTURE2D(_BaseMap);
            SAMPLER(sampler_BaseMap);
            TEXTURE2D(_BumpMap);
            SAMPLER(sampler_BumpMap);
            TEXTURE2D(_DetailMap);
            SAMPLER(sampler_DetailMap);
            TEXTURE2D(_DetailBump);
            SAMPLER(sampler_DetailBump);

            struct Attributes
            {
                float4 positionOS : POSITION;
                float3 normalOS : NORMAL;
                float4 color : COLOR;       // ground only. Alpha: 1 is land, 0 is water
                float4 detail : TEXCOORD0;  // ground only. Metres, and how much the colour counts compared to the map
            };

            struct Varyings
            {
                float4 positionCS : SV_POSITION;
                float3 positionWS : TEXCOORD0;
                float3 normalWS : TEXCOORD1;
                #if defined(_GROUND)
                float4 color : TEXCOORD2;
                float4 detail : TEXCOORD3;
                #endif
            };

            Varyings Vert(Attributes input)
            {
                Varyings output;
                output.positionWS = TransformObjectToWorld(input.positionOS.xyz);
                output.positionCS = TransformWorldToHClip(output.positionWS);
                output.normalWS = TransformObjectToWorldNormal(input.normalOS);
                #if defined(_GROUND)
                output.color = input.color;
                output.detail = input.detail;
                #endif
                return output;
            }

            #if defined(_GROUND)
            // From three sides, so it is not stretched on slopes. In universe space.
            float3 DetailColor(float3 place, float3 sides, float repeat)
            {
                return SAMPLE_TEXTURE2D(_DetailMap, sampler_DetailMap, place.zy / repeat).rgb * sides.x +
                       SAMPLE_TEXTURE2D(_DetailMap, sampler_DetailMap, place.xz / repeat).rgb * sides.y +
                       SAMPLE_TEXTURE2D(_DetailMap, sampler_DetailMap, place.xy / repeat).rgb * sides.z;
            }

            float3 DetailNormal(float3 place, float3 sides, float repeat)
            {
                float2 x = UnpackNormal(SAMPLE_TEXTURE2D(_DetailBump, sampler_DetailBump, place.zy / repeat)).xy * sides.x;
                float2 y = UnpackNormal(SAMPLE_TEXTURE2D(_DetailBump, sampler_DetailBump, place.xz / repeat)).xy * sides.y;
                float2 z = UnpackNormal(SAMPLE_TEXTURE2D(_DetailBump, sampler_DetailBump, place.xy / repeat)).xy * sides.z;
                return float3(y.x + z.x, x.y + z.y, x.x + y.y);
            }
            #endif

            // Small waves, moving in several directions. The slopes, along x and z of a flat sea.
            float2 Waves(float2 place, float pixel)
            {
                float2 slope = 0.0;
                float size = 9.0;
                float2 heading = float2(0.8, 0.6);
                for (int i = 0; i < 6; i++)
                {
                    float phase = dot(place, heading) / size * 6.283 + _Time.y * 2.2 * (1.0 + i * 0.35);
                    float bend = ValueNoise(float3(place / size * 0.37, i * 7.0 + _Time.y * 0.1)) * 9.0;
                    slope += heading * (cos(phase + bend) * 0.05 * saturate(size / pixel * 0.25 - 0.3));
                    heading = float2(heading.x * -0.23 - heading.y * 0.97, heading.x * 0.97 - heading.y * 0.23);
                    size *= 0.62;
                }
                return slope;
            }

            // Everything that lights the ground, without the air in between.
            float3 Lit(float3 albedo, float land, float3 normal, float3 up, float3 place, float3 ray, float pixel, Varyings input)
            {
                float shadow = MainLightRealtimeShadow(TransformWorldToShadowCoord(input.positionWS));
                shadow = lerp(shadow, 1.0, GetMainLightShadowFade(input.positionWS));
                float3 toSun = _ToSun.xyz;
                // The clouds over this place, where the sun comes through them
                float3 cloudPlace = normalize(place + toSun * (_CloudHeight / max(dot(up, toSun), 0.15)));
                float3 sun = SunAt(place) * _SunLight.rgb * (shadow * (1.0 - 0.75 * CloudCover(cloudPlace, max(pixel, 0.004))));
                float3 sky = SkyLight(place);

                float facing = saturate(dot(normal, toSun));
                float3 light = albedo * (sun * facing + sky * (0.6 + 0.4 * dot(normal, up)) + _SunLight.rgb * 0.004);

                // Water mirrors the sun and the sky
                float3 halfway = normalize(toSun - ray);
                float glint = pow(saturate(dot(normal, halfway)), 420.0) * 26.0 + pow(saturate(dot(normal, halfway)), 60.0) * 0.35;
                float mirror = 0.02 + 0.98 * pow(1.0 - saturate(dot(normal, -ray)), 5.0);
                light += (1.0 - land) * (sun * glint * (0.05 + mirror) * saturate(facing * 4.0) + sky * mirror * 1.5);

                // The ship's lamps, and the lamp on the helmet
                #if defined(_ADDITIONAL_LIGHTS)
                InputData inputData = (InputData)0;
                inputData.positionWS = input.positionWS;
                inputData.normalizedScreenSpaceUV = GetNormalizedScreenSpaceUV(input.positionCS);
                uint pixelLightCount = GetAdditionalLightsCount();
                LIGHT_LOOP_BEGIN(pixelLightCount)
                    Light lamp = GetAdditionalLight(lightIndex, input.positionWS);
                    light += albedo * lamp.color * (lamp.distanceAttenuation * saturate(dot(normal, lamp.direction)));
                LIGHT_LOOP_END
                #endif
                return light;
            }

            float4 Frag(Varyings input) : SV_Target
            {
                float3 place = (input.positionWS - _Planet.xyz) / _Planet.w;
                float3 up = normalize(place), normal = normalize(input.normalWS);
                float3 eye = (_WorldSpaceCameraPos - _Planet.xyz) / _Planet.w;
                float3 ray = normalize(input.positionWS - _WorldSpaceCameraPos);
                float pixel = max(length(ddx(ray)), length(ddy(ray)));

                // Where it is on the map. The map has no turn in it, it is the same as universe space.
                float3 direction = normalize(mul((float3x3)_SkyRotation, up));
                float2 uv = float2(1.0 - atan2(direction.z, direction.x) / TWO_PI, acos(clamp(-direction.y, -1.0, 1.0)) / PI);
                float2 across = ddx(uv), down = ddy(uv);
                across.x -= round(across.x); // at the seam
                down.x -= round(down.x);
                float4 map = SAMPLE_TEXTURE2D_GRAD(_BaseMap, sampler_BaseMap, uv, across, down);
                float3 albedo = map.rgb;
                float land = map.a;

                #if defined(_GROUND)
                albedo = lerp(albedo, input.color.rgb, input.detail.w);
                land = lerp(land, input.color.a, input.detail.w);
                float3 toUniverse = mul((float3x3)_SkyRotation, normal);
                float3 sides = pow(abs(toUniverse), 4.0);
                sides /= sides.x + sides.y + sides.z;
                float metres = distance(input.positionWS, _WorldSpaceCameraPos);
                float close = saturate(1.0 - metres / 90.0) * _DetailStrength, wider = saturate(1.0 - metres / 1500.0) * _DetailStrength;
                if (wider > 0.0)
                {
                    float3 fine = DetailColor(input.detail.xyz, sides, 2.0), coarse = DetailColor(input.detail.xyz, sides, 16.0);
                    float3 bumps = DetailNormal(input.detail.xyz, sides, 2.0) * close + DetailNormal(input.detail.xyz, sides, 16.0) * (wider * 0.5);
                    // The sum of the texture's colours is about 1.4 on average
                    float3 rough = lerp(1.0, dot(coarse, 0.7), wider * 0.8) * max(0.3, lerp(1.0, dot(fine, 1.4) - 1.0, close));
                    albedo *= lerp(1.0, rough, land);
                    normal = normalize(normal + mul(bumps * (land * 1.4), (float3x3)_SkyRotation));
                }
                if (land < 0.99)
                {
                    // Waves, on whatever is flat here
                    float3 side = normalize(cross(up, abs(up.y) < 0.9 ? float3(0.0, 1.0, 0.0) : float3(1.0, 0.0, 0.0))), ahead = cross(side, up);
                    float3 sea = mul(input.detail.xyz, (float3x3)_SkyRotation);
                    float2 slope = Waves(float2(dot(sea, side), dot(sea, ahead)), pixel * metres / max(abs(dot(ray, up)), 0.05));
                    normal = normalize(lerp(up + side * slope.x + ahead * slope.y, normal, land));
                }
                #else
                float3 bump = UnpackNormal(SAMPLE_TEXTURE2D_GRAD(_BumpMap, sampler_BumpMap, uv, across, down));
                float3 east = normalize(cross(float3(0.0, 1.0, 1e-4), direction)), north = cross(direction, east);
                normal = normalize(mul(direction * bump.z + east * bump.x + north * bump.y, (float3x3)_SkyRotation));
                #endif

                float3 color = Lit(albedo, land, normal, up, place, ray, pixel, input);

                float3 light, through;
                ThroughAir(eye, ray, distance(place, eye), pixel, 10, light, through);
                return float4(color * through + light, 1.0);
            }
            ENDHLSL
        }
    }
}
