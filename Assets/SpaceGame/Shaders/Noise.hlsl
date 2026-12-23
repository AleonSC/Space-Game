// Random patterns for skies and clouds.
#ifndef SPACEGAME_NOISE_INCLUDED
#define SPACEGAME_NOISE_INCLUDED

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

#endif
