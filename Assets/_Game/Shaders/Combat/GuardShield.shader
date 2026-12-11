Shader "Game/Combat/GuardShield"
{
    Properties
    {
        [HDR] _Color ("Couleur", Color) = (0.12, 0.45, 0.95, 0.22)
        _FresnelPower ("Puissance Fresnel", Range(0.5, 8)) = 4.5
        _BaseOpacity ("Opacite centrale", Range(0, 1)) = 0.01
        _DureeOnde ("Duree de l'onde (s)", Range(0.08, 0.5)) = 0.28
        [HideInInspector] _DebutOnde ("Dernier blocage", Float) = -100
        [HideInInspector] _IntensiteOnde ("Intensite du blocage", Float) = 4.2
    }
    SubShader
    {
        Tags { "RenderPipeline"="UniversalPipeline" "Queue"="Transparent" "RenderType"="Transparent" }
        Pass
        {
            Tags { "LightMode"="SRPDefaultUnlit" }
            Blend SrcAlpha OneMinusSrcAlpha
            ZWrite Off
            Cull Back

            HLSLPROGRAM
            #pragma vertex Vert
            #pragma fragment Frag
            #include "GuardShield.hlsl"
            ENDHLSL
        }
    }
}
