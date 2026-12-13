Shader "Game/Environment/CrypteGlace"
{
    Properties
    {
        [MainTexture] _BaseMap("Texture", 2D) = "white" {}
        [MainColor] _Teinte("Teinte", Color) = (1,1,1,1)
        _Exposure("Exposition", Range(0,4)) = 1
        _ContrasteSommets("Contraste de la lumiere precalculee", Range(1,3)) = 1
        _GainPlongee("Gain du sol en plongee", Range(1,3)) = 1
        _Niveaux("Contraste, gain (decor puis sol)", Vector) = (1.34, 1.15, 0.88, 0.9)
        [NoScaleOffset] _AlphaMask("Masque (canal rouge)", 2D) = "white" {}
        [ToggleUI] _UseAlphaMask("Lire le masque", Float) = 0
        _AlphaCutoff("Seuil de transparence", Range(0,1)) = 0

        [Header(Reflet)]
        _ReflectionMap("Texture de reflet", 2D) = "black" {}
        [ToggleUI] _RepeterReflet("Repeter le reflet partage", Float) = 0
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
            #define CONTRASTE_SOMMETS
            #define SOL_CRYPTE
            #define REFLETS_ARENE
            #define REPETITION_REFLET
            #include_with_pragmas "DecorArene.hlsl"
            ENDHLSL
        }
    }
}
