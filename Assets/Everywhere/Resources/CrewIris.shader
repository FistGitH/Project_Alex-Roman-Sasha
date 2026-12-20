Shader "Campaign/CrewIris"
{
 Properties { _Iris("Iris",Color)=(.24,.15,.08,1) _Look("Focus",Vector)=(0,0,0,0) }
 SubShader {
 Tags { "RenderType"="Opaque" "RenderPipeline"="UniversalPipeline" }
 Pass {
 HLSLPROGRAM
 #pragma vertex vert
 #pragma fragment frag
 #include "Packages/com.unity.render-pipelines.universal/ShaderLibrary/Core.hlsl"
 #include "Packages/com.unity.render-pipelines.universal/ShaderLibrary/Lighting.hlsl"
 struct v2f {float4 pos:SV_POSITION; float2 uv:TEXCOORD0; float3 normal:TEXCOORD1;};
 CBUFFER_START(UnityPerMaterial)
 float4 _Iris;
 float4 _Look;
 CBUFFER_END
 v2f vert(float4 p:POSITION,float2 uv:TEXCOORD0,float3 n:NORMAL){
 v2f o;o.pos=TransformObjectToHClip(p.xyz);o.uv=uv;o.normal=TransformObjectToWorldNormal(n);return o;
 }
 half4 frag(v2f i):SV_Target{
 float2 p=i.uv-_Look.xy;
 float r=length(p);
 float aa=clamp(fwidth(r),.018,.35);
 float fiber=sin(43*atan2(p.y,p.x)+r*7)*.12;
 float3 iris=lerp(float3(.003,.003,.003),_Iris.rgb*(.85+fiber),smoothstep(.41-aa,.41+aa,r));
 iris*=1-.76*smoothstep(.72,1.,r);
 float3 white=float3(.43,.39,.36)*(.52+.48*smoothstep(-.86,.18,-i.uv.y));
 float3 rgb=lerp(iris,white,smoothstep(.96-aa,.96+aa,r));
 float light=clamp(dot(SampleSH(normalize(i.normal)),float3(.65,1.3,.25))+.18,.18,.84);
 float glint=1-smoothstep(.06,.16+aa,length(p-float2(-.26,.24)));
 return half4((rgb+.62*glint)*light,1);
 }
 ENDHLSL
 }
 }
}
