Shader "Campaign/City glazing"
{
    SubShader
    {
        Tags { "RenderType"="Opaque" "RenderPipeline"="UniversalPipeline" }
        Pass
        {
            Cull Off
            HLSLPROGRAM
            #pragma vertex Vert
            #pragma fragment Frag
            #pragma multi_compile_fog
            #include "Packages/com.unity.render-pipelines.universal/ShaderLibrary/Core.hlsl"
            float _DistrictNight;
            struct V { float4 pos : SV_POSITION; float3 world : TEXCOORD0; half3 normal : TEXCOORD1; half fog : TEXCOORD2; };
            V Vert(float3 p : POSITION, float3 normal : NORMAL)
            {
                V o;
                o.world = TransformObjectToWorld(p);
                o.pos = TransformWorldToHClip(o.world);
                o.fog = ComputeFogFactor(o.pos.z);
                o.normal = TransformObjectToWorldNormal(normal);
                return o;
            }
            float noise(float2 seed) { return frac(52.982 * frac(dot(seed, float2(.06711056,.00583715)))); }
            half4 Frag(V i) : SV_Target
            {
                float3 view = GetWorldSpaceNormalizeViewDir(i.world);
                float3 n = normalize(i.normal);
                float3 reflected = reflect(-view,n);
                float across = abs(n.z) > .5 ? i.world.x : i.world.z;
                float2 room = floor(float2(across/4.5, (i.world.y - 3.9)/3));
                float seed = noise(room+floor(i.world.xz*abs(n.xz)*.5));
                float facing = abs(dot(n,view));
                float sky = smoothstep(.08,.88,reflected.y);
                half3 glass = lerp(half3(.021,.036,.055),half3(.28,.42,.55),sky);
                float grazing = pow(1-saturate(facing),4);
                glass *= .52+.5*seed+.75*grazing;
                float groundFloor = 1-smoothstep(8.7,9.3,i.world.y);
                float occupied = step(.84-.19*groundFloor-.48*_DistrictNight,seed);
                float blinds = .73+.27*smoothstep(-.4,.15,sin(i.world.y*10.4));
                float inside = occupied * blinds * (.23 + .66 * facing);
                glass += half3(.52,.28,.098) * inside * (1+2*_DistrictNight);
                return half4(MixFog(glass,i.fog),1);
            }
            ENDHLSL
        }
    }
}