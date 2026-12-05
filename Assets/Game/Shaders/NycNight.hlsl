#ifndef NYC_NIGHT_INCLUDED
#define NYC_NIGHT_INCLUDED

// Globals written by NycGame.Look.DayCycle. Every value left at zero (Unity's default for an unset
// global) reproduces the golden-hour look, so scenes without a DayCycle are unchanged.
float4 _NycIgniteOrigin;   // xyz = where the city switches on from
float _NycIgniteRadius;    // metres the ripple has travelled; 0 = not ignited
float _NycIgniteEdge;      // width of the flickering leading edge, metres
float4 _NycLit;            // windows: x = dim before ignition, y = boost after, z = extra lit share before, w = extra lit share after
float4 _NycGlow;           // levels before ignition: x = street lamps, y = car lights, z = crown floodlights

float NycHash(float3 p)
{
    p = frac(p * 0.1031);
    p += dot(p, p.yzx + 33.33);
    return frac((p.x + p.y) * p.z);
}

// x = 1 once the ripple has passed positionWS. y = brightness: it stutters on and off just behind the
// leading edge, overshoots, then settles at 1. seed (0..1) staggers neighbours across the edge.
float2 NycIgnite(float3 positionWS, float seed)
{
    float behind = _NycIgniteRadius - distance(positionWS.xz, _NycIgniteOrigin.xz) - seed * _NycIgniteEdge * 0.5;
    if (behind <= 0.0) return float2(0.0, 0.0);
    float k = saturate(behind / max(_NycIgniteEdge, 1.0));
    float flick = step(0.4, NycHash(float3(seed * 97.0, floor(_Time.y * 24.0), 3.0)));
    float level = lerp(flick, 1.0, k * k) * (1.0 + 1.5 * (1.0 - k) * (1.0 - k));
    return float2(1.0, level);
}

#endif
