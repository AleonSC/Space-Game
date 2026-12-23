// A black hole. Follows each view ray as gravity bends it, through the glowing disc and on to the stars behind it.
// The planets are so far away that they would be smaller than a pixel there. Drawn on the inside of a sphere around
// the hole. The bending fades out towards the edge of that sphere, so there is no seam. Lengths are in horizon radii.
Shader "SpaceGame/Black Hole"
{
    Properties
    {
        _LensRadius("Lens Radius", Float) = 15
        _DiscInner("Disc Inner Radius", Float) = 2.7
        _DiscOuter("Disc Outer Radius", Float) = 8
        _DiscHot("Disc Color, Hot", Color) = (1, 0.87, 0.66, 1)
        _DiscCool("Disc Color, Cool", Color) = (1, 0.43, 0.10, 1)
        _DiscBrightness("Disc Brightness", Range(0, 10)) = 1.6
        _RingGlow("Inner Ring Glow", Range(0, 10)) = 1.5
        _DiscSpeed("Disc Speed", Range(0, 10)) = 3

        [Header(Same as the sky)]
        [HDR] _SunColor("Sun Color", Color) = (14, 12.5, 10.5, 1)
        _StarBrightness("Star Brightness", Range(0, 5)) = 1.6
        _NebulaBrightness("Nebula Brightness", Range(0, 2)) = 0.55
        _NebulaColorA("Nebula Color A", Color) = (0.10, 0.16, 0.38, 1)
        _NebulaColorB("Nebula Color B", Color) = (0.38, 0.13, 0.26, 1)
    }

    SubShader
    {
        // Before the planets' air and rings, which are always closer
        Tags { "Queue" = "Transparent-20" "RenderType" = "Transparent" "IgnoreProjector" = "True" "RenderPipeline" = "UniversalPipeline" }
        Blend SrcAlpha OneMinusSrcAlpha
        Cull Front
        ZWrite Off

        Pass
        {
            Name "Black Hole"

            HLSLPROGRAM
            #pragma target 3.5
            #pragma vertex Vert
            #pragma fragment Frag
            #include "Packages/com.unity.render-pipelines.universal/ShaderLibrary/Core.hlsl"

            CBUFFER_START(UnityPerMaterial)
                float4 _SunColor;
                float4 _NebulaColorA;
                float4 _NebulaColorB;
                float4 _DiscHot;
                float4 _DiscCool;
                float _StarBrightness;
                float _NebulaBrightness;
                float _LensRadius;
                float _DiscInner;
                float _DiscOuter;
                float _DiscBrightness;
                float _DiscSpeed;
                float _RingGlow;
            CBUFFER_END

            #include "Sky.hlsl"

            // Global, set by BlackHole.cs. 0 is far away. At 1 the ship is at the horizon and all of the sky is gone.
            float _HoleDepth;

            struct Varyings
            {
                float4 positionCS : SV_POSITION;
                float3 positionWS : TEXCOORD0;
            };

            Varyings Vert(float4 positionOS : POSITION)
            {
                Varyings output;
                // It is far bigger than what the camera can see. So everything is moved along the view rays to where it is
                // behind all of the planets.
                float3 ray = TransformObjectToWorld(positionOS.xyz) - _WorldSpaceCameraPos;
                output.positionWS = _WorldSpaceCameraPos + normalize(ray) * 400000.0;
                output.positionCS = TransformWorldToHClip(output.positionWS);
                return output;
            }

            // Streaks in the disc, around 0.5. Leaves out what is finer than a pixel.
            float Streaks(float2 around, float radius, float seed, float pixel)
            {
                float sum = 0.5, weight = 0.55, frequency = 1.6;
                for (int i = 0; i < 4; i++)
                {
                    float visible = saturate(1.5 - frequency * pixel * 3.0);
                    sum += (ValueNoise(float3(around * frequency * 1.3, radius * frequency + seed)) - 0.5) * weight * visible;
                    frequency *= 2.3;
                    weight *= 0.62;
                }
                return saturate(sum);
            }

            // Light (rgb) and cover (a) of the disc, where a ray going in this direction crosses it.
            float4 Disc(float3 position, float3 direction, float pixel)
            {
                float radius = length(position);
                float across = saturate((radius - _DiscInner) / (_DiscOuter - _DiscInner));
                float edge = smoothstep(0.0, 0.05, across) * smoothstep(1.0, 0.45, across);

                // The inside overtakes the outside, which would wind the streaks up without end. So there are
                // two sets of them, that fade in and out in turn and start over while they are invisible.
                const float period = 24.0;
                float turnRate = _DiscSpeed / (radius * sqrt(radius));
                float streaks = 0.0;
                for (int i = 0; i < 2; i++)
                {
                    float phase = frac(_Time.y / period + i * 0.5);
                    float angle = turnRate * (phase - 0.5) * period;
                    float s = sin(angle), c = cos(angle);
                    float2 around = float2(position.x * c + position.z * s, position.z * c - position.x * s) / radius;
                    streaks += Streaks(around, radius, i * 37.0, pixel) * (1.0 - abs(phase * 2.0 - 1.0));
                }

                // The side that comes towards you looks brighter and hotter than the side that moves away.
                float3 motion = float3(-position.z, 0.0, position.x) / radius;
                float speed = sqrt(0.5 / max(radius - 1.0, 1.0));
                float shift = sqrt(1.0 - speed * speed) / (1.0 + speed * dot(motion, direction));

                float heat = pow(abs(_DiscInner / radius), 0.9) * shift;
                float3 color = lerp(_DiscCool.rgb, _DiscHot.rgb, saturate(heat * 1.15 - 0.25));
                float detail = lerp(0.15, 1.7, streaks * streaks * (3.0 - 2.0 * streaks));
                float strength = heat * heat * shift * detail * _DiscBrightness;
                strength /= 1.0 + strength * 0.15; // keeps the glow around the bright side in check
                return float4(color * strength, saturate(edge * (0.35 + detail)));
            }

            float4 Frag(Varyings input) : SV_Target
            {
                float3 eye = TransformWorldToObject(_WorldSpaceCameraPos) * _LensRadius;
                float3 straight = TransformWorldToObjectDir(input.positionWS - _WorldSpaceCameraPos);
                if (_HoleDepth > 0.998) return float4(0.0, 0.0, 0.0, 1.0);

                // Close to the horizon the light from outside comes in from straight above, in an ever narrower beam.
                float3 up = normalize(eye);
                float3 ray = normalize(straight - up * (dot(straight, up) * _HoleDepth));
                eye *= max(1.0, 1.05 / length(eye));
                float rayPixel = max(length(ddx(ray)), length(ddy(ray)));

                // Start where the ray enters the sphere, or at the eye if that is inside.
                float middle = -dot(eye, ray);
                float3 closest = eye + ray * middle;
                float halfWay = _LensRadius * _LensRadius - dot(closest, closest);
                clip(halfWay);
                float entry = max(0.0, middle - sqrt(max(0.0, halfWay)));
                float3 position = eye + ray * entry;
                float3 velocity = ray;
                float travelled = entry;

                // Light near a black hole moves like a particle that is pulled in with 1.5 h^2 / r^4.
                float3 momentum = cross(position, velocity);
                float pull = 1.5 * dot(momentum, momentum);

                float3 light = 0.0;
                float through = 1.0;  // how much of what is behind still gets to the eye
                float circling = 0.0; // how long the ray stays where light can go in circles
                float unhidden = 1.0; // how much of the disc is not in front of that
                int crossings = 0;
                [loop] for (int i = 0; i < 150; i++)
                {
                    float radius = length(position);
                    if (radius < 1.0) { through = 0.0; break; }
                    if (radius >= _LensRadius && dot(position, velocity) > 0.0) break;

                    float stride = clamp(radius * 0.1, 0.05, 1.0);
                    float fade = 1.0 - smoothstep(0.4, 1.0, radius / _LensRadius);
                    float squared = radius * radius;
                    velocity -= position * (pull * fade * stride / (squared * squared * radius));

                    float offCircle = (radius - 1.5) * 6.0;
                    circling += stride * exp(-offCircle * offCircle);
                    if (radius < 2.0) unhidden = through;

                    float3 next = position + velocity * stride;
                    if (position.y * next.y < 0.0 && crossings < 3)
                    {
                        float part = position.y / (position.y - next.y);
                        float3 crossing = lerp(position, next, part);
                        float crossingRadius = length(crossing);
                        if (crossingRadius > _DiscInner && crossingRadius < _DiscOuter)
                        {
                            crossings++;
                            float4 disc = Disc(crossing, normalize(velocity), rayPixel * (travelled + stride * part));
                            light += disc.rgb * (disc.a * through);
                            through *= 1.0 - disc.a;
                        }
                    }
                    position = next;
                    travelled += stride;
                }
                if (length(position) < 3.0) through = 0.0; // still circling

                // Light that went around the hole more than once makes a thin ring. It is much finer than a pixel,
                // so its glow is drawn instead of the disc's countless tiny images.
                float ring = smoothstep(0.9, 3.0, circling);
                light += _DiscHot.rgb * (ring * ring * _RingGlow * unhidden);

                float3 direction = normalize(velocity);
                float bending = length(direction - straight);
                float3 directionWS = TransformObjectToWorldDir(direction);
                float3 skyDirection = SkyDirection(directionWS);
                float pixel = max(length(ddx(skyDirection)), length(ddy(skyDirection)));
                // Next to the shadow the whole sky is squeezed together. One star per pixel would be grainy there.
                float squeezed = saturate(0.004 / max(pixel, 1e-6));
                pixel = min(pixel, 0.004);

                float3 behind = SkyColor(skyDirection, pixel) * squeezed;

                // Where light is hardly bent, leave what is already on the screen.
                float cover = max(smoothstep(0.0005, 0.003, bending), max(1.0 - through, saturate(_HoleDepth * 20.0)));
                return float4((light + behind * through) * saturate((1.0 - _HoleDepth) * 25.0), cover);
            }
            ENDHLSL
        }
    }
}
