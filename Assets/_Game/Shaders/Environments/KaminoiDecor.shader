Shader "Game/Environment/KaminoiDecor"
{
    Properties
    {
        [MainTexture] _BaseMap("Texture", 2D) = "white" {}
        [NoScaleOffset] _AlphaMask("Masque de transparence (canal rouge)", 2D) = "white" {}
        [Toggle] _UseAlphaMask("Utiliser le masque de transparence", Float) = 0
        _ConstantColor("Couleur native +0x20", Color) = (1,1,1,0)
        _DiffuseColor("Couleur native +0x30", Color) = (0,0,0,1)
        _Ambient("Ambiance du decor", Color) = (0.28,0.28,0.4,1)
        _Exposure("Exposition de la traduction URP", Range(0,3)) = 1
        _FourthLight("Contribution directionnelle 4 (approximation)", Range(0,1)) = 0
        [HideInInspector] _EffectIntensity("Pulsation", Float) = 1
        [HideInInspector] _EffectAlpha("Fondu", Float) = 1
        [HideInInspector] _Atlas("Atlas", Float) = 0
        _AlphaCutoff("Seuil de decoupe alpha", Range(0,1)) = 0
        [Enum(UnityEngine.Rendering.BlendMode)] _SrcBlend("Melange source", Float) = 1
        [Enum(UnityEngine.Rendering.BlendMode)] _DstBlend("Melange destination", Float) = 0
        [Enum(UnityEngine.Rendering.BlendOp)] _BlendOp("Operation", Float) = 0
        [Toggle] _ZWrite("Ecriture profondeur", Float) = 1
    }
    SubShader
    {
        Tags { "RenderPipeline"="UniversalPipeline" "RenderType"="Opaque" "Queue"="Geometry" }
        Pass
        {
            Name "Kaminoi"
            Tags { "LightMode"="SRPDefaultUnlit" }
            Cull Off
            ZWrite [_ZWrite]
            Blend [_SrcBlend] [_DstBlend]
            BlendOp [_BlendOp]
            HLSLPROGRAM
            #pragma vertex Vert
            #pragma fragment Frag
            #pragma multi_compile_instancing
            #pragma multi_compile _ _MAIN_LIGHT_SHADOWS _MAIN_LIGHT_SHADOWS_CASCADE _MAIN_LIGHT_SHADOWS_SCREEN
            #pragma multi_compile_fragment _ _SHADOWS_SOFT _SHADOWS_SOFT_LOW _SHADOWS_SOFT_MEDIUM _SHADOWS_SOFT_HIGH
            #include "Packages/com.unity.render-pipelines.universal/ShaderLibrary/Core.hlsl"
            #include "Packages/com.unity.render-pipelines.universal/ShaderLibrary/Shadows.hlsl"
            TEXTURE2D(_BaseMap); SAMPLER(sampler_BaseMap);
            TEXTURE2D(_AlphaMask); SAMPLER(sampler_AlphaMask);
            CBUFFER_START(UnityPerMaterial)
                float4 _BaseMap_ST, _BaseMap_TexelSize;
                half4 _ConstantColor, _DiffuseColor, _Ambient;
                float _Exposure, _FourthLight, _EffectIntensity, _EffectAlpha, _Atlas, _AlphaCutoff, _UseAlphaMask;
                float _SrcBlend, _DstBlend, _BlendOp, _ZWrite;
            CBUFFER_END
            struct Attributes
            {
                float4 positionOS : POSITION;
                float3 normalOS : NORMAL;
                float2 uv : TEXCOORD0;
                half4 color : COLOR;
                UNITY_VERTEX_INPUT_INSTANCE_ID
            };
            struct Varyings
            {
                float4 positionCS : SV_POSITION;
                float2 uv : TEXCOORD0;
                float3 positionWS : TEXCOORD1;
                half4 color : COLOR;
                UNITY_VERTEX_OUTPUT_STEREO
            };
            Varyings Vert(Attributes input)
            {
                Varyings output;
                UNITY_SETUP_INSTANCE_ID(input);
                UNITY_INITIALIZE_VERTEX_OUTPUT_STEREO(output);
                output.positionWS = TransformObjectToWorld(input.positionOS.xyz);
                output.positionCS = TransformWorldToHClip(output.positionWS);
                float3 n = normalize(TransformObjectToWorldNormal(input.normalOS));
                // Native decor environment, with X reflected to match the FBX.
                // This diffuse approximation deliberately leaves the conditional fourth term editable.
                half3 light = _Ambient.rgb;
                light += half3(1.099994,0.879996,0.879996) * saturate(dot(n,float3(0.495421,0.273266,0.824551)));
                light += half3(0.49,0.553,0.70) * saturate(dot(n,float3(-0.562379,0.466361,-0.682816)));
                light += half3(0.700237,0.476161,0.420142) * saturate(dot(n,float3(0.956300,-0.292371,0.003172)));
                light += _FourthLight * half3(0.449999,0.450006,0.599999) * saturate(dot(n,float3(-0.284446,0.927683,0.241855)));
                half3 tint = saturate(_ConstantColor.rgb + _DiffuseColor.rgb * light);
                output.color = half4(input.color.rgb * tint * _Exposure * _EffectIntensity,
                    input.color.a * _DiffuseColor.a * _EffectAlpha);
                float2 uv = input.uv;
                if (_Atlas > 0.5)
                {
                    float2 inset = 0.5 * _BaseMap_TexelSize.xy / _BaseMap_ST.xy;
                    uv = lerp(inset, 1-inset, saturate(uv));
                }
                output.uv = uv * _BaseMap_ST.xy + _BaseMap_ST.zw;
                return output;
            }
            half4 Frag(Varyings input) : SV_Target
            {
                half4 color = SAMPLE_TEXTURE2D(_BaseMap,sampler_BaseMap,input.uv) * input.color;
                if (_UseAlphaMask > 0.5)
                    color.a *= SAMPLE_TEXTURE2D(_AlphaMask,sampler_AlphaMask,input.uv).r;
                clip(color.a - _AlphaCutoff);
                // Les surfaces opaques et découpées écrivent dans la profondeur, les effets transparents non.
                if (_ZWrite > 0.5)
                    color.rgb *= MainLightRealtimeShadow(TransformWorldToShadowCoord(input.positionWS));
                return color;
            }
            ENDHLSL
        }
    }
}
