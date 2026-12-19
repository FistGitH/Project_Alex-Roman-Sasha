Shader "GapperGames/Volumetric_Water"
{
    Properties
    {
        _MainTex("Main Texture", 2D) = "white" {}
        [HDR] Albedo("Albedo", Color) = (1, 1, 1, 1)
        density("Density", Range(0, 1)) = 0.5
        pos("Position", Vector) = (0, 0, 0, 0)
        bounds("Bounds", Vector) = (5, 5, 5, 0)
    }
    SubShader
    {
        Tags
        {
            "RenderPipeline" = "UniversalPipeline"
            "RenderType" = "Opaque"
            "UniversalMaterialType" = "Lit"
            "Queue" = "Geometry"
        }
        Pass
        {
            Name "Universal Forward"
            Tags
            {
                "LightMode" = "UniversalForward"
            }

            Cull Off ZTest Always ZWrite Off
            HLSLPROGRAM
            #pragma target 4.5
            #pragma vertex Vert
            #pragma fragment WaterFragment
            #include "Packages/com.unity.render-pipelines.universal/ShaderLibrary/Core.hlsl"
            #include "Packages/com.unity.render-pipelines.universal/ShaderLibrary/DeclareDepthTexture.hlsl"
            #include "Packages/com.unity.render-pipelines.core/Runtime/Utilities/Blit.hlsl"
            #include "Water_Volume.hlsl"
            ENDHLSL
        }
    }
}
