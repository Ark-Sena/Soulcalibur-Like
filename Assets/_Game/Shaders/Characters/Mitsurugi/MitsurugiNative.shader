Shader "Soulcalibur/Mitsurugi Native"
{
    Properties
    {
        [MainTexture] _BaseMap("Texture d'origine", 2D) = "white" {}
        _MaskMap("Masque auxiliaire", 2D) = "white" {}
        _ReflectionMap("Reflet d'origine", 2D) = "black" {}
        [MainColor] _BaseColor("Couleur de l'effet de combat", Color) = (1,1,1,1)
        [HideInInspector] _CouleurVarianteArmure("Teinte variante d'armure (A=0 inactif)", Color) = (1,1,1,0)
        [HideInInspector] _LuminositeVariante("Luminosite variante d'armure", Float) = 1
        [HideInInspector] _MetalliqueVariante("Effet metallique variante", Range(0, 1)) = 0
        [HideInInspector] _TevStages("Etages TEV", Float) = 1
        [HideInInspector] _MaterialAmbient("Ambiance du materiau", Vector) = (0,0,0,0)
        [HideInInspector] _MaterialDiffuse("Diffusion du materiau", Vector) = (1,1,1,1)
        [HideInInspector] _MaterialSpecular("Speculaire du materiau", Vector) = (0,0,0,0)
        [HideInInspector] _GXShininess("Brillance GX", Float) = 0
        [HideInInspector] _SrcBlend("Source", Float) = 1
        [HideInInspector] _DstBlend("Destination", Float) = 0
        [HideInInspector] _ZWrite("Profondeur", Float) = 1
        [HideInInspector] _Cull("Faces", Float) = 0
        [HideInInspector] _AlphaThreshold("Seuil alpha natif", Float) = -1
    }
    SubShader
    {
        Tags { "RenderPipeline"="UniversalPipeline" "RenderType"="Opaque" "Queue"="Geometry" }
        HLSLINCLUDE
        #include "MitsurugiNative.hlsl"
        ENDHLSL
        Pass
        {
            Name "NativeColour"
            Tags { "LightMode"="UniversalForward" }
            Blend [_SrcBlend] [_DstBlend]
            ZWrite [_ZWrite]
            Cull [_Cull]
            HLSLPROGRAM
            #pragma vertex Vertex
            #pragma fragment Fragment
            #pragma multi_compile_vertex _ _ADDITIONAL_LIGHTS_VERTEX _ADDITIONAL_LIGHTS
            #pragma multi_compile_vertex _ _CLUSTER_LIGHT_LOOP
            #pragma target 3.5
            ENDHLSL
        }
        Pass
        {
            Name "ShadowCaster"
            Tags { "LightMode"="ShadowCaster" }
            // Les parties transparentes du costume ont ZWrite désactivé.
            ZWrite [_ZWrite]
            ColorMask 0
            Cull [_Cull]
            HLSLPROGRAM
            #pragma target 3.5
            #pragma vertex ShadowVertex
            #pragma fragment ShadowFragment
            #pragma multi_compile_vertex _ _CASTING_PUNCTUAL_LIGHT_SHADOW
            #include "Packages/com.unity.render-pipelines.universal/Shaders/ShadowCasterPass.hlsl"

            Interpolated ShadowVertex(Attributes vertex, float4 colour : COLOR)
            {
                Interpolated pixel = (Interpolated)0;
                pixel.position = GetShadowPositionHClip(vertex);
                pixel.uv = vertex.texcoord;
                pixel.raster.a = round(colour.a * 255.0);
                return pixel;
            }

            half4 ShadowFragment(Interpolated pixel) : SV_Target
            {
                if (_AlphaThreshold > 0.0)
                    NativeColour(pixel); // Applique la même découpe que le motif du tissu.
                return 0;
            }
            ENDHLSL
        }
    }
}
