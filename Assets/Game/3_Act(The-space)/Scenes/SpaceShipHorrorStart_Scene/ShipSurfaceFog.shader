Shader "Ship/Surface Fog"
{
    Properties
    {
        _FogTint ("Haze colour", Color) = (0.13, 0.18, 0.23, 1)
        _Density ("Density", Range(0, 0.08)) = 0.009
        _MaxOpacity ("Maximum opacity", Range(0, 1)) = 0.14
    }
    SubShader
    {
        Tags { "RenderPipeline" = "UniversalPipeline" }
        Pass
        {
            ZWrite Off
            ZTest Equal
            Cull Off
            Blend SrcAlpha OneMinusSrcAlpha
            ColorMask RGB
            HLSLPROGRAM
            #pragma vertex Vert
            #pragma fragment Frag
            #pragma multi_compile_instancing
            #include "Packages/com.unity.render-pipelines.universal/ShaderLibrary/Core.hlsl"
            CBUFFER_START(UnityPerMaterial)
                half4 _FogTint;
                float _Density;
                float _MaxOpacity;
            CBUFFER_END
            struct Attributes
            {
                float4 positionOS : POSITION;
                UNITY_VERTEX_INPUT_INSTANCE_ID
            };
            struct Varyings
            {
                float4 positionCS : SV_POSITION;
                float depth : TEXCOORD0;
                UNITY_VERTEX_OUTPUT_STEREO
            };
            Varyings Vert(Attributes input)
            {
                UNITY_SETUP_INSTANCE_ID(input);
                Varyings output;
                UNITY_INITIALIZE_VERTEX_OUTPUT_STEREO(output);
                VertexPositionInputs vertex = GetVertexPositionInputs(input.positionOS.xyz);
                output.positionCS = vertex.positionCS;
                output.depth = max(0, -vertex.positionVS.z);
                return output;
            }
            half4 Frag(Varyings input) : SV_Target
            {
                float d = _Density * input.depth;
                return half4(_FogTint.rgb, _MaxOpacity * (1.0 - exp(-d * d)));
            }
            ENDHLSL
        }
    }
}
