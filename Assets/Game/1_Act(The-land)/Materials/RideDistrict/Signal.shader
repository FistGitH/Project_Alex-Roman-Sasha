Shader "Campaign/Traffic signal"
{
    Properties
    {
        [HDR] _Beam ("Lens colour", Color) = (1,0,0,1)
    }
    SubShader
    {
        Tags { "Queue"="Transparent+10" "RenderType"="Transparent" "RenderPipeline"="UniversalPipeline" }
        Pass
        {
            ZWrite Off
            ZTest LEqual
            Blend One OneMinusSrcAlpha
            HLSLPROGRAM
            #pragma vertex Vert
            #pragma fragment Frag
            #include "Packages/com.unity.render-pipelines.universal/ShaderLibrary/Core.hlsl"
            CBUFFER_START(UnityPerMaterial)
                half4 _Beam;
            CBUFFER_END
            struct Varyings { float4 positionCS : SV_POSITION; float2 uv : TEXCOORD0; };
            Varyings Vert(float3 positionOS : POSITION, float2 uv : TEXCOORD0)
            {
                Varyings o;
                float3 centre = TransformObjectToWorld(float3(0,0,0));
                float depth = -TransformWorldToView(centre).z;
                // Keep distant signals legible without drawing over nearer geometry.
                float diameter = max(1.0, min(3.6, depth * 32.0 / (_ScaledScreenParams.y * UNITY_MATRIX_P._m11)));
                o.positionCS = TransformObjectToHClip(positionOS * diameter);
                o.uv = (uv - 0.5) * 7.0;
                return o;
            }
            half4 Frag(Varyings i) : SV_Target
            {
                float r = length(i.uv);
                float aa = max(fwidth(r) * 0.52, 0.025);
                float lens = 1 - smoothstep(0.94-aa, 0.94+aa, r);
                float glow = exp2(-1.12 * r*r) * (1-smoothstep(2.4,3.5,r));
                float lensGrid = cos(i.uv.x*38) * cos(i.uv.y*38) * saturate(1-aa*18);
                half3 rgb = _Beam.rgb * (lens * (0.92+0.09*lensGrid) + 0.59*glow);
                return half4(rgb + half3(.15,.15,.15)*glow*lens, lens);
            }
            ENDHLSL
        }
    }
}