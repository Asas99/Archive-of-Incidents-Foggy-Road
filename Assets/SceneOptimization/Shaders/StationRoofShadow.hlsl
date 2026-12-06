#ifndef FOGGY_ROAD_STATION_ROOF_SHADOW_INCLUDED
#define FOGGY_ROAD_STATION_ROOF_SHADOW_INCLUDED

#include "Packages/com.unity.render-pipelines.universal/ShaderLibrary/Core.hlsl"

// Keep URP's shadow sampling/fades intact, adding a distance-independent structural
// occluder in its normal direct-main-light attenuation path. GI, emission, other
// lights, textures and the material's normal/smoothness remain untouched.
#define MainLightShadow FoggyRoadNativeMainLightShadow
#include "Packages/com.unity.render-pipelines.universal/ShaderLibrary/Shadows.hlsl"
#undef MainLightShadow

int _StationRoofCount;
float4x4 _StationRoofWorldToUnitBox[8];
float4 _StationRoofReceiverMin, _StationRoofReceiverMax;
float4 _StationRoofSunDirectionStrength;

bool StationRoofRayHits(float3 originWS, float3 directionWS, int boxIndex)
{
    float3 o = mul(_StationRoofWorldToUnitBox[boxIndex], float4(originWS, 1)).xyz;
    float3 d = mul((float3x3)_StationRoofWorldToUnitBox[boxIndex], directionWS);
    // A parallel ray outside a slab cannot hit the box. Keep denominators finite.
    if (any((abs(d) < 1e-7) & (abs(o) > .5))) return false;
    float3 safeD = lerp(-1.0, 1.0, step(0.0, d)) * max(abs(d), 1e-7);
    float3 a = (-.5 - o) / safeD;
    float3 b = ( .5 - o) / safeD;
    float3 nearHit = min(a, b), farHit = max(a, b);
    float entry = max(nearHit.x, max(nearHit.y, nearHit.z));
    float exit = min(farHit.x, min(farHit.y, farHit.z));
    // Do not self-shadow a surface lying on the ceiling itself.
    return exit > max(entry, .02) && entry > .02;
}

half MainLightShadow(float4 shadowCoord, float3 positionWS, half4 shadowMask, half4 occlusionProbeChannels)
{
    half nativeShadow = FoggyRoadNativeMainLightShadow(shadowCoord, positionWS, shadowMask, occlusionProbeChannels);
#if defined(_RECEIVE_SHADOWS_OFF)
    return nativeShadow;
#else
    // The original near-camera shadow, including its soft edge, is unchanged.
    if (_StationRoofCount == 0 || nativeShadow < .001h || _StationRoofSunDirectionStrength.w <= 0 ||
        GetMainLightShadowFade(positionWS) < .001h ||
        any(positionWS < _StationRoofReceiverMin.xyz) || any(positionWS > _StationRoofReceiverMax.xyz))
        return nativeShadow;
    float3 direction = _MainLightPosition.xyz;
    if (_MainLightPosition.w != 0 || dot(direction, _StationRoofSunDirectionStrength.xyz) < .999) return nativeShadow;
    [loop] for (int i = 0; i < min(_StationRoofCount, 8); ++i)
        if (StationRoofRayHits(positionWS, direction, i))
            return min(nativeShadow, (half)(1 - _StationRoofSunDirectionStrength.w));
    return nativeShadow;
#endif
}
#endif
