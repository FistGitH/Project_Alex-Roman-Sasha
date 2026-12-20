Shader "Campaign/Windscreen" {
 Properties { _MainTex("Moisture",2D)="white"{} _Rain("Rain",Range(0,1))=0 }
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
 float _Rain;
 struct V {float4 pos:SV_POSITION;float2 uv:TEXCOORD0;};
 V vert(float3 p:POSITION,float2 uv:TEXCOORD0){
 V o;o.pos=TransformObjectToHClip(p);o.uv=uv;return o;
 }
 float hash(float2 p){return frac(sin(dot(p,float2(41.38,91.74)))*13748.2);}
 half4 frag(V i):SV_Target {
 float2 uv=i.uv;
 float2 p=(uv-float2(.39,.335))*float2(1.65,1);
 float t=_Time.y;
 float angle=atan2(p.x,p.y);
 float sweep=sin(t*2.35)*.99+.12;
 float blade=length(p)*abs(angle-sweep);
 float limit=smoothstep(.15,.16,length(p))*(1-smoothstep(.89,.90,length(p)));
 float arm=1-smoothstep(.23,.24,length(p));
 float rubber=max((1-smoothstep(.004,.009,blade))*limit,arm*(1-smoothstep(.003,.006,blade)));
 float wipe=saturate(1-abs(sweep-angle)*1.3)*limit;
 float2 g=uv*float2(67,34);
 float rnd=hash(floor(g));
 float age=frac(t*(.18+.1*rnd)+rnd*42);
 float2 q=frac(g)-float2(.16+.68*hash(floor(g)+13),.71+.14*rnd-age*age*.55);
 q.y*=.71;
 float bead=(1-smoothstep(.09,.17,length(q)))*step(.48,rnd)*sin(age*PI);
 float edge=smoothstep(.28,.65,length(uv-.5));
 float mist=SAMPLE_TEXTURE2D(_MainTex,sampler_MainTex,uv).r*edge;
 float alpha=.7*_Rain*(1-wipe)*(.32*bead+.13*mist);
 return half4(lerp(float3(.65,.8,.93)+q.y*2,float3(.016,.022,.028),rubber),max(alpha,rubber*saturate(_Rain*4))*smoothstep(.365,.41,uv.y)*(1-smoothstep(.42,.48,abs(uv.x-.5))));
 }
 ENDHLSL
 }
 }
}

