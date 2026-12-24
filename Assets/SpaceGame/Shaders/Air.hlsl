// The air of a planet: how it scatters the sunlight, and the clouds in it.
// Include it after declaring the material properties below. Positions are relative to the centre of the planet,
// and lengths are in planet radii.
//   _Planet       centre (world space) and radius
//   _Turn         from universe space to the turning ground, as a quaternion
//   _AirDepth     how much red, green and blue light the air catches looking straight up, and how much dust there is
//   _AirHeight    up here the air is about a third as dense as on the ground
//   _Clouds, _CloudHeight
#ifndef SPACEGAME_AIR_INCLUDED
#define SPACEGAME_AIR_INCLUDED

#include "Noise.hlsl"

// Global, set by SolarSystem
float4 _SunLight; // the light in space
float4 _ToSun;    // world space
float4 _SunDisc;  // w is how big it looks (radians)
float4x4 _SkyRotation;

static const float AirTop = 8.0; // in air heights

/// A direction in world space, on the turning ground. The map and the clouds are fixed to that.
float3 ToGround(float3 direction)
{
    float3 v = mul((float3x3)_SkyRotation, direction);
    return v + 2.0 * cross(_Turn.xyz, cross(_Turn.xyz, v) + _Turn.w * v);
}

/// The other way round.
float3 FromGround(float3 v)
{
    return mul(v + 2.0 * cross(_Turn.xyz, cross(_Turn.xyz, v) - _Turn.w * v), (float3x3)_SkyRotation);
}

float AirDensity(float radius)
{
    return exp(-max(radius - 1.0, -_AirHeight) / _AirHeight);
}

/// How much more air there is along a ray to space than straight up.
/// @param up  1 is straight up, 0 is along the ground.
float AirPath(float up)
{
    return 1.0 / (up + sqrt(_AirHeight / HALF_PI));
}

/// How much sunlight gets through the air and past the planet.
float3 SunAt(float3 position)
{
    float radius = length(position);
    float up = dot(position, _ToSun.xyz) / radius;
    float air = AirDensity(radius) * AirPath(abs(up)), visible = 1.0;
    if (up < 0.0)
    {
        // Down through denser air, and up again on the other side
        float lowest = radius * sqrt(saturate(1.0 - up * up));
        air = 2.0 * AirDensity(lowest) * AirPath(0.0) - air;
        visible = smoothstep(-1.0, 1.0, (lowest - 1.0) / max(-up * radius * _SunDisc.w, 1e-5));
    }
    return exp(-(_AirDepth.rgb + _AirDepth.w) * air) * visible;
}

/// The light of the sky itself, on the ground below it.
float3 SkyLight(float3 position)
{
    float radius = length(position);
    float day = smoothstep(-0.12, 0.33, dot(position, _ToSun.xyz) / radius);
    float strongest = max(max(_AirDepth.r, _AirDepth.g), max(_AirDepth.b, 1e-5));
    float3 tint = 0.35 + 0.65 * _AirDepth.rgb / strongest;
    return tint * _SunLight.rgb * (0.17 * day * AirDensity(radius) * step(1e-4, strongest));
}

/// How much of the sky is hidden by clouds in this direction from the centre.
/// @param pixel  How far apart the directions of neighbouring pixels are.
float CloudCover(float3 direction, float pixel)
{
    if (_Clouds <= 0.0) return 0.0;
    float3 place = ToGround(direction); // so they turn with the planet, and not with the ship
    float angle = _Time.y * 0.00015, s = sin(angle), c = cos(angle);
    place = float3(place.x * c + place.z * s, place.y, place.z * c - place.x * s);

    float3 bend = float3(ValueNoise(place * 5.0 + 3.1), ValueNoise(place * 5.0 + 17.7), ValueNoise(place * 5.0 + 41.3)) - 0.5;
    float3 p = place * float3(7.0, 10.0, 7.0) + bend * 2.6;
    float sum = 0.0, weight = 0.5, size = 1.0 / 8.0;
    for (int i = 0; i < 8; i++)
    {
        // What is finer than a pixel is left out
        sum += (ValueNoise(p) - 0.5) * weight * saturate(size / max(pixel, 1e-7) * 0.5 - 0.5);
        p = p * 2.17 + 9.7;
        weight *= 0.56;
        size /= 2.17;
    }
    float edge = 0.62 - _Clouds * 0.5;
    return smoothstep(edge, edge + 0.2, sum + 0.5) * 0.96;
}

/// The clouds along a ray: their light, and how much they hide.
/// @param end  The ray hits the ground here.
/// @param at   The clouds are here.
float4 CloudsAlong(float3 eye, float3 ray, float end, float pixel, out float at)
{
    at = 1e9;
    if (_Clouds <= 0.0) return 0.0;
    float radius = 1.0 + _CloudHeight;
    float middle = -dot(eye, ray), squared = middle * middle + radius * radius - dot(eye, eye);
    if (squared <= 0.0) return 0.0;
    bool below = dot(eye, eye) < radius * radius;
    float distance = middle + (below ? sqrt(squared) : -sqrt(squared));
    if (distance <= 0.0 || distance >= end) return 0.0;

    float3 place = eye + ray * distance, up = normalize(place);
    float flatness = max(abs(dot(ray, up)), 0.02);
    float cover = CloudCover(up, pixel * distance / flatness);
    if (cover <= 0.0) return 0.0;
    at = distance;
    // Thin where you fly through, and far away at the horizon
    float close = smoothstep(0.0, _CloudHeight * 0.4, distance);
    float3 sun = SunAt(place) * _SunLight.rgb;
    float shine = below ? lerp(0.85, 0.42, cover) : 0.45 + 0.4 * saturate(dot(up, _ToSun.xyz) * 2.0);
    return float4(sun * shine + SkyLight(place) * 0.9, cover * close);
}

/// The light the air and the clouds add along a ray, and how much of what is behind them gets through.
void ThroughAir(float3 eye, float3 ray, float end, float pixel, int steps, out float3 light, out float3 through)
{
    light = 0.0;
    through = 1.0;
    float top = 1.0 + _AirHeight * AirTop;
    float middle = -dot(eye, ray), squared = middle * middle + top * top - dot(eye, eye);
    if (_AirDepth.b <= 0.0 || squared <= 0.0) return;
    float from = max(0.0, middle - sqrt(squared)), to = min(end, middle + sqrt(squared));
    if (to <= from) return;

    float cloudsAt;
    float4 clouds = CloudsAlong(eye, ray, end, pixel, cloudsAt);

    float towards = dot(ray, _ToSun.xyz);
    float3 color = _AirDepth.rgb * (0.75 + 0.75 * towards * towards);
    float dust = _AirDepth.w * 0.36 / pow(abs(1.64 - 1.6 * towards), 1.5); // brighter towards the sun
    float3 caught = 0.0;
    float stride = (to - from) / steps, behind = 1.0;
    for (int i = 0; i < steps; i++)
    {
        float along = from + (i + 0.5) * stride;
        if (behind == 1.0 && along > cloudsAt)
        {
            light += clouds.rgb * exp(-caught) * clouds.a;
            behind = 1.0 - clouds.a;
        }
        float3 place = eye + ray * along;
        float air = AirDensity(length(place)) * stride / _AirHeight;
        float3 share = (_AirDepth.rgb + _AirDepth.w) * (air * 0.5);
        caught += share;
        // Some of the light is scattered more than once
        float3 glow = SunAt(place) * (color + dust) + SkyLight(place) * _AirDepth.rgb / max(_SunLight.r, 1e-4) * 0.8;
        light += glow * _SunLight.rgb * exp(-caught) * (air * 0.75 * behind);
        caught += share;
    }
    if (behind == 1.0 && cloudsAt < end)
    {
        light += clouds.rgb * exp(-caught) * clouds.a;
        behind = 1.0 - clouds.a;
    }
    through = exp(-caught) * behind;
}

#endif
