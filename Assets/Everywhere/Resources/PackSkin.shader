Shader "Hidden/Campaign/Pack skin response"
{
    Properties { _MainTex("Linear roughness", 2D) = "white" {} }
    SubShader
    {
        Cull Off ZWrite Off ZTest Always
        Pass
        {
            CGPROGRAM
            #pragma vertex vert_img
            #pragma fragment frag
            #include "UnityCG.cginc"
            sampler2D _MainTex;
            fixed4 frag(v2f_img i) : SV_Target
            {
                half roughness = tex2D(_MainTex, i.uv).r;
                return half4(0,0,0,clamp(1.0h - roughness,0.12h,0.58h));
            }
            ENDCG
        }
    }
}