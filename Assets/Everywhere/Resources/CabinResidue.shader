Shader "Campaign/CabinResidue" {
 Properties {
  _MainTex("Fingerprints",2D)="black"{}
  _Mist("Condensation",2D)="black"{}
  _Response("Light and breath",Vector)=(0,0,0,0)
 }
 SubShader {
 Tags { "Queue"="Transparent" "RenderType"="Transparent" "RenderPipeline"="UniversalPipeline" }
 Pass {
 Blend SrcAlpha OneMinusSrcAlpha
 Cull Off ZTest Always ZWrite Off
 HLSLPROGRAM
 #pragma vertex vert
 #pragma fragment frag
 #include "Packages/com.unity.render-pipelines.universal/ShaderLibrary/Core.hlsl"
 TEXTURE2D(_MainTex); SAMPLER(sampler_MainTex);
 TEXTURE2D(_Mist); SAMPLER(sampler_Mist);
 float4 _Response;
 struct V {float4 pos:SV_POSITION;float2 uv:TEXCOORD0;};
 V vert(float3 p:POSITION,float2 uv:TEXCOORD0){
 V o;o.pos=TransformObjectToHClip(p);o.uv=uv;return o;
 }
 half4 frag(V i):SV_Target {
 float2 uv=i.uv;
 float2 p=(uv-.5)*float2(1.33,1);
 float edge=smoothstep(.33,.66,length(p));
 float2 sampleUV=p*float2(.45,.4)+.48;
 float prints=SAMPLE_TEXTURE2D(_MainTex,sampler_MainTex,sampleUV).r;
 float haze=SAMPLE_TEXTURE2D(_Mist,sampler_Mist,uv*.76+.12).r;
 float breath=1-smoothstep(.055,.37,length((uv-float2(.48,.16))*float2(1.28,1)));
 float opacity=prints*_Response.x*edge+_Response.y*breath*(.33+.67*haze);
 float rim=smoothstep(.55,.82,length(p))*_Response.w;
 return half4(lerp(float3(.71,.84,.9),float3(.025,.065,.09),rim),min(.18,opacity)+rim*.51);
 }
 ENDHLSL
 }
 }
}