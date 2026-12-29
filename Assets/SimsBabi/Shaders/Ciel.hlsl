#ifndef BABISIMS_CIEL
#define BABISIMS_CIEL

// Les couleurs du ciel du moment, données par PremiumLight.cs à toutes les matières.
half4 _SkyZenith, _SkyHorizon, _SkyGlow, _SkyCloudLight, _SkyCloudShade;
float4 _SkySunWay;
half _SkyStars;
// La nuit : lampes et enseignes (0 à 1), part des fenêtres allumées.
half _NightLamps, _NightWindows;
// La carte de lumière du quartier, vue d'en haut (NightView.cs) ; _NightArea : coin, puis 1 / taille.
TEXTURE2D(_NightMap); SAMPLER(sampler_NightMap);
float4 _NightArea;

half3 LampLight(float3 place)
{
    return SAMPLE_TEXTURE2D_LOD(_NightMap, sampler_NightMap, (place.xz - _NightArea.xy) * _NightArea.zw, 0).rgb * (3.2 * _NightLamps);
}

half3 SkyColor(float3 way)
{
    half up = saturate(way.y);
    half3 color = lerp(_SkyHorizon.rgb, _SkyZenith.rgb, 1 - pow(1 - up, 2.6));
    half facing = saturate(dot(way, _SkySunWay.xyz));
    return color + _SkyGlow.rgb * (0.22 * pow(facing, 6) * (1 - up * 0.6) + 0.9 * pow(facing, 900));
}
#endif
