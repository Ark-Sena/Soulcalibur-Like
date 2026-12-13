#pragma vertex Sommet
#pragma fragment Pixel
#pragma multi_compile_instancing
#pragma multi_compile _ _MAIN_LIGHT_SHADOWS _MAIN_LIGHT_SHADOWS_CASCADE _MAIN_LIGHT_SHADOWS_SCREEN
#pragma multi_compile_fragment _ _SHADOWS_SOFT _SHADOWS_SOFT_LOW _SHADOWS_SOFT_MEDIUM _SHADOWS_SOFT_HIGH

#include "Packages/com.unity.render-pipelines.universal/ShaderLibrary/Core.hlsl"
#include "Packages/com.unity.render-pipelines.universal/ShaderLibrary/Shadows.hlsl"
#ifdef FONDU_PAROI
    #include "Packages/com.unity.render-pipelines.core/ShaderLibrary/Random.hlsl"
#endif

TEXTURE2D(_BaseMap);   SAMPLER(sampler_BaseMap);
TEXTURE2D(_AlphaMask); SAMPLER(sampler_AlphaMask);
#ifdef REFLETS_ARENE
    TEXTURE2D(_ReflectionMap); SAMPLER(sampler_ReflectionMap);
#endif

CBUFFER_START(UnityPerMaterial)
    float4 _BaseMap_ST, _BaseMap_TexelSize;
    half4 _Teinte, _Niveaux;
    float _Exposure, _EffectIntensity, _EffectAlpha, _Atlas, _UseAlphaMask, _AlphaCutoff;
    float _SrcBlend, _DstBlend, _BlendOp, _ZWrite;
    #ifdef CONTRASTE_SOMMETS
        float _ContrasteSommets;
    #endif
    #ifdef SOL_CRYPTE
        float _GainPlongee;
    #endif
    #ifdef REPETITION_TEXTURE
        float _RepeterTexture;
    #endif
    #ifdef REPETITION_REFLET
        float _RepeterReflet;
    #endif
    #ifdef ONDE_RIVE
        float _Ondulation;
    #endif
    #ifdef FONDU_PAROI
        float _OpaciteParoi;
    #endif
    #ifdef REFLETS_ARENE
        float4 _ReflectionMap_ST;
        float _ForceReflet, _ModeReflet;
    #endif
    #ifdef BRUME_ARENE
        half4 _CouleurBrume;
        float _DebutBrume, _FinBrume, _DensiteBrume;
    #endif
CBUFFER_END

struct Entree
{
    float3 positionOS : POSITION;
    float3 normalOS : NORMAL;
    float2 uv : TEXCOORD0;
    half4 couleur : COLOR;
    UNITY_VERTEX_INPUT_INSTANCE_ID
};

struct Interpolation
{
    float4 positionCS : SV_POSITION;
    float3 positionWS : TEXCOORD0;
    float2 uv : TEXCOORD1;
    half4 couleur : COLOR;
    half sol : TEXCOORD2;
    #ifdef REFLETS_ARENE
        half3 normaleWS : TEXCOORD3;
    #endif
    UNITY_VERTEX_OUTPUT_STEREO
};

Interpolation Sommet(Entree entree)
{
    Interpolation sortie;
    UNITY_SETUP_INSTANCE_ID(entree);
    UNITY_INITIALIZE_VERTEX_OUTPUT_STEREO(sortie);
    sortie.positionWS = TransformObjectToWorld(entree.positionOS);
    sortie.positionCS = TransformWorldToHClip(sortie.positionWS);
    half3 normale = TransformObjectToWorldNormal(entree.normalOS);
    #ifdef REFLETS_ARENE
        sortie.normaleWS = normale;
    #endif

    // La lumière statique est déjà dans les sommets. Le sol a son propre contraste.
    sortie.sol = smoothstep(0.58, 0.92, abs(normale.y)) * saturate((1.1 - abs(sortie.positionWS.y)) / 0.72);
    sortie.couleur = entree.couleur * _Teinte;
    #ifdef CONTRASTE_SOMMETS
        // Renforcer les écarts de lumière sans accentuer les détails de l'albédo.
        if (_ContrasteSommets > 1)
            sortie.couleur.rgb *= PositivePow(2 * entree.couleur.rgb, _ContrasteSommets - 1);
    #endif
    sortie.couleur.rgb *= _Exposure * _EffectIntensity;
    sortie.couleur.a *= _EffectAlpha;

    float2 uv = entree.uv;
    if (_Atlas > 0.5)
    {
        float2 marge = 0.5 * _BaseMap_TexelSize.xy / max(abs(_BaseMap_ST.xy), 0.0001);
        uv = lerp(marge, 1 - marge, saturate(uv));
    }
    sortie.uv = uv * _BaseMap_ST.xy + _BaseMap_ST.zw;
    return sortie;
}

#ifdef REFLETS_ARENE
half3 Reflet(Interpolation surface)
{
    float3 normale = SafeNormalize(surface.normaleWS);
    float3 vue = GetWorldSpaceNormalizeViewDir(surface.positionWS);
    float3 direction = lerp(normale, reflect(-vue, normale), _ModeReflet);
    float2 uv = TransformWorldToViewDir(direction).xy * float2(0.5, -0.5) + 0.5;
    uv = TRANSFORM_TEX(uv, _ReflectionMap);
    #ifdef REPETITION_REFLET
        return _RepeterReflet > 0.5 ? SAMPLE_TEXTURE2D(_ReflectionMap, sampler_LinearRepeat, uv).rgb
                                    : SAMPLE_TEXTURE2D(_ReflectionMap, sampler_ReflectionMap, uv).rgb;
    #else
        return SAMPLE_TEXTURE2D(_ReflectionMap, sampler_ReflectionMap, uv).rgb;
    #endif
}
#endif

// Deux matériaux peuvent partager la même texture avec des modes de répétition différents.
half4 LireTexture(float2 uv)
{
    #ifdef REPETITION_TEXTURE
        return _RepeterTexture > 0.5 ? SAMPLE_TEXTURE2D(_BaseMap, sampler_LinearRepeat, uv)
                                     : SAMPLE_TEXTURE2D(_BaseMap, sampler_BaseMap, uv);
    #else
        return SAMPLE_TEXTURE2D(_BaseMap, sampler_BaseMap, uv);
    #endif
}

half4 Pixel(Interpolation surface) : SV_Target
{
    half4 couleur = LireTexture(surface.uv) * surface.couleur;
    #ifdef MODULATION_VERRIERE
        // DstColor / SrcColor multiplie le fond par deux fois le masque après exposition.
        if (_SrcBlend == 2 && _DstBlend == 3)
            couleur.rgb = 0.5 * PositivePow(2 * couleur.rgb, 2.2);
    #endif
    #ifdef ONDE_RIVE
        if (_Ondulation > 0.5)
        {
            // Anneaux irréguliers sur le carré animé. Les bords restent entièrement transparents.
            float2 p = surface.uv * 2 - 1;
            float r = length(p) + 0.014 * sin(21 * p.x) * cos(13 * p.y);
            float vague = cos(39 * r);
            half anneaux = smoothstep(0.52, 1, vague) * smoothstep(0.22, 0.68, r);
            couleur.a *= anneaux * (1 - smoothstep(0.83, 0.97, r));
        }
    #endif
    half masque = 1;
    if (_UseAlphaMask > 0.5)
        masque = SAMPLE_TEXTURE2D(_AlphaMask, sampler_AlphaMask, surface.uv).r;

    couleur.a *= masque;
    clip(couleur.a - _AlphaCutoff);
    if (_ZWrite > 0.5)
    {
        #ifdef FONDU_PAROI
            // Une trame fixe conserve la profondeur et le découpage des barreaux opaques.
            if (_OpaciteParoi < 1)
                clip(_OpaciteParoi - InterleavedGradientNoise(surface.positionCS.xy, 0));
        #endif
        half2 niveaux = lerp(_Niveaux.xy, _Niveaux.zw, surface.sol);
        couleur.rgb = 0.18 * niveaux.y * PositivePow(couleur.rgb / 0.18, niveaux.x);
        #ifdef SOL_CRYPTE
            // Approximation du gain observé entre les vues rasantes et plongeantes des cryptes.
            half elevation = GetWorldSpaceNormalizeViewDir(surface.positionWS).y;
            couleur.rgb *= lerp(1, _GainPlongee, surface.sol * smoothstep(0.32, 0.85, elevation));
        #endif
    }

    #ifdef REFLETS_ARENE
        if (_ForceReflet > 0)
            couleur.rgb += Reflet(surface) * masque * _ForceReflet;
    #endif
    if (_ZWrite > 0.5)
        couleur.rgb *= MainLightRealtimeShadow(TransformWorldToShadowCoord(surface.positionWS));

    #ifdef BRUME_ARENE
        float distanceVue = -TransformWorldToView(surface.positionWS).z;
        half brume = _DensiteBrume * saturate((distanceVue - _DebutBrume) / max(0.01, _FinBrume - _DebutBrume));
        // Une lumière additive se dissipe. Une modulation tend vers son facteur neutre.
        half3 fond = _CouleurBrume.rgb;
        if (_DstBlend == 1) fond = 0;
        if (_SrcBlend == 2) fond = _DstBlend == 0 ? 1 : 0.5;
        couleur.rgb = lerp(couleur.rgb, fond, brume);
    #endif
    return couleur;
}
