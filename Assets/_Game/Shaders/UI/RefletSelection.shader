Shader "Game/UI/RefletSelection"
{
    Properties
    {
        [PerRendererData] _MainTex ("Bandeau", 2D) = "white" {}
        _Largeur ("Largeur du reflet", Range(0.015, 0.25)) = 0.10
        _Vitesse ("Passages par seconde", Range(0.1, 2)) = 0.48
        _Intensite ("Intensite du reflet", Range(0, 3)) = 1.4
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
            // Le temps de jeu reste figé pendant la pause.
            float _TempsRefletPausePAL;
            CBUFFER_START(UnityPerMaterial)
                float _Largeur, _Vitesse, _Intensite;
            CBUFFER_END

            struct Attributs
            {
                float4 positionOS : POSITION;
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
                o.positionCS = TransformObjectToHClip(v.positionOS.xyz);
                o.uv = v.uv;
                o.couleur = v.couleur;
                return o;
            }

            half4 Frag(Sommets i) : SV_Target
            {
                half4 metal = SAMPLE_TEXTURE2D(_MainTex, sampler_MainTex, i.uv);
                float centre = frac((_Time.y + _TempsRefletPausePAL) * _Vitesse) * 1.8 - 0.35;
                float distanceBande = abs(i.uv.x + i.uv.y * 0.17 - centre);
                float bande = 1.0 - smoothstep(0.0, _Largeur, distanceBande);
                // Le fond sombre de la plaque garde sa lisibilité sous le libellé.
                float reflet = bande * saturate(metal.r * 3.0) * _Intensite;
                return half4(metal.rgb * (1.0 + reflet) * i.couleur.rgb,
                    metal.a * i.couleur.a);
            }
            ENDHLSL
        }
    }
}

