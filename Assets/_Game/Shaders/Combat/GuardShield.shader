Shader "Game/Combat/GuardShield"
{
    Properties
    {
        [HDR] _Color ("Couleur", Color) = (0.1, 0.5, 1.5, 0.65)
        _FresnelPower ("Puissance Fresnel", Range(0.5, 8)) = 3
        _BaseOpacity ("Opacite centrale", Range(0, 1)) = 0.04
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
