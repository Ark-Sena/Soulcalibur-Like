#ifndef GAME_GUARD_SHIELD_INCLUDED
#define GAME_GUARD_SHIELD_INCLUDED

#include "Packages/com.unity.render-pipelines.universal/ShaderLibrary/Core.hlsl"

CBUFFER_START(UnityPerMaterial)
    half4 _Color;
    float _FresnelPower;
    float _BaseOpacity;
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
};

Varyings Vert(Attributes input)
{
    Varyings output;
    output.positionWS = TransformObjectToWorld(input.positionOS.xyz);
    output.positionCS = TransformWorldToHClip(output.positionWS);
    output.normalWS = TransformObjectToWorldNormal(input.normalOS);
    return output;
}

half4 Frag(Varyings input) : SV_Target
{
    float3 vue = GetWorldSpaceNormalizeViewDir(input.positionWS);
    float fresnel = pow(1.0 - saturate(dot(normalize(input.normalWS), vue)), _FresnelPower);
    half opacite = lerp(_BaseOpacity, _Color.a, fresnel);
    return half4(_Color.rgb, opacite);
}

#endif
