Shader "Campaign/SolePrint"
{
 Properties { _MainTex("Wetness variation",2D)="white"{} _Stamp("Contact",Vector)=(0,1,1,0) }
 SubShader {
 Tags { "Queue"="Transparent-20" "RenderType"="Transparent" "RenderPipeline"="UniversalPipeline" }
 Pass {
 ZWrite Off
 Blend SrcAlpha OneMinusSrcAlpha
 Offset -1,-1
 HLSLPROGRAM
 #pragma vertex vert
 #pragma fragment frag
 #include "Packages/com.unity.render-pipelines.universal/ShaderLibrary/Core.hlsl"
 TEXTURE2D(_MainTex);
 SAMPLER(sampler_MainTex);
 float4 _Stamp;
 struct V {float4 pos:SV_POSITION; float2 uv:TEXCOORD0;};
 V vert(float3 p:POSITION,float2 uv:TEXCOORD0){
    V o;o.pos=TransformObjectToHClip(p);o.uv=uv;return o;
 }
 half4 frag(V i):SV_Target {
    float2 p=i.uv*2-1;
    p.x*=_Stamp.z;
    float heel=length(float2((p.x-.08)/.71,(p.y+.6)/.38));
    float toe=length(float2((p.x+.12*p.y)/.89,(p.y-.41)/.57));
    float rim=min(toe,heel);
    float mask=1-smoothstep(.88,1,rim);
    float tread=abs(frac(8*p.y+abs(p.x)*.68)-.5);
    float grit=SAMPLE_TEXTURE2D(_MainTex,sampler_MainTex,i.uv).r;
    float fade=1-smoothstep(3,19,_Time.y-_Stamp.x);
    float wet=mask*fade*_Stamp.y*(.35+.65*grit);
    float rubber=1-smoothstep(.24,.38,tread);
    half3 tint=_Stamp.w>1.5?half3(.24,.006,.003):_Stamp.w>.5?half3(.085,.028,.009):half3(.014,.028,.038);
    return half4(tint,wet*(.21+.53*rubber));
 }
 ENDHLSL
 }
 }
}
