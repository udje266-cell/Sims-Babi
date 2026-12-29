#ifndef BABISIMS_PHARES
#define BABISIMS_PHARES

// Les phares des voitures, seules vraies lampes de la rue. Demande _ADDITIONAL_LIGHTS et _CLUSTER_LIGHT_LOOP.
half3 HeadLights(float3 place, float4 position, half3 normal)
{
    half3 total = 0;
    #ifdef _ADDITIONAL_LIGHTS
    InputData inputData = (InputData)0;
    inputData.positionWS = place;
    inputData.normalizedScreenSpaceUV = GetNormalizedScreenSpaceUV(position);
    uint count = GetAdditionalLightsCount();
    LIGHT_LOOP_BEGIN(count)
        Light light = GetAdditionalLight(lightIndex, place);
        total += light.color * light.distanceAttenuation * saturate(dot(normal, light.direction));
    LIGHT_LOOP_END
    #endif
    return total;
}
#endif
