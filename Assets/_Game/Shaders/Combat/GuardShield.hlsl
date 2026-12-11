#ifndef GAME_GUARD_SHIELD_INCLUDED
#define GAME_GUARD_SHIELD_INCLUDED

#include "Packages/com.unity.render-pipelines.universal/ShaderLibrary/Core.hlsl"

CBUFFER_START(UnityPerMaterial)
    half4 _Color;
    float _FresnelPower;
    float _BaseOpacity;
    float _DebutOnde;
    float _DureeOnde;
    float _IntensiteOnde;
CBUFFER_END

struct Attributes
{
    float4 positionOS : POSITION;
    float3 normalOS : NORMAL;
};

struct Varyings
{
    float4 positionCS : SV_POSITION;
    float3 positionWS : TEXCOORD0;
    float3 normalWS : TEXCOORD1;
    float distanceImpact : TEXCOORD2;
};

Varyings Vert(Attributes input)
{
    Varyings output;
    output.positionWS = TransformObjectToWorld(input.positionOS.xyz);
    output.positionCS = TransformWorldToHClip(output.positionWS);
    output.normalWS = TransformObjectToWorldNormal(input.normalOS);
    // La garde fait face à l'adversaire sur l'axe +Z local de la sphère.
    output.distanceImpact = (1.0 - normalize(input.normalOS).z) * 0.5;
    return output;
}

half4 Frag(Varyings input) : SV_Target
{
    float3 vue = GetWorldSpaceNormalizeViewDir(input.positionWS);
    float fresnel = pow(1.0 - saturate(dot(normalize(input.normalWS), vue)), _FresnelPower);
    half opacite = lerp(_BaseOpacity, _Color.a, fresnel);
    float progression = (_Time.y - _DebutOnde) / max(_DureeOnde, 0.001);
    float onde = 1.0 - smoothstep(0.025, 0.14, abs(input.distanceImpact - progression));
    float actif = step(0, progression) * saturate(1.0 - progression);
    onde *= actif;
    float flash = pow(actif, 2.5) * fresnel;
    // Onde et flash blanc-or métallique au blocage pour contraster nettement avec la garde maintenue.
    half3 couleurBlocage = half3(1.0, 0.94, 0.68);
    half3 rgb = _Color.rgb + (onde * _IntensiteOnde + flash * (_IntensiteOnde * 0.65)) * couleurBlocage;
    return half4(rgb, saturate(opacite + 0.80 * onde + 0.45 * flash));
}

#endif
