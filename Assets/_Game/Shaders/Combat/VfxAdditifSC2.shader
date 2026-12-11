Shader "Game/Combat/VfxAdditifSC2"
{
    Properties
    {
        [MainTexture] _BaseMap ("Texture VFX", 2D) = "white" {}
        [HDR] _Color ("Couleur", Color) = (1, 1, 1, 1)
        _Intensite ("Echelle TEV (x2 natif GX)", Range(0.5, 4)) = 2.0
    }
    SubShader
    {
        Tags { "RenderPipeline"="UniversalPipeline" "Queue"="Transparent+10" "RenderType"="Transparent" "IgnoreProjector"="True" }
        Pass
        {
            Tags { "LightMode"="SRPDefaultUnlit" }
            // Etat de fusion natif GX_PE_CMODE0 = 0x00043D : SrcAlpha / One.
            Blend SrcAlpha One
            ZWrite Off
            Cull Off

            HLSLPROGRAM
            #pragma vertex Vert
            #pragma fragment Frag
            #include "Packages/com.unity.render-pipelines.universal/ShaderLibrary/Core.hlsl"

            TEXTURE2D(_BaseMap);
            SAMPLER(sampler_BaseMap);

            CBUFFER_START(UnityPerMaterial)
                float4 _BaseMap_ST;
                half4 _Color;
                float _Intensite;
            CBUFFER_END

            struct Attributes
            {
                float4 positionOS : POSITION;
                float2 uv : TEXCOORD0;
                half4 color : COLOR;
            };

            struct Varyings
            {
                float4 positionCS : SV_POSITION;
                float2 uv : TEXCOORD0;
                half4 color : COLOR;
            };

            Varyings Vert(Attributes input)
            {
                Varyings output;
                output.positionCS = TransformObjectToHClip(input.positionOS.xyz);
                output.uv = TRANSFORM_TEX(input.uv, _BaseMap);
                output.color = input.color;
                return output;
            }

            half4 Frag(Varyings input) : SV_Target
            {
                half4 tex = SAMPLE_TEXTURE2D(_BaseMap, sampler_BaseMap, input.uv);
                half3 rgb = tex.rgb * input.color.rgb * _Color.rgb * (half)_Intensite;
                half alpha = saturate(tex.a * input.color.a * _Color.a);
                return half4(rgb, alpha);
            }
            ENDHLSL
        }
    }
}
