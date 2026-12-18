Shader "Uncharted/Exploration/Demo Ground"
{
    Properties
    {
        _GroundColor ("Ground Color", Color) = (0.23, 0.40, 0.29, 1)
        _GroundColorAlt ("Ground Color Alt", Color) = (0.34, 0.50, 0.32, 1)
        _FogColor ("Fog Color", Color) = (0.015, 0.045, 0.05, 1)
        _FogOpacity ("Fog Opacity", Range(0, 1)) = 0.92
    }

    SubShader
    {
        Tags { "RenderType"="Opaque" "RenderPipeline"="UniversalPipeline" }
        Pass
        {
            HLSLPROGRAM
            #pragma vertex vert
            #pragma fragment frag
            #include "Packages/com.unity.render-pipelines.universal/ShaderLibrary/Core.hlsl"
            #include "ExplorationFog.hlsl"

            float4 _GroundColor;
            float4 _GroundColorAlt;
            float4 _FogColor;
            float _FogOpacity;

            struct Attributes
            {
                float4 positionOS : POSITION;
            };

            struct Varyings
            {
                float4 positionHCS : SV_POSITION;
                float3 positionWS : TEXCOORD0;
            };

            Varyings vert(Attributes input)
            {
                Varyings output;
                output.positionWS = TransformObjectToWorld(input.positionOS.xyz);
                output.positionHCS = TransformWorldToHClip(output.positionWS);
                return output;
            }

            half4 frag(Varyings input) : SV_Target
            {
                float checker = fmod(floor(input.positionWS.x * 0.5) + floor(input.positionWS.z * 0.5), 2.0);
                float3 baseColor = lerp(_GroundColor.rgb, _GroundColorAlt.rgb, checker);
                return half4(ApplyExplorationFog(baseColor, input.positionWS, _FogColor.rgb, _FogOpacity), 1.0);
            }
            ENDHLSL
        }
    }
}
