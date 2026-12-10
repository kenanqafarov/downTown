Shader "UltraRealism/URP_WetCrackedAsphalt"
{
    Properties
    {
        _BaseColor ("Asphalt Base", Color) = (0.065, 0.072, 0.082, 1)
        _WetDarken ("Wet Darken", Range(0.2, 1.0)) = 0.54
        _PuddleThreshold ("Puddle Coverage", Range(0.2, 0.85)) = 0.50
        _CrackStrength ("Crack Strength", Range(0.0, 2.0)) = 1.20
        _NeonStreakColor ("Neon Reflection Tint", Color) = (1.0, 0.18, 0.34, 1)
        _NeonPos ("Neon World Pos", Vector) = (-4.45, 4.55, -1.65, 1)
    }

    SubShader
    {
        Tags { "RenderType"="Opaque" "RenderPipeline"="UniversalPipeline" "Queue"="Geometry" }

        Pass
        {
            Name "ForwardLit"
            Tags { "LightMode"="UniversalForward" }

            HLSLPROGRAM
            #pragma vertex vert
            #pragma fragment frag
            #pragma multi_compile_fog
            #include "Packages/com.unity.render-pipelines.universal/ShaderLibrary/Core.hlsl"
            #include "Packages/com.unity.render-pipelines.universal/ShaderLibrary/Lighting.hlsl"

            struct Attributes
            {
                float4 positionOS : POSITION;
                float3 normalOS   : NORMAL;
            };

            struct Varyings
            {
                float4 positionHCS : SV_POSITION;
                float3 worldPos    : TEXCOORD0;
                float3 worldNormal : TEXCOORD1;
                float  fogFactor   : TEXCOORD2;
            };

            CBUFFER_START(UnityPerMaterial)
                half4 _BaseColor;
                half _WetDarken;
                half _PuddleThreshold;
                half _CrackStrength;
                half4 _NeonStreakColor;
                float4 _NeonPos;
            CBUFFER_END

            // Driven globally by WeatherManager & SnowDeformationTracker
            float _GlobalWetness;
            float _GlobalRainIntensity;
            float _GlobalSnowAmount;
            TEXTURE2D(_SnowDeformTex);
            SAMPLER(sampler_SnowDeformTex);
            float4 _SnowDeformBounds; // xy = center xz, z = size

            float hash21(float2 p)
            {
                p = frac(p * float2(127.1, 311.7));
                p += dot(p, p + 34.5);
                return frac(p.x * p.y);
            }

            float noise2(float2 p)
            {
                float2 i = floor(p);
                float2 f = frac(p);
                f = f * f * (3.0 - 2.0 * f);
                return lerp(
                    lerp(hash21(i), hash21(i + float2(1, 0)), f.x),
                    lerp(hash21(i + float2(0, 1)), hash21(i + float2(1, 1)), f.x),
                    f.y
                );
            }

            float crackPattern(float2 p)
            {
                float2 i = floor(p);
                float2 f = frac(p);
                float minD1 = 8.0, minD2 = 8.0;
                for (int y = -1; y <= 1; y++)
                {
                    for (int x = -1; x <= 1; x++)
                    {
                        float2 g = float2(x, y);
                        float2 o = float2(hash21(i + g), hash21(i + g + 17.3));
                        float2 r = g + o - f;
                        float d = dot(r, r);
                        if (d < minD1) { minD2 = minD1; minD1 = d; }
                        else if (d < minD2) { minD2 = d; }
                    }
                }
                float edge = sqrt(minD2) - sqrt(minD1);
                return 1.0 - smoothstep(0.02, 0.11, edge);
            }

            float2 rainRipples(float2 wp, float t)
            {
                float2 grad = float2(0, 0);
                float2 cell = floor(wp * 2.2);
                float2 local = frac(wp * 2.2) - 0.5;
                float rnd = hash21(cell);
                float phase = frac(t * 1.4 + rnd);
                float dist = length(local);
                float ring = sin((dist - phase * 0.45) * 48.0) * exp(-dist * 7.0) * (1.0 - phase);
                grad += normalize(local + 1e-4) * ring * 0.14;
                return grad;
            }

            Varyings vert(Attributes IN)
            {
                Varyings OUT;
                VertexPositionInputs vpi = GetVertexPositionInputs(IN.positionOS.xyz);
                OUT.positionHCS = vpi.positionCS;
                OUT.worldPos = vpi.positionWS;
                OUT.worldNormal = TransformObjectToWorldNormal(IN.normalOS);
                OUT.fogFactor = ComputeFogFactor(vpi.positionCS.z);
                return OUT;
            }

            half4 frag(Varyings IN) : SV_Target
            {
                float2 wp = IN.worldPos.xz;
                float wetness = saturate(_GlobalWetness + 0.65); // default wet reference look
                float puddleThresh = lerp(0.68, _PuddleThreshold - 0.08, wetness);

                float puddleNoise = noise2(wp * 0.28 + 3.1) * 0.65 + noise2(wp * 0.85) * 0.35;
                float puddle = smoothstep(puddleThresh - 0.06, puddleThresh + 0.08, puddleNoise);

                float cracks = crackPattern(wp * 1.45) * _CrackStrength * (1.0 - puddle * 0.85);
                float grit = noise2(wp * 14.0);

                half3 albedo = _BaseColor.rgb * lerp(0.85, 1.15, grit);
                albedo = lerp(albedo, albedo * 0.42, saturate(cracks));
                albedo *= lerp(1.0, _WetDarken, max(puddle, wetness * 0.65));

                float2 ripple = _GlobalRainIntensity > 0.02 ? rainRipples(wp, _Time.y) * _GlobalRainIntensity * puddle : float2(0, 0);
                float3 viewDir = normalize(GetWorldSpaceViewDir(IN.worldPos));
                float3 nrm = normalize(IN.worldNormal + float3(cracks * 0.15 + ripple.x, 0, cracks * 0.15 + ripple.y) * (1.0 - puddle * 0.5));
                float fresnel = pow(1.0 - saturate(dot(nrm, viewDir)), 4.0);

                // Snow accumulation & deformation tracks
                float snowMask = saturate(_GlobalSnowAmount * (0.85 + 0.3 * noise2(wp * 0.6) - puddle * 0.55));
                if (_SnowDeformBounds.z > 0.1)
                {
                    float2 dUv = (wp - _SnowDeformBounds.xy) / _SnowDeformBounds.z + 0.5;
                    if (dUv.x > 0.0 && dUv.x < 1.0 && dUv.y > 0.0 && dUv.y < 1.0)
                    {
                        float deform = SAMPLE_TEXTURE2D(_SnowDeformTex, sampler_SnowDeformTex, dUv).r;
                        snowMask *= saturate(1.0 - deform * 0.75);
                    }
                }
                float sparkle = pow(hash21(floor(wp * 38.0) + floor(viewDir.xz * 6.0)), 18.0) * snowMask;
                half3 snowCol = half3(0.88, 0.92, 0.97) + sparkle * 0.85;
                albedo = lerp(albedo, snowCol, snowMask);

                float3 reflVec = reflect(-viewDir, nrm);
                float smooth = lerp(lerp(0.55, 0.96, puddle), 0.35, snowMask);
                half3 envRefl = GlossyEnvironmentReflection(reflVec, 1.0 - smooth, 1.0);

                float2 toNeon = _NeonPos.xz - wp;
                float neonDist = length(toNeon);
                float2 reflDirXZ = normalize(reflVec.xz + 1e-4);
                float2 neonDirXZ = normalize(toNeon + 1e-4);
                float align = pow(saturate(dot(reflDirXZ, neonDirXZ)), 8.0);
                half3 neonStreak = _NeonStreakColor.rgb * align * (1.0 / (1.0 + neonDist * 0.08)) * lerp(0.25, 2.3, puddle) * (1.0 - snowMask * 0.7);

                Light mainLight = GetMainLight();
                half ndl = saturate(dot(nrm, mainLight.direction));
                half3 lit = albedo * (mainLight.color * ndl * 0.55 + half3(0.11, 0.16, 0.21));
                lit += envRefl * lerp(0.18, 0.85, puddle) * (0.25 + 0.75 * fresnel) * (1.0 - snowMask * 0.8);
                lit += neonStreak;

                lit = MixFog(lit, IN.fogFactor);
                return half4(lit, 1.0);
            }
            ENDHLSL
        }
    }
}
