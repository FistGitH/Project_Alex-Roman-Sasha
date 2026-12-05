Shader "Ship/Damaged CRT"
{
 Properties
 {
  _BaseColor ("Phosphor", Color) = (.55,.12,.78,1)
  _Power ("Power", Range(0,1)) = 1
 }
 SubShader
 {
  Tags { "RenderPipeline"="UniversalPipeline" "RenderType"="Opaque" }
  Pass
  {
   Tags { "LightMode"="UniversalForwardOnly" }
   Cull Off
   HLSLPROGRAM
   #pragma vertex Vert
   #pragma fragment Frag
   #include "Packages/com.unity.render-pipelines.universal/ShaderLibrary/Core.hlsl"
   CBUFFER_START(UnityPerMaterial)
   half4 _BaseColor;
   half _Power;
   CBUFFER_END
   struct V { float4 pos:SV_POSITION; float2 uv:TEXCOORD0; };
   V Vert(float4 vertex:POSITION,float2 uv:TEXCOORD0){ V o; o.pos=TransformObjectToHClip(vertex.xyz);o.uv=uv;return o; }
   float Hash(float2 p){return frac(sin(dot(p,float2(12.9898,78.233)))*43758.5453);}
   half4 Frag(V i):SV_Target
   {
    float t=_Time.y,frame=floor(t*19),scanRow=floor(i.uv.y*145);
    float fault=step(.88,Hash(float2(floor(t*2),9)));
    float tear=fault*step(.58,Hash(float2(floor(scanRow/9),frame)));
    float2 pixel=floor(float2(i.uv.x*232+tear*19,i.uv.y*145));
    float snow=Hash(pixel+frame*.73);
    float band=saturate(1-abs(frac(i.uv.y*.8-t*.23)-.5)*20);
    float scan=.69+.31*cos(i.uv.y*145*6.283);
    float carrier=.18+.30*snow+.24*band+.32*tear;
    return half4(_Power*lerp(_BaseColor.rgb,float3(.8,.86,.91),snow*.46+tear*.27)*carrier*scan,1);
   }
   ENDHLSL
  }
 }
}
