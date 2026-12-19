#ifndef Water_Volume
#define Water_Volume

CBUFFER_START(UnityPerMaterial)
float4 Albedo;
float density;
float3 pos;
float3 bounds;
CBUFFER_END

float2 random2D(float2 UV, float offset)
{
    float2x2 m = float2x2(15.27f, 47.63f, 99.41f, 89.98f);
    UV = frac(sin(mul(UV, m)));
    return float2(sin(UV.y * +offset) * 0.5f + 0.5f, cos(UV.x * offset) * 0.5f + 0.5f);
}

float random3D(float3 uv)
{
    float Coord = (uv.x + uv.y + uv.z);
    float2 _uv = float2(Coord, Coord);
    float2 noise = (frac(sin(dot(_uv, float2(12.9898, 78.233) * 2.0)) * 43758.5453));
    return (abs(noise.x + noise.y) - 1);
}

float2 Cellular(float2 UV, float AngleOffset)
{
    float2 g = floor(UV);
    float2 f = frac(UV);
    float2 res = float2(8, 8);

    [unroll]
    for (int y = -1; y <= 1; y++)
    {
        [unroll]
        for (int x = -1; x <= 1; x++)
        {
            float2 lattice = float2(x, y);
            float2 offset = random2D(lattice + g, AngleOffset);
            float dist = distance(lattice + offset, f);

            if (dist < res.x)
            {
                res.y = length(offset);
                res.x = dist;
            }
        }
    }

    return res;
}

float2 rayBoxDst(float3 boundsMin, float3 boundsMax, float3 rayOrigin, float3 invRaydir)
{
    float3 t0 = (boundsMin - rayOrigin) * invRaydir;
    float3 t1 = (boundsMax - rayOrigin) * invRaydir;
    float3 tmin = min(t0, t1);
    float3 tmax = max(t0, t1);

    float dstA = max(max(tmin.x, tmin.y), tmin.z);
    float dstB = min(tmax.x, min(tmax.y, tmax.z));

    float dstToBox = max(0, dstA);
    float dstInsideBox = max(0, dstB - dstToBox);
    return float2(dstToBox, dstInsideBox);
}

half4 WaterFragment(Varyings input) : SV_Target
{
    UNITY_SETUP_STEREO_EYE_INDEX_POST_VERTEX(input);
    float2 uv=input.texcoord;
    float rawDepth=SampleSceneDepth(uv);
    #if !UNITY_REVERSED_Z
        rawDepth=lerp(UNITY_NEAR_CLIP_VALUE,1,rawDepth);
    #endif
    float3 endPoint=ComputeWorldSpacePosition(uv,rawDepth,UNITY_MATRIX_I_VP);
    float3 ray=normalize(endPoint-_WorldSpaceCameraPos);
    float depth=distance(endPoint,_WorldSpaceCameraPos);
    float3 center=pos+float3(_WorldSpaceCameraPos.x,0,_WorldSpaceCameraPos.z);
    float2 hit=rayBoxDst(center-bounds*.5,center+bounds*.5,_WorldSpaceCameraPos,rcp(ray));
    float distToBox=hit.x;
    float distInBox=min(hit.y,depth-distToBox);
    if(distInBox<=0 || bounds.y<=0)return SAMPLE_TEXTURE2D_X(_BlitTexture,sampler_LinearClamp,uv);
    float3 rayPos=_WorldSpaceCameraPos+ray*distToBox;
    float cumulativeDensity=0;
    float cumulativeDensityNoNoise=0;
    float lighting=0;
    float distTravelled = 0;
    float stepSize = 0.5;
    int i = 0;
    UNITY_LOOP
        for (i = 0; i < 250 && distTravelled + distToBox < depth && distTravelled < distInBox; i++)
        {
            float shadowAtten = 1;
            float shadowAttenL = 1;
            float shadowAttenR = 1;
            float pointDensity;
            float distMultiplier = 1;

            float yPos = rayPos.y - pos.y;
            yPos += bounds.y / 2;
            yPos /= bounds.y;
            float surfaceDist = pow(saturate(yPos), 200);
            //surfaceDist = 0;
            yPos = 1 - yPos;
            yPos = pow(saturate(yPos), 50);

            float noiseValue = Cellular(rayPos.xz * 0.2, _Time.y * 2.5).x;
            pointDensity = clamp((density * (1 - noiseValue)) + (yPos + surfaceDist), 0, 1);
            cumulativeDensity += pointDensity * stepSize;
            cumulativeDensityNoNoise += 0.2 * stepSize;
            lighting += 0.05 * (1 - noiseValue);

            if (cumulativeDensity > 8)
            {
                break;
            }

            float jitter = 0.9;
            float randOffset = (random3D(rayPos) * (2 * (1 - jitter))) + (jitter);

            distTravelled += stepSize * randOffset;

            rayPos += ray * stepSize * randOffset;

            if (distTravelled > 70)
            {
                stepSize += 10 * distMultiplier;
                distMultiplier += 5;
            }
        }

    float totalDensity = exp(-cumulativeDensity);
    float totalDensityNoNoise = 1 - exp(-cumulativeDensityNoNoise);
    float totalLighting = pow(exp(-lighting), 0.5);

    float2 refraction = .0015 * (1-totalDensity) * sin(uv.yx*28+_Time.y);
    float3 background = SAMPLE_TEXTURE2D_X(_BlitTexture,sampler_LinearClamp,uv+refraction).rgb;
    float3 water=lerp(background*(totalLighting+.1),Albedo.rgb*(totalLighting+.8),
        (1-totalDensity*(1-density))*totalDensityNoNoise);
    return half4(water,1);
}
#endif
