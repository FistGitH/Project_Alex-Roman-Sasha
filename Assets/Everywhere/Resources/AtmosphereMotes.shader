Shader "Campaign/Airborne moisture"
{
    Properties { _MainTex ("Mask", 2D) = "white" {} }
    SubShader
    {
        Tags { "Queue"="Transparent" "RenderType"="Transparent" "RenderPipeline"="UniversalPipeline" }
        Pass
        {
            Blend SrcAlpha OneMinusSrcAlpha
            ZWrite Off
            Cull Off
            HLSLPROGRAM
            #pragma vertex Vert
            #pragma fragment Frag
            #include "Packages/com.unity.render-pipelines.universal/ShaderLibrary/Core.hlsl"
            TEXTURE2D(_MainTex);
            SAMPLER(sampler_MainTex);
            // A per-material beam, only set on the ship's dust. No global shader state.
            float4 _BeamSource, _BeamAxis;
            float _AmbientLoss;
            struct Attributes { float3 pos:POSITION; float2 uv:TEXCOORD0; half4 color:COLOR; };
            struct Data { float4 pos:SV_POSITION; float2 uv:TEXCOORD0; half4 color:COLOR; };
            Data Vert(Attributes v)
            {
                Data o;
                o.pos = TransformObjectToHClip(v.pos);
                o.uv = v.uv;
                o.color = v.color;
                o.color.a *= smoothstep(.16, .64, o.pos.w);
                float3 ray=TransformObjectToWorld(v.pos)-_BeamSource.xyz;
                float d2=max(dot(ray,ray),0.0001);
                float cone=smoothstep(_BeamAxis.w, min(1.0,_BeamAxis.w+0.12),dot(ray*rsqrt(d2),_BeamAxis.xyz));
                float lit=cone*saturate(1-d2*_BeamSource.w)*step(.000001,_BeamSource.w);
                o.color.a*=lerp(1-_AmbientLoss,1.8,lit);
                o.color.rgb*=1+lit*.48;
                return o;
            }
            half4 Frag(Data i) : SV_Target
            {
                half4 mask = SAMPLE_TEXTURE2D(_MainTex,sampler_MainTex,i.uv);
                half2 delta = i.uv * 2 - 1;
                return half4(i.color.rgb,i.color.a * mask.a * mask.r * saturate(1-dot(delta,delta)));
            }
            ENDHLSL
        }
    }
}
