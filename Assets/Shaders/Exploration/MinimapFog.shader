Shader "Uncharted/UI/Minimap Fog"
{
    Properties
    {
        [PerRendererData] _MainTex ("Minimap", 2D) = "white" {}
        _FogMaskTex ("Exploration Mask", 2D) = "black" {}
        _FogColor ("Fog Color", Color) = (0.02, 0.06, 0.07, 1)
        _FogOpacity ("Fog Opacity", Range(0, 1)) = 0.95
    }

    SubShader
    {
        Tags { "Queue"="Transparent" "RenderType"="Transparent" "IgnoreProjector"="True" "CanUseSpriteAtlas"="True" }
        Cull Off
        Lighting Off
        ZWrite Off
        Blend SrcAlpha OneMinusSrcAlpha

        Pass
        {
            HLSLPROGRAM
            #pragma vertex vert
            #pragma fragment frag
            #include "Packages/com.unity.render-pipelines.universal/ShaderLibrary/Core.hlsl"

            TEXTURE2D(_MainTex);
            SAMPLER(sampler_MainTex);
            TEXTURE2D(_FogMaskTex);
            SAMPLER(sampler_FogMaskTex);
            float4 _MainTex_ST;
            float4 _FogColor;
            float _FogOpacity;

            struct Attributes
            {
                float4 positionOS : POSITION;
                float2 uv : TEXCOORD0;
                float4 color : COLOR;
            };

            struct Varyings
            {
                float4 positionHCS : SV_POSITION;
                float2 uv : TEXCOORD0;
                float4 color : COLOR;
            };

            Varyings vert(Attributes input)
            {
                Varyings output;
                output.positionHCS = TransformObjectToHClip(input.positionOS.xyz);
                output.uv = TRANSFORM_TEX(input.uv, _MainTex);
                output.color = input.color;
                return output;
            }

            half4 frag(Varyings input) : SV_Target
            {
                half4 map = SAMPLE_TEXTURE2D(_MainTex, sampler_MainTex, input.uv) * input.color;
                half explored = SAMPLE_TEXTURE2D(_FogMaskTex, sampler_FogMaskTex, input.uv).r;
                half fog = (1.0h - smoothstep(0.0h, 1.0h, explored)) * _FogOpacity;
                map.rgb = lerp(map.rgb, _FogColor.rgb, fog);
                return map;
            }
            ENDHLSL
        }
    }
}
