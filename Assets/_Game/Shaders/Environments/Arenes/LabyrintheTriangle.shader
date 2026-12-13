Shader "Game/Environment/LabyrintheTriangle"
{
    Properties
    {
        [MainTexture] _BaseMap("Texture", 2D) = "white" {}
        [MainColor] _Teinte("Teinte", Color) = (1,1,1,1)
        _Exposure("Exposition", Range(0,4)) = 1
        _Niveaux("Contraste, gain (decor puis sol)", Vector) = (1.01, 0.836, 1.08, 1.035)
        [NoScaleOffset] _AlphaMask("Masque (canal rouge)", 2D) = "white" {}
        [ToggleUI] _UseAlphaMask("Lire le masque", Float) = 0
        _AlphaCutoff("Seuil de transparence", Range(0,1)) = 0

        [Header(Brume)]
        _CouleurBrume("Couleur", Color) = (0.492, 0.485, 0.68, 1)
        _DebutBrume("Debut en metres", Float) = 17
        _FinBrume("Fin en metres", Float) = 167
        _DensiteBrume("Densite", Range(0,1)) = 0.73

        [Header(Reflet)]
        _ReflectionMap("Texture de reflet", 2D) = "black" {}
        _ForceReflet("Intensite", Range(0,1)) = 0
        [Enum(Normale,0,Vue,1)] _ModeReflet("Direction", Float) = 0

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
            #define REFLETS_ARENE
            #include_with_pragmas "DecorArene.hlsl"
            ENDHLSL
        }
    }
}
