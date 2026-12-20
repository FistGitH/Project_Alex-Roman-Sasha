Shader "Hidden/Campaign/FocusLine"
{
 Properties { _MainTex("Mask",2D)="black"{} }
 SubShader {
 Tags { "Queue"="Transparent" }
 Cull Off ZWrite Off ZTest Always
 Pass {
 Blend SrcAlpha OneMinusSrcAlpha
 CGPROGRAM
 #pragma vertex vert_img
 #pragma fragment ink
 #include "UnityCG.cginc"
 sampler2D _MainTex;
 float4 _MainTex_TexelSize;
 fixed4 ink(v2f_img i):SV_Target {
 float2 d=_MainTex_TexelSize.xy*1.55;
 float edge=0;
 [unroll] for(int x=-1;x<=1;x++)
 [unroll] for(int y=-1;y<=1;y++)
 edge=max(edge,tex2D(_MainTex,i.uv+float2(x,y)*d).r);
 return fixed4(1,.86,.16,.89*saturate(edge-tex2D(_MainTex,i.uv).r));
 }
 ENDCG
 }
 }
}
