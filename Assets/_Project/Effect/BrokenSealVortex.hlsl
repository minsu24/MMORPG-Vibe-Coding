#ifndef EASTERN_FANTASY_BROKEN_SEAL_VORTEX
#define EASTERN_FANTASY_BROKEN_SEAL_VORTEX

float VioletEnergy(float3 color)
{
    float violet = (min(color.r, color.b) - color.g) / max(max(color.r, color.b), 0.025);
    float blue = (color.b - color.g) / max(color.b, 0.025);
    return smoothstep(0.16, 0.39, violet) * smoothstep(0.22, 0.60, blue);
}

float StoneFeather(float2 pixel, float2 center, float2 radii)
{
    return smoothstep(0.78, 1.24, length((pixel - center) / radii));
}

float VortexArea(float2 pixel, float radius)
{
    float edge = 1.0 - smoothstep(0.61, 1.02, radius);
    // These fragments cross the purple channel and must keep their painted profiles.
    edge *= StoneFeather(pixel, float2(1061, 294), float2(13, 25));
    edge *= StoneFeather(pixel, float2(1017, 447), float2(21, 24));
    edge *= StoneFeather(pixel, float2(1035, 465), float2(18, 21));
    return edge;
}

float3 AdvectedEnergy(float2 local, float phase, float taper, float3 original)
{
    float travel = (phase - 0.5) * taper;
    float cosine, sine;
    sincos(travel * _Rotation, sine, cosine);
    float2 rotated = float2(cosine * local.x - sine * local.y, sine * local.x + cosine * local.y);
    // Sample outward so the painted energy travels inward on screen.
    rotated *= 1.0 + travel * _Pull;
    float2 pixel = _Vortex.xy + rotated * _Vortex.zw;
    float2 uv = float2(pixel.x / 1672.0, 1.0 - pixel.y / 941.0);
    float3 moved = SAMPLE_TEXTURE2D(_MainTex, sampler_MainTex, uv).rgb;
    float coverage = VioletEnergy(moved) * VortexArea(pixel, length(rotated));
    return lerp(original, moved, coverage);
}

half4 SampleBrokenSeal(float2 uv)
{
    half4 original = SAMPLE_TEXTURE2D(_MainTex, sampler_MainTex, uv);
    float2 pixel = float2(uv.x * 1672.0, (1.0 - uv.y) * 941.0);
    float2 local = (pixel - _Vortex.xy) / _Vortex.zw;
    float radius = length(local);
    float area = VortexArea(pixel, radius);
    float influence = _Strength * area * VioletEnergy(original.rgb);
    UNITY_BRANCH
    if (influence <= 0.001)
        return original;

    float seconds = _PreviewTime < 0.0 ? _Time.y : _PreviewTime;
    float phase = frac(seconds * _MotionSpeed);
    float alternate = frac(phase + 0.5);
    float blend = sin(PI * phase);
    blend *= blend;
    float taper = smoothstep(0.05, 0.24, radius) * area;
    float3 first = AdvectedEnergy(local, phase, taper, original.rgb);
    float3 second = AdvectedEnergy(local, alternate, taper, original.rgb);
    original.rgb = lerp(original.rgb, lerp(second, first, blend), influence);
    return original;
}
#endif

