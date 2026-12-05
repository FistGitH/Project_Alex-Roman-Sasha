Shader "Ship/Handling marks"
{
    Properties { _Mask ("Mask", 2D) = "white" {} _Strength ("Strength", Range(0,1)) = 0.22 }
    SubShader
    {
        Tags { "RenderPipeline"="UniversalPipeline" "RenderType"="Transparent" "Queue"="Transparent+1" }
        Pass
        {
            Blend SrcAlpha OneMinusSrcAlpha
            ZWrite Off
            Cull Off
            Offset -1, -1
            HLSLPROGRAM
            #pragma vertex Vert
            #pragma fragment Frag
            #include "Packages/com.unity.render-pipelines.universal/ShaderLibrary/Lighting.hlsl"
            TEXTURE2D(_Mask); SAMPLER(sampler_Mask);
            CBUFFER_START(UnityPerMaterial)
            float _Strength;
            CBUFFER_END
            struct V { float4 pos:SV_POSITION; float2 uv:TEXCOORD0; float3 world:TEXCOORD1; float3 normal:TEXCOORD2; };
            V Vert(float4 pos:POSITION,float2 uv:TEXCOORD0,float3 n:NORMAL)
            {
                V o;o.world=TransformObjectToWorld(pos.xyz);o.pos=TransformWorldToHClip(o.world);
                o.uv=uv;o.normal=TransformObjectToWorldNormal(n);return o;
            }
            half4 Frag(V i):SV_Target
            {
                half mask=SAMPLE_TEXTURE2D(_Mask,sampler_Mask,i.uv).r;
                half2 edge=saturate(min(i.uv,1-i.uv)*9);
                half grazing=1-abs(dot(normalize(i.normal),GetWorldSpaceNormalizeViewDir(i.world)));
                return half4(.23,.22,.20,mask*edge.x*edge.y*_Strength*(.35+grazing));
            }
            ENDHLSL
        }
    }
}