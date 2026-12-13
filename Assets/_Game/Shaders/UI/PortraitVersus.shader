Shader "Game/UI/PortraitVersus"
{
    Properties
    {
        [PerRendererData] _MainTex ("Aperçu", 2D) = "white" {}
        [ToggleUI] _FonduBas ("Fondu du buste", Float) = 1
    }
    SubShader
    {
        Tags { "Queue"="Transparent" "RenderType"="Transparent" "RenderPipeline"="UniversalPipeline" }
        Pass
        {
            Cull Off
            ZWrite Off
            ZTest [unity_GUIZTestMode]
            Blend SrcAlpha OneMinusSrcAlpha

            HLSLPROGRAM
            #pragma vertex Vert
            #pragma fragment Frag
            #include "Packages/com.unity.render-pipelines.universal/ShaderLibrary/Core.hlsl"

            TEXTURE2D(_MainTex);
            SAMPLER(sampler_MainTex);
            CBUFFER_START(UnityPerMaterial)
                half _FonduBas;
            CBUFFER_END

            struct Attributs
            {
                float3 positionOS : POSITION;
                float2 uv : TEXCOORD0;
                half4 couleur : COLOR;
            };

            struct Sommets
            {
                float4 positionCS : SV_POSITION;
                float2 uv : TEXCOORD0;
                half4 couleur : COLOR;
            };

            Sommets Vert(Attributs v)
            {
                Sommets o;
                o.positionCS = TransformObjectToHClip(v.positionOS);
                o.uv = v.uv;
                o.couleur = v.couleur;
                return o;
            }

            half4 Frag(Sommets i) : SV_Target
            {
                half4 portrait = SAMPLE_TEXTURE2D(_MainTex, sampler_MainTex, i.uv);
                // La caméra efface en noir transparent ; l'alpha sert aussi aux reflets sur les matériaux.
                half couverture = max(portrait.a, max(portrait.r, max(portrait.g, portrait.b)));
                half fonduBas = lerp(1.0h, smoothstep(0.065h, 0.28h, i.uv.y), _FonduBas);
                return half4(portrait.rgb, saturate(couverture * 255.0h) * fonduBas) * i.couleur;
            }
            ENDHLSL
        }
    }
}
