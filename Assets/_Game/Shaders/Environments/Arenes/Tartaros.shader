Shader "Game/Environment/Tartaros"
{
    Properties
    {
        [MainTexture] _BaseMap("Texture", 2D) = "white" {}
        [MainColor] _Teinte("Teinte", Color) = (1,1,1,1)
        _Exposure("Exposition", Range(0,4)) = 1
        _Niveaux("Contraste, gain (decor puis sol)", Vector) = (1.015, 1.68, 0.78, 0.733)
        [NoScaleOffset] _AlphaMask("Masque (canal rouge)", 2D) = "white" {}
        [ToggleUI] _UseAlphaMask("Lire le masque", Float) = 0
        _AlphaCutoff("Seuil de transparence", Range(0,1)) = 0

        [Header(Horizon du sol)]
        _CouleurBrume("Couleur", Color) = (0.014, 0.005, 0.01, 1)
        _DebutBrume("Debut en metres", Float) = 7
        _FinBrume("Fin en metres", Float) = 21
        _DensiteBrume("Densite", Range(0,1)) = 0

        [HideInInspector] _EffectIntensity("Pulsation", Float) = 1
        [HideInInspector] _EffectAlpha("Fondu", Float) = 1
        [HideInInspector] _Atlas("Atlas", Float) = 0
        [Enum(UnityEngine.Rendering.BlendMode)] _SrcBlend("Source", Float) = 1
        [Enum(UnityEngine.Rendering.BlendMode)] _DstBlend("Destination", Float) = 0
        [Enum(UnityEngine.Rendering.BlendOp)] _BlendOp("Operation", Float) = 0
        [ToggleUI] _ZWrite("Ecriture de profondeur", Float) = 1
    }
    SubShader
    {
        Tags { "RenderPipeline"="UniversalPipeline" "RenderType"="Opaque" "Queue"="Geometry" }
        Pass
        {
            Name "Decor"
            Tags { "LightMode"="SRPDefaultUnlit" }
            Cull Off
            ZWrite [_ZWrite]
            Blend [_SrcBlend] [_DstBlend]
            BlendOp [_BlendOp]
            HLSLPROGRAM
            #define BRUME_ARENE
            #include_with_pragmas "DecorArene.hlsl"
            ENDHLSL
        }
    }
}
