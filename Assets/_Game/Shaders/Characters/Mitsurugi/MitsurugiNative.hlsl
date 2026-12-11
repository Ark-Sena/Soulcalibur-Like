#include "Packages/com.unity.render-pipelines.universal/ShaderLibrary/Core.hlsl"
#include "Packages/com.unity.render-pipelines.universal/ShaderLibrary/Lighting.hlsl"
#include "Packages/com.unity.render-pipelines.core/ShaderLibrary/Color.hlsl"

TEXTURE2D(_BaseMap); SAMPLER(sampler_BaseMap);
TEXTURE2D(_MaskMap); SAMPLER(sampler_MaskMap);
TEXTURE2D(_ReflectionMap); SAMPLER(sampler_ReflectionMap);
CBUFFER_START(UnityPerMaterial)
    float4 _BaseColor;
    float4 _CouleurVarianteArmure;
    float _LuminositeVariante;
    float4 _MaterialAmbient, _MaterialDiffuse, _MaterialSpecular;
    float _TevStages, _GXShininess, _AlphaThreshold;
CBUFFER_END

struct Input
{
    float3 position : POSITION;
    float3 normal : NORMAL;
    float2 uv : TEXCOORD0;
    float4 colour : COLOR;
};
struct Interpolated
{
    float4 position : SV_POSITION;
    float2 uv : TEXCOORD0;
    float2 reflectionUV : TEXCOORD1;
    float4 raster : TEXCOORD2;
};

// Les couleurs et les textures originales sont des valeurs RGB encodees sur 8 bits.
int3 Product8(int3 multiplier, int3 coefficient, int scale)
{
    int3 fraction = coefficient + coefficient / 128;
    return (multiplier * fraction * scale + 128) / 256;
}

float3 CostumeLight(Light source, float3 normalWorld, float3 viewDirection)
{
    float3 colour = source.color * source.distanceAttenuation;
    float3 diffuse = LightingLambert(colour, source.direction, normalWorld) * _MaterialDiffuse.rgb;
    if (_GXShininess > 0.0 && dot(normalWorld, source.direction) > 0.0)
        diffuse += LightingSpecular(colour, source.direction, normalWorld, viewDirection, _MaterialSpecular, _GXShininess * 1.6);
    return diffuse;
}

float3 SceneVertexColour(float3 vertexColour, VertexPositionInputs pos, float3 normalWorld)
{
    float3 viewDirection = GetWorldSpaceNormalizeViewDir(pos.positionWS);
    // Les couleurs des atlas et des sommets sont encodées en sRGB.
    float3 ambient = max(unity_AmbientSky.rgb, 0.0);
    #if !defined(UNITY_COLORSPACE_GAMMA)
        ambient = LinearToSRGB(ambient);
    #endif
    float3 lighting = _MaterialAmbient.rgb + ambient;
    lighting += CostumeLight(GetMainLight(), normalWorld, viewDirection);

    #if defined(_ADDITIONAL_LIGHTS) || defined(_ADDITIONAL_LIGHTS_VERTEX) || USE_CLUSTER_LIGHT_LOOP
        InputData inputData = (InputData)0;
        inputData.positionWS = pos.positionWS;
        inputData.normalizedScreenSpaceUV = saturate(pos.positionNDC.xy / pos.positionNDC.w);
        #if USE_CLUSTER_LIGHT_LOOP
            // Forward+ énumère séparément les directionnelles d'appoint et les lumières locales.
            for (uint i = 0; i < min(URP_FP_DIRECTIONAL_LIGHTS_COUNT, MAX_VISIBLE_LIGHTS); ++i)
                lighting += CostumeLight(GetAdditionalLight(i, pos.positionWS), normalWorld, viewDirection);
        #endif
        uint count = GetAdditionalLightsCount();
        LIGHT_LOOP_BEGIN(count)
            lighting += CostumeLight(GetAdditionalLight(lightIndex, pos.positionWS), normalWorld, viewDirection);
        LIGHT_LOOP_END
    #endif

    return round(vertexColour * saturate(lighting * 0.5) * 255.0);
}

Interpolated Vertex(Input vertex)
{
    VertexPositionInputs pos = GetVertexPositionInputs(vertex.position);
    float3 rawNormalWorld = TransformObjectToWorldNormal(vertex.normal, false);
    float3 normalWorld = normalize(rawNormalWorld);
    float3 normalView = mul((float3x3)UNITY_MATRIX_V, rawNormalWorld);

    Interpolated result;
    result.position = pos.positionCS;
    result.uv = vertex.uv;
    // Le reflet texturé de l'armure et de la lame utilise la normale brute vue par la caméra.
    result.reflectionUV = float2(0.5 + normalView.x * 0.5, 0.5 - normalView.y * 0.5);
    result.raster.rgb = SceneVertexColour(vertex.colour.rgb, pos, normalWorld);
    result.raster.a = round(vertex.colour.a * 255.0);
    return result;
}

float4 NativeColour(Interpolated pixel)
{
    float4 sampleTex = SAMPLE_TEXTURE2D(_BaseMap, sampler_BaseMap, pixel.uv);
    // Adaptation prototype pour distinguer J1/J2 sans modifier le maillage 1P :
    // recolore uniquement les pixels rouges de l'armure en préservant l'or, le métal et le tissu neutre.
    if (_CouleurVarianteArmure.a > 0.001)
    {
        float r = sampleTex.r;
        float g = sampleTex.g;
        float b = sampleTex.b;
        float maxGB = max(g, b);
        float dominanteRouge = saturate((r - maxGB) * 3.5);
        float horsOr = saturate((r * 0.72 - g) * 6.0);
        float masque = dominanteRouge * horsOr * _CouleurVarianteArmure.a;
        float valeur = saturate(max(r, maxGB) * _LuminositeVariante);
        float3 teinte = _CouleurVarianteArmure.rgb * valeur;
        sampleTex.rgb = lerp(sampleTex.rgb, teinte, masque);
    }

    int4 textureValue = (int4)round(sampleTex * 255.0);
    int4 raster = (int4)round(pixel.raster);
    int3 diffuse = clamp(Product8(raster.rgb, textureValue.rgb, 2), 0, 255);
    int alphaTexture = textureValue.a;
    if (_TevStages > 1.5)
        alphaTexture = (int)round(SAMPLE_TEXTURE2D(_MaskMap, sampler_MaskMap, pixel.uv).r * 255.0);
    if (_TevStages > 2.5)
    {
        int3 reflection = (int3)round(SAMPLE_TEXTURE2D(_ReflectionMap, sampler_ReflectionMap, pixel.reflectionUV).rgb * 255.0);
        diffuse = clamp(diffuse + Product8(alphaTexture.xxx, reflection, 1), 0, 255);
    }
    float alpha = ((raster.a * (alphaTexture + alphaTexture / 128) + 128) / 256) / 255.0;
    clip(alpha - _AlphaThreshold);
    float3 rgb = diffuse / 255.0;
    return float4(rgb, alpha);
}

float4 Fragment(Interpolated pixel) : SV_Target
{
    float4 result = NativeColour(pixel);
    #if !defined(UNITY_COLORSPACE_GAMMA)
        result.rgb = SRGBToLinear(result.rgb);
    #endif
    return result * _BaseColor;
}
