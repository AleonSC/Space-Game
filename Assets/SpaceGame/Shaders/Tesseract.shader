// The inside of the black hole: an endless lattice of bookcases that run on as lines of light, in three directions.
// Follows each view ray through the lattice. Drawn on the inside of a sphere around the ship.
// The beams get thinner towards the ship and the camera, so they never touch. Lengths are in metres.
Shader "SpaceGame/Tesseract"
{
    Properties
    {
        [NoScaleOffset] _Books("Bookcase (A: light shining through)", 2D) = "gray" {}
        _Spacing("Distance between Beams", Float) = 90
        _Thickness("Beam Thickness", Float) = 22
        _Shelves("Part with Books", Range(0, 1)) = 0.5
        _Sight("Sight", Float) = 290
        _SurfaceColor("Light on the Books", Color) = (1, 0.80, 0.60, 1)
        _WarmLight("Light from Rooms, Evening", Color) = (1, 0.74, 0.46, 1)
        _ColdLight("Light from Rooms, Day", Color) = (0.80, 0.88, 1, 1)
        _RoomLight("Light from Rooms, Strength", Range(0, 10)) = 1.7
        _HazeColor("Haze", Color) = (0.30, 0.21, 0.135, 1)
        _WayOutColor("Way Out", Color) = (1, 0.90, 0.74, 1)
    }

    SubShader
    {
        Tags { "Queue" = "Transparent-10" "RenderType" = "Transparent" "IgnoreProjector" = "True" "RenderPipeline" = "UniversalPipeline" }
        Blend One OneMinusSrcAlpha
        Cull Front
        ZWrite Off

        Pass
        {
            Name "Tesseract"

            HLSLPROGRAM
            #pragma target 3.5
            #pragma vertex Vert
            #pragma fragment Frag
            #include "Packages/com.unity.render-pipelines.universal/ShaderLibrary/Core.hlsl"

            CBUFFER_START(UnityPerMaterial)
                float4 _SurfaceColor;
                float4 _WarmLight;
                float4 _ColdLight;
                float4 _HazeColor;
                float4 _WayOutColor;
                float _Spacing;
                float _Thickness;
                float _Shelves;
                float _Sight;
                float _RoomLight;
            CBUFFER_END

            TEXTURE2D(_Books);

            // Global, set by Tesseract.cs
            float4x4 _TesseractFrame; // world space to the space of the lattice
            float4 _TesseractShip;    // where the ship is in the lattice (xyz) and how far it reaches (w)
            float4 _TesseractWayOut;  // where the light is in the lattice
            float4 _TesseractState;   // x: how visible it all is, y: the lattice starts at this z,
                                      // z: 1 when nothing else is left behind it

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

            float Random(float3 p)
            {
                p = frac(p * 0.1031);
                p += dot(p, p.zyx + 31.32);
                return frac((p.x + p.y) * p.z);
            }

            // Distance to a square beam, for a point at these distances from its middle.
            float ToBeam(float2 offset, float size)
            {
                float2 outside = offset - size;
                return length(max(outside, 0.0)) + min(max(outside.x, outside.y), 0.0);
            }

            // What a beam looks like: bookcases, and between them the last books drawn out into lines.
            float3 Surface(float3 place, float3 ray, float3 rayX, float3 rayY, float travelled, float size, int axis)
            {
                float3 whole = frac(place / _Spacing + 0.5) - 0.5; // from the closest lattice plane
                float3 halves = frac(place / _Spacing) - 0.5;      // from the plane half way between two
                float3 along = axis == 0 ? float3(1.0, 0.0, 0.0) : axis == 1 ? float3(0.0, 1.0, 0.0) : float3(0.0, 0.0, 1.0);
                float3 sideA = axis == 0 ? float3(0.0, 1.0, 0.0) : axis == 1 ? float3(0.0, 0.0, 1.0) : float3(1.0, 0.0, 0.0);
                float3 sideB = axis == 0 ? float3(0.0, 0.0, 1.0) : axis == 1 ? float3(1.0, 0.0, 0.0) : float3(0.0, 1.0, 0.0);
                float offsetA = dot(whole, sideA) * _Spacing, offsetB = dot(halves, sideB) * _Spacing;
                bool faceA = abs(offsetA) > abs(offsetB);
                float3 normal = faceA ? sideA * sign(offsetA) : sideB * sign(offsetB);
                float3 across = faceA ? sideB : sideA;
                float u = (faceA ? offsetB : offsetA) / (2.0 * size) + 0.5;

                // Bookcases at eye level on the upright beams, straight above and below the ship's path on the others
                float shifted = dot(place, along) / _Spacing + (axis == 1 ? 0.25 : 0.5);
                float room = floor(shifted);
                float fromRoom = (shifted - room - 0.5) * _Spacing;
                float shelfEnd = _Shelves * _Spacing * 0.5;
                float beyond = max(0.0, abs(fromRoom) - shelfEnd);
                float v = clamp(fromRoom, -shelfEnd, shelfEnd) / _Thickness + 0.09; // so that it ends half way up the books

                float facing = dot(ray, normal);
                facing = facing < 0.0 ? min(facing, -0.02) : max(facing, 0.02);
                float3 stepX = (rayX - ray * (dot(rayX, normal) / facing)) * travelled;
                float3 stepY = (rayY - ray * (dot(rayY, normal) / facing)) * travelled;
                float2 uvX = float2(dot(stepX, across) / (2.0 * size), dot(stepX, along) / _Thickness);
                float2 uvY = float2(dot(stepY, across) / (2.0 * size), dot(stepY, along) / _Thickness);
                if (beyond > 0.0)
                {
                    // Only changes across the lines. Blurs them just enough to not break up into dots.
                    float blur = length(float2(uvX.x, uvY.x));
                    uvX = float2(blur, 0.0);
                    uvY = float2(0.0, blur);
                }
                float4 books = SAMPLE_TEXTURE2D_GRAD(_Books, sampler_LinearRepeat, float2(u, v), uvX, uvY);
                float drawnOut = saturate(beyond / 7.0);
                float fading = exp(-beyond / 14.0);
                // The lines split up into finer ones on the way
                float4 strands = SAMPLE_TEXTURE2D_GRAD(_Books, sampler_LinearRepeat, float2(u * 3.0 + 0.31, 0.29), uvX * 3.0, uvY * 3.0);
                books = lerp(books, strands, saturate(beyond / 12.0) * 0.6);

                // Every room is at another moment: some in daylight, some lit by a lamp, some asleep
                float3 cell = floor(place / _Spacing + (faceA ? 0.5 : 0.0) * sideA + 0.5 * sideA);
                float moment = Random(cell * (1.0 - along) + along * room + axis * 17.0 + normal * 5.0);
                float3 roomColor = lerp(_WarmLight.rgb, _ColdLight.rgb, smoothstep(0.70, 0.80, moment));
                float brightness = lerp(0.12, 1.0, smoothstep(0.15, 0.6, moment)) * (0.85 + 0.15 * sin(_Time.y * 0.6 + moment * 40.0));
                float merged = saturate(beyond / ((1.0 - _Shelves) * _Spacing * 0.5)); // half way to the next room
                roomColor = lerp(roomColor, _WarmLight.rgb, merged);
                brightness = lerp(brightness, 0.6, merged);

                // Light runs along the lines. Too fine to see from far away, so there it is spread out.
                float lineSize = 40.0 * max(length(uvX), length(uvY));
                float lineRandom = Random(cell + floor(u * 40.0) + axis * 7.0);
                float lineShape = sin(frac(u * 40.0) * PI);
                float wave = sin((dot(place, along) / 70.0 + (lineRandom < 0.5 ? 0.3 : -0.3) * _Time.y + lineRandom * 9.0) * TWO_PI) * 0.5 + 0.5;
                float pulse = lerp(pow(saturate(wave), 24.0) * lineShape * lineShape * 1.6, 0.13, saturate(lineSize * 1.5));

                float3 glow = roomColor * (books.a * books.a * brightness * _RoomLight * lerp(1.0, 0.25 + 0.75 * fading, drawnOut));
                glow += _WarmLight.rgb * ((books.a * 0.35 + 0.9 * pulse) * drawnOut);

                float3 toWayOut = normalize(_TesseractWayOut.xyz - place);
                float shade = 0.26 + 0.12 * normal.y + 0.45 * saturate(dot(normal, toWayOut)) + 0.20 * abs(facing);
                return books.rgb * _SurfaceColor.rgb * (shade * lerp(1.0, 0.45 + 0.45 * fading, drawnOut)) + glow;
            }

            float4 Frag(Varyings input) : SV_Target
            {
                float3 ray = normalize(mul((float3x3)_TesseractFrame, input.positionWS - _WorldSpaceCameraPos));
                float3 eye = mul(_TesseractFrame, float4(_WorldSpaceCameraPos, 1.0)).xyz;
                float3 rayX = ddx(ray), rayY = ddy(ray);
                float pixel = max(length(rayX), length(rayY));
                float start = _TesseractState.y;

                // There is nothing yet before the start
                float travelled = 0.0, end = _Sight * 2.4;
                float toStart = (start - eye.z) / (abs(ray.z) < 1e-5 ? 1e-5 : ray.z);
                if (eye.z < start) travelled = ray.z > 0.0 ? toStart : end + 1.0;
                else if (ray.z < 0.0) end = min(end, toStart);

                // Deep in the lattice it all runs together in a haze
                float depth = smoothstep(0.0, 500.0, eye.z + ray.z * _Sight * 0.5 - start);
                float3 haze = _HazeColor.rgb * depth;

                float3 light = 0.0;
                float through = 1.0;
                float3 toCamera = eye - _TesseractShip.xyz;
                float beside = 9.0, besideTravelled = 0.0, besideSize = 1.0, besideCover = 0.0; // the last step
                int besideAxis = 0;
                [loop] for (int i = 0; i < 120; i++)
                {
                    if (travelled > end || through < 0.02) break;
                    float3 place = eye + ray * travelled;

                    // Keep clear of the ship, and of the view of it
                    float3 fromShip = place - _TesseractShip.xyz;
                    float3 aside = fromShip - toCamera * saturate(dot(fromShip, toCamera) / max(dot(toCamera, toCamera), 0.01));
                    float gap = length(aside) - _TesseractShip.w;
                    if (gap < 0.0) { travelled += 0.3 - gap; continue; }

                    const float parting = 26.0;
                    float grown = smoothstep(0.0, 330.0, place.z - start);
                    float size = _Thickness * 0.5 * smoothstep(0.0, parting, gap) * lerp(0.012, 1.0, grown * grown);
                    float finest = pixel * travelled * 0.8; // never thinner than a pixel, but fainter instead
                    float drawn = max(size, finest);

                    float3 whole = abs(frac(place / _Spacing + 0.5) - 0.5) * _Spacing;
                    float3 halves = abs(frac(place / _Spacing) - 0.5) * _Spacing;
                    float beamX = ToBeam(float2(whole.y, halves.z), drawn);
                    float beamY = ToBeam(float2(whole.z, halves.x), drawn);
                    float beamZ = ToBeam(float2(whole.x, halves.y), drawn);
                    float closest = min(beamX, min(beamY, beamZ));

                    int axis = closest == beamX ? 0 : closest == beamY ? 1 : 2;
                    float cover = saturate(size / drawn);

                    float onePixel = pixel * travelled;
                    bool hit = closest <= 0.01 + onePixel * 0.2;
                    if (!hit)
                    {
                        // A ray that just misses a beam still gets some of it. That makes the edges smooth.
                        float misses = closest / onePixel;
                        bool passed = misses > beside && beside < 1.0;
                        float edge = (1.0 - beside) * besideCover;
                        float from = besideTravelled, fromSize = besideSize;
                        int fromAxis = besideAxis;
                        beside = passed ? 9.0 : misses;
                        besideTravelled = travelled;
                        besideSize = drawn;
                        besideCover = cover;
                        besideAxis = axis;
                        travelled += max(closest * (gap < parting ? 0.62 : 0.92), onePixel * 0.5);
                        if (!passed) continue;
                        place = eye + ray * from;
                        cover = edge;
                        drawn = fromSize;
                        axis = fromAxis;
                    }

                    float at = length(place - eye);
                    float3 color = Surface(place, ray, rayX, rayY, at, drawn, axis);
                    color += _WarmLight.rgb * (2.5 * (1.0 - smoothstep(0.02, 0.25, size / _Thickness))); // threads glow
                    float clear = at / _Sight;
                    color = lerp(haze, color, exp(-clear * clear * 1.4));
                    light += color * (cover * through);
                    through *= 1.0 - cover;
                    if (!hit) continue;
                    if (cover > 0.99) break;
                    travelled += drawn * 3.0 + 0.5; // on past a thread
                    beside = 9.0;
                }

                light += haze * through;

                // The way out shines past the beams
                float3 toWayOut = _TesseractWayOut.xyz - eye;
                float distanceOut = max(length(toWayOut), 1.0);
                float spread = 1.0 - dot(ray, toWayOut / distanceOut);
                float core = 60.0 / (distanceOut * distanceOut);
                float hidden = travelled < distanceOut ? 1.0 - through : 0.0;
                light += _WayOutColor.rgb * ((core / (spread + core) * 7.0 + 0.10 * exp(-spread * 14.0)) * (1.0 - 0.8 * hidden));

                return float4(light * _TesseractState.x, lerp((1.0 - through) * _TesseractState.x, 1.0, _TesseractState.z));
            }
            ENDHLSL
        }
    }
}
