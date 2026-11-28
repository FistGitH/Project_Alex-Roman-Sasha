Shader "Skybox/Coastal Day Night"
{
    Properties
    {
        _StartHour ("Time of Day (hours)", Range(0,24)) = 15
        [Toggle] _Animate ("Automatic Day and Night", Float) = 1
        _CycleMinutes ("Full Cycle (minutes)", Range(0.25,120)) = 48
        _CloudCover ("Cloud Cover", Range(0,1)) = 0.52
        _WeatherVariation ("Weather Variation", Range(0,1)) = 0.85
        _WeatherMinutes ("Weather Transition (minutes)", Range(0.25,15)) = 2
        _MoonAge ("Starting Moon Age (days after new moon)", Range(0,29.53)) = 10
        _Wind ("Cloud Speed", Range(0,3)) = 1
        _Azimuth ("Sky Rotation (degrees)", Range(0,360)) = 0
        _Exposure ("Exposure", Range(0.25,4)) = 1
        [NoScaleOffset] _CloudMap ("Cloud Density and Wisps", 2D) = "gray" {}
        [NoScaleOffset] _CumulusMap ("Distant Cumulus", 2D) = "black" {}
    }
    SubShader
    {
        Tags { "Queue"="Background" "RenderType"="Background" "PreviewType"="Skybox" }
        Cull Off ZWrite Off
        Pass
        {
            CGPROGRAM
            #pragma target 3.0
            #pragma vertex vert
            #pragma fragment frag
            #include "UnityCG.cginc"

            sampler2D _CloudMap;
            sampler2D _CumulusMap;
            float _StartHour, _Animate, _CycleMinutes, _CloudCover, _Wind, _Azimuth, _Exposure;
            float _WeatherVariation, _WeatherMinutes, _MoonAge;
            float4 _CoastalSkyClock, _CoastalSkyWeather;

            struct Varyings
            {
                float4 position : SV_POSITION;
                float3 direction : TEXCOORD0;
                UNITY_VERTEX_OUTPUT_STEREO
            };

            Varyings vert(appdata_base input)
            {
                Varyings output;
                UNITY_SETUP_INSTANCE_ID(input);
                UNITY_INITIALIZE_VERTEX_OUTPUT_STEREO(output);
                output.position = UnityObjectToClipPos(input.vertex);
                output.direction = input.vertex.xyz;
                return output;
            }

            float3 starSeed(float2 cell)
            {
                float3 p = frac(cell.xyx * float3(0.1031, 0.1030, 0.0973));
                p += dot(p, p.yxz + 33.33);
                return frac((p.xxy + p.yzz) * p.zyx);
            }

            float stars(float3 ray)
            {
                // Octahedral coordinates are continuous across the visible upper hemisphere.
                float2 grid = ray.xz / (abs(ray.x) + abs(ray.y) + abs(ray.z)) * 190.0;
                float3 seed = starSeed(floor(grid));
                float2 delta = frac(grid) - lerp(0.2, 0.8, seed.xy);
                float pixel = max(0.025, max(fwidth(grid.x), fwidth(grid.y)));
                float radius = lerp(0.055, 0.115, seed.z);
                float footprint = max(radius, pixel * 0.55);
                float disc = saturate(1.0 - dot(delta, delta) / (footprint * footprint));
                return step(0.90, seed.z) * disc * pow(radius / footprint, 2.0);
            }

            float4 frag(Varyings input) : SV_Target
            {
                float3 ray = normalize(input.direction);
                float turn = radians(_Azimuth);
                ray.xz = float2(ray.x * cos(turn) - ray.z * sin(turn),
                                ray.x * sin(turn) + ray.z * cos(turn));
                float elapsedDays = _Animate * _Time.y / (60.0 * max(_CycleMinutes, 0.25));
                float dayTurns = _CoastalSkyClock.w > 0.5 ? _CoastalSkyClock.x : frac(_StartHour / 24.0 + elapsedDays);
                float lunation = _CoastalSkyClock.w > 0.5 ? _CoastalSkyClock.y : frac((_MoonAge + elapsedDays) / 29.53059);
                float seconds = _CoastalSkyClock.w > 0.5 ? _CoastalSkyClock.z : _Time.y;
                float phase = UNITY_TWO_PI * (dayTurns - 0.25);
                float3 sun = float3(cos(phase), 0.90 * sin(phase), 0.43589 * sin(phase));
                float elongation = UNITY_TWO_PI * lunation;
                float orbit = phase - elongation;
                float latitude = 0.089 * sin(elongation + 0.82);
                float3 moon = cos(latitude) * float3(cos(orbit),0.90*sin(orbit),0.43589*sin(orbit))
                            + sin(latitude) * float3(0,-0.43589,0.90);
                float illuminated = saturate(0.5 - 0.5 * dot(sun,moon));
                float height = saturate(ray.y);
                float day = smoothstep(-0.12, 0.24, sun.y);
                float dusk = (1.0 - smoothstep(0.015, 0.285, abs(sun.y))) * smoothstep(-0.20, -0.035, sun.y);
                float night = 1.0 - smoothstep(-0.22, 0.02, sun.y);
                float towardSun = saturate(dot(ray, sun));
                float warmSide = 0.30 + 0.70 * pow(towardSun, 3.0);

                float blueHour = (1.0-smoothstep(0.025,0.16,abs(sun.y+0.12)));
                float dawn = smoothstep(-0.35,0.35,sun.x);
                float3 horizon = lerp(float3(0.011,0.019,0.039), float3(0.56,0.79,0.89), day);
                horizon = lerp(horizon,float3(0.115,0.17,0.31),blueHour*0.80);
                float3 sunset = lerp(float3(1.26,0.39,0.12),float3(1.08,0.46,0.36),dawn);
                float gold = smoothstep(-0.01,0.21,sun.y);
                sunset = lerp(sunset,float3(1.08,0.73,0.39),gold);
                horizon = lerp(horizon, lerp(float3(0.45,0.25,0.38), sunset, warmSide), dusk);
                float3 zenith = lerp(float3(0.0014,0.0038,0.013), float3(0.022,0.225,0.49), day);
                zenith = lerp(zenith, float3(0.061,0.092,0.237),0.64*dusk);
                zenith = lerp(zenith,float3(0.017,0.039,0.112),blueHour*0.76);
                float3 sky = lerp(horizon, zenith, pow(height, 0.52));
                float away = saturate(-dot(ray,sun));
                float belt = exp2(-85.0*abs(height-(0.07-0.53*sun.y)));
                sky += float3(0.23,0.054,0.092) * belt * dusk * away;
                sky += float3(0.32,0.102,0.064) * dusk * warmSide * exp(-abs(height - 0.10) * 9.0);
                float airMass = rsqrt(max(0.0,sun.y)*max(0.0,sun.y) + 0.0025);
                float3 sunColor = exp(-float3(0.065,0.135,0.255) * airMass);
                float solarVisibility = smoothstep(-0.009,0.009,sun.y);
                float sunDist = length(ray - sun);
                float sunEdge = max(0.0004, fwidth(sunDist));
                float sunDisc = 1.0 - smoothstep(0.00465 - sunEdge, 0.00465 + sunEdge, sunDist);
                sky += sunColor * solarVisibility * (9.0 * sunDisc + 0.45 * exp(-9.0 * sunDist) + 0.85 * exp(-48.0 * sunDist));

                float moonDist = length(ray - moon);
                float moonEdge = max(0.0005, fwidth(moonDist));
                float moonDisc = 1.0 - smoothstep(0.012 - moonEdge, 0.012 + moonEdge, moonDist);
                float3 moonRight = normalize(cross(float3(0,1,0), moon));
                float3 moonUp = cross(moon,moonRight);
                float2 discUV = float2(dot(ray,moonRight),dot(ray,moonUp)) / 0.012;
                float3 surface = discUV.x * moonRight + discUV.y * moonUp
                               - sqrt(saturate(1.0 - dot(discUV,discUV))) * moon;
                float incidence = dot(surface,sun);
                float terminator = smoothstep(-0.035,0.035,incidence);
                float relief = tex2D(_CloudMap, discUV * 0.23 + 0.43).r;
                float moonLight = terminator * (0.71 + 0.52 * relief) * (0.57 + 0.43 * saturate(incidence));
                float moonVisibility = smoothstep(0.0,0.05,moon.y);
                sky += moonVisibility * float3(0.74,0.83,1.0) * (moonDisc * (moonLight + 0.012 * night)
                    * lerp(0.47,1.0,night) + night * illuminated * 0.09 * exp(-22.0 * moonDist));
                float moonGlare = illuminated * moonVisibility * exp(-2.8 * moonDist);
                sky += night * (1.0 - moonDisc) * (1.0-0.67*moonGlare) * smoothstep(0.025,0.35,height)
                    * stars(ray) * float3(0.74,0.82,1.0);

                // Intersect a curved cloud layer so cloud scale stays finite at the horizon.
                float2 cloudUV = ray.xz * (0.42 / (height + sqrt(height * height + 0.036)));
                float2 drift = float2(0.00055,0.00019) * (seconds * _Wind);
                float weatherTime = seconds / max(15.0,60.0*_WeatherMinutes);
                float epoch = floor(weatherTime);
                float weather = lerp(starSeed(float2(epoch,11)).x,starSeed(float2(epoch+1,11)).x,
                                     smoothstep(0.0,1.0,frac(weatherTime))) * 2.0 - 1.0;
                weather = _CoastalSkyClock.w > 0.5 ? _CoastalSkyWeather.z : weather;
                float cover = saturate(_CloudCover + _WeatherVariation * weather * 0.43 * (4.0 * _CloudCover * (1.0 - _CloudCover)));
                float2 origin = _CoastalSkyWeather.xy;
                float2 uv = cloudUV + drift + origin;
                float2 layerUV = float2(cloudUV.y,-cloudUV.x)*0.71 - drift*0.67 + origin.yx + 0.41;
                float2 displacement = tex2D(_CloudMap,layerUV*0.61).rg - 0.5;
                uv += displacement * (0.06 * _WeatherVariation);
                float blend = (0.19 + 0.09*weather) * _WeatherVariation;
                float density = lerp(tex2D(_CloudMap,uv).r,tex2D(_CloudMap,layerUV).r,blend);
                float threshold = lerp(0.87,0.27,cover);
                float cloud = smoothstep(threshold - 0.06, threshold + 0.12, density);
                float2 towardsLight = sun.xz * 0.015;
                float upSun = lerp(tex2D(_CloudMap,uv+towardsLight).r,
                                   tex2D(_CloudMap,layerUV+float2(towardsLight.y,-towardsLight.x)*0.71).r,blend);
                float edgeLight = saturate(0.52 + (density - upSun) * 3.7 - (density - threshold) * 1.8);
                float3 shade = lerp(float3(0.006,0.010,0.025), float3(0.32,0.43,0.57), day);
                shade = lerp(shade, float3(0.21,0.105,0.205), dusk);
                float3 lit = lerp(float3(0.025,0.040,0.076), float3(1.05,1.03,0.97), day);
                float3 sunlitCloud = lerp(float3(1.34,0.55,0.23),float3(1.20,0.86,0.58),gold);
                lit = lerp(lit, lerp(float3(0.82,0.36,0.40),sunlitCloud,warmSide), dusk);
                float3 cloudColor = lerp(shade, lit, edgeLight);
                float silver = (1.0 - cloud) * pow(towardSun, 12.0) * solarVisibility;
                cloudColor += sunColor * silver * 1.8;
                float haze = smoothstep(0.0,0.13,height);
                cloudColor = lerp(horizon, cloudColor, 0.42 + 0.58 * haze);
                float wisps = tex2D(_CloudMap, cloudUV * float2(0.63,1.3) - drift * 0.34 + origin.yx).g;
                float cirrus = smoothstep(0.48,0.83,wisps) * smoothstep(0.25,0.69,displacement.x+0.5);
                sky = lerp(sky, lit, 0.17 * cirrus * haze * cover);
                // Normal and opacity panorama of the far cloud bank. Light it in the local horizon frame.
                float longitude = atan2(ray.z,ray.x) / UNITY_TWO_PI;
                float bankV = (ray.y + 0.018) / lerp(0.21,0.43,cover);
                float2 bankUV = float2(longitude + origin.x + seconds*_Wind*0.000035,saturate(bankV));
                // Explicit gradients avoid a false low mip at the longitude seam.
                float2 du = ddx(bankUV), dv = ddy(bankUV);
                du.x -= round(du.x);
                dv.x -= round(dv.x);
                float4 bank = tex2Dgrad(_CumulusMap,bankUV,du,dv);
                float bankAlpha = bank.a * smoothstep(0.0,0.46,cover) * smoothstep(0.0,0.09,bankV)
                                * (1.0-smoothstep(0.94,1.0,bankV));
                float3 illuminant = lerp(sun,moon,night);
                float2 tangent = float2(-ray.z,ray.x) / max(length(ray.xz),0.001);
                float2 n = bank.rg * 2.0 - 1.0;
                float front = sqrt(saturate(1.0-dot(n,n)));
                float direct = dot(n,float2(dot(tangent,illuminant.xz),illuminant.y)) - front*dot(ray,illuminant);
                float bankLight = saturate(0.30 + 0.54*direct + 0.42*bank.b);
                float rim = (1.0-bank.a*0.88)*pow(towardSun,7.0)*solarVisibility;
                float3 bankColor = lerp(shade*0.67,lit,bankLight) + sunColor*rim*1.5;
                bankColor += night * illuminated * moonVisibility * bankLight * float3(0.014,0.021,0.039);
                bankColor = lerp(horizon,bankColor,0.51+0.42*smoothstep(0.0,0.18,height));
                sky = lerp(sky,bankColor,bankAlpha);
                sky = lerp(sky, cloudColor, cloud * smoothstep(-0.004,0.041,ray.y) * smoothstep(0.0,0.10,cover));
                sky = lerp(sky, horizon * 0.72, smoothstep(0.0,0.23,-ray.y));
                sky *= _Exposure;
                #ifdef UNITY_COLORSPACE_GAMMA
                    sky = LinearToGammaSpace(sky);
                #endif
                return float4(sky,1);
            }
            ENDCG
        }
    }
}
