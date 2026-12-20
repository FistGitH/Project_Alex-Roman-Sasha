Shader "Hidden/Campaign/FocusMask" { SubShader { Cull Off ZWrite Off ZTest Always
 Pass {
 CGPROGRAM
 #pragma vertex vert
 #pragma fragment white
 #include "UnityCG.cginc"
 float4x4 _FocusVP;
 float4 vert(float4 p:POSITION):SV_POSITION{return mul(_FocusVP,mul(unity_ObjectToWorld,p));}
 fixed4 white():SV_Target{return 1;}
 ENDCG
 }
 }
}
