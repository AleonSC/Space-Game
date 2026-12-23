// The sky, for the starfield itself and for shaders that bend light.
// Include it after declaring the sky's material properties.
#ifndef SPACEGAME_SKY_INCLUDED
#define SPACEGAME_SKY_INCLUDED

float4x4 _SkyRotation; // global, set by ShipFlight

float3 Hash3(float3 p)
{
    p = frac(p * float3(0.1031, 0.1030, 0.0973));
    p += dot(p, p.yxz + 33.33);
    return frac((p.xxy + p.yxx) * p.zyx);
}

float ValueNoise(float3 p)
{
    float3 cell = floor(p), f = frac(p);
    f = f * f * (3.0 - 2.0 * f);
    #define CORNER(i, j, k) Hash3(cell + float3(i, j, k)).x
    return lerp(
        lerp(lerp(CORNER(0, 0, 0), CORNER(1, 0, 0), f.x), lerp(CORNER(0, 1, 0), CORNER(1, 1, 0), f.x), f.y),
        lerp(lerp(CORNER(0, 0, 1), CORNER(1, 0, 1), f.x), lerp(CORNER(0, 1, 1), CORNER(1, 1, 1), f.x), f.y), f.z);
    #undef CORNER
}

float Fractal(float3 p)
{
    float sum = 0.0, weight = 0.5;
    for (int i = 0; i < 5; i++)
    {
        sum += ValueNoise(p) * weight;
        p = p * 2.03 + 17.1;
        weight *= 0.5;
    }
    return sum;
}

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

    // Sun: a hard disc with a soft glow
    float sun = dot(direction, normalize(_SunDirection.xyz));
    float disc = smoothstep(0.99988, 0.99993, sun);
    float glow = pow(saturate(sun), 900.0) * 0.12 + pow(saturate(sun), 60.0) * 0.008;
    color += _SunColor.rgb * (disc + glow);
    return color;
}

#endif
