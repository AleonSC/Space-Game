// The sky, for the starfield itself and for shaders that bend light.
// Include it after declaring the sky's material properties.
#ifndef SPACEGAME_SKY_INCLUDED
#define SPACEGAME_SKY_INCLUDED

#include "Noise.hlsl"

float4x4 _SkyRotation; // global, set by ShipFlight
float4 _SunDisc;       // global, set by SolarSystem: the direction in universe space, and how big it looks (radians)

// One star per grid cell, on average. Stars never get smaller than a pixel, so they do not shimmer.
float3 StarLayer(float3 direction, float gridSize, float chance, float pixel)
{
    float3 cell = floor(direction * gridSize);
    float3 random = Hash3(cell + 0.5);
    float3 star = normalize(cell + 0.25 + 0.5 * Hash3(cell + 7.7));
    float size = max(0.0007, pixel * 0.75);
    float distance = length(direction - star) / size;
    float brightness = step(random.x, chance) * (0.05 + 4.0 * pow(random.y, 14.0)); // few bright, many faint
    float3 tint = lerp(float3(1.0, 0.75, 0.55), float3(0.65, 0.8, 1.0), random.z);
    return tint * (brightness * exp(-distance * distance));
}

/// The direction in universe space for a direction in world space, which turns with the ship.
float3 SkyDirection(float3 directionWS)
{
    float3 direction = mul((float3x3)_SkyRotation, directionWS);
    if (dot(direction, direction) < 1e-6) direction = directionWS; // not set yet, e.g. in edit mode
    return normalize(direction);
}

/// A disc with a soft glow. Closer to the sun it looks bigger, but not any brighter altogether.
/// @param off  The angle to the centre of the sun.
float SunColor(float off, float pixel, float size)
{
    if (size <= 0.0) return 0.0; // not set yet, e.g. in edit mode
    float edge = max(pixel, size * 0.02);
    float disc = 1.0 - smoothstep(size - edge * 0.5, size + edge, off);
    disc *= 0.55 + 0.45 * sqrt(saturate(1.0 - off * off / (size * size))); // darker towards the edge
    float outside = max(0.0, off - size), squared = outside * outside;
    return disc * min(1.0, 0.02 / size) + exp(-squared * 450.0) * 0.12 + exp(-squared * 30.0) * 0.008;
}

/// @param pixel  How far apart the directions of neighbouring pixels are.
float3 SkyColor(float3 direction, float pixel)
{
    // Galactic band
    float3 galaxyUp = normalize(float3(0.35, 0.85, -0.3));
    float height = dot(direction, galaxyUp);
    float clouds = Fractal(direction * 3.0 + 3.7);
    float band = exp(-height * height * 14.0);
    float dustLanes = smoothstep(0.35, 0.7, Fractal(direction * 7.0 + 11.3));
    float3 nebula = lerp(_NebulaColorA.rgb, _NebulaColorB.rgb, smoothstep(0.35, 0.65, Fractal(direction * 1.7 + 29.0)));
    float3 color = nebula * (clouds * clouds * (0.10 + band * (1.0 - 0.75 * dustLanes)) * _NebulaBrightness);

    float3 stars = StarLayer(direction, 38.0, 0.30, pixel)
                 + StarLayer(direction.zxy, 80.0, 0.12 + 0.25 * band, pixel) * 0.5
                 + StarLayer(direction.yzx, 170.0, 0.02 + 0.35 * band, pixel) * 0.3;
    color += stars * _StarBrightness;

    return color + SunColor(length(direction - _SunDisc.xyz), pixel, _SunDisc.w) * _SunColor.rgb;
}

#endif
