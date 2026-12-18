#ifndef UNCHARTED_EXPLORATION_FOG_INCLUDED
#define UNCHARTED_EXPLORATION_FOG_INCLUDED

TEXTURE2D(_ExplorationMask);
SAMPLER(sampler_ExplorationMask);
float4 _ExplorationOriginXZ;
float4 _ExplorationSizeXZ;
float4 _ExplorationGridExtent;

float SampleExploration(float3 positionWS)
{
    float2 local = positionWS.xz - _ExplorationOriginXZ.xy;
    if (any(local < 0.0) || any(local >= _ExplorationSizeXZ.xy))
        return 0.0;

    float2 uv = local / _ExplorationGridExtent.xy;
    return SAMPLE_TEXTURE2D(_ExplorationMask, sampler_ExplorationMask, uv).r;
}

float3 ApplyExplorationFog(float3 color, float3 positionWS, float3 fogColor, float fogOpacity)
{
    float explored = smoothstep(0.0, 1.0, SampleExploration(positionWS));
    float fog = (1.0 - explored) * saturate(fogOpacity);
    return lerp(color, fogColor, fog);
}

#endif
