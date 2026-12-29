#ifndef BABISIMS_CIEL
#define BABISIMS_CIEL

// Les couleurs du ciel du moment, données par PremiumLight.cs à toutes les matières.
half4 _SkyZenith, _SkyHorizon, _SkyGlow, _SkyCloudLight, _SkyCloudShade;
float4 _SkySunWay;
half _SkyStars;

half3 SkyColor(float3 way)
{
    half up = saturate(way.y);
    half3 color = lerp(_SkyHorizon.rgb, _SkyZenith.rgb, 1 - pow(1 - up, 2.6));
    half facing = saturate(dot(way, _SkySunWay.xyz));
    return color + _SkyGlow.rgb * (0.22 * pow(facing, 6) * (1 - up * 0.6) + 0.9 * pow(facing, 900));
}
#endif
