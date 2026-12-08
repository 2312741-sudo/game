Shader "TramChanh/RealisticPuddle"
{
    Properties
    {
        _WetDarken ("Damp Brick Darken", Range(0.0, 0.85)) = 0.34
        _WaterDarken ("Water Depth Darken", Range(0.0, 0.92)) = 0.48
        _WaterTint ("Water Absorption Tint", Color) = (0.04, 0.06, 0.09, 1)
        _Roughness ("Water Mirror Roughness", Range(0.02, 0.35)) = 0.055
        _GlowRoughness ("Soft Sheen Roughness", Range(0.08, 0.5)) = 0.18
        _RippleScale ("Ripple Frequency", Range(0.5, 12.0)) = 3.8
        _RippleSpeed ("Ripple Speed", Range(0.0, 3.0)) = 0.85
        _RippleStrength ("Ripple Normal Strength", Range(0.0, 0.08)) = 0.015
        _ReflectionBoost ("Sky Reflection Strength", Range(0.0, 2.0)) = 0.85
        _SpecularBoost ("Lamp Reflection Strength", Range(0.0, 3.0)) = 1.25
        _NoiseScale ("Edge Noise Scale", Range(0.2, 4.0)) = 1.15
        _EdgeWarp ("Edge Warp Amount", Range(0.0, 0.45)) = 0.24
    }

    SubShader
    {
        Tags
        {
            "RenderPipeline" = "UniversalPipeline"
            "Queue" = "Transparent"
            "RenderType" = "Transparent"
            "IgnoreProjector" = "True"
        }

        Pass
        {
            Name "ForwardLit"
            Tags { "LightMode" = "UniversalForward" }

            Blend One OneMinusSrcAlpha
            ZWrite Off
            Cull Back
            Offset -2, -2

            HLSLPROGRAM
            #pragma vertex vert
            #pragma fragment frag

            #pragma multi_compile _ _MAIN_LIGHT_SHADOWS _MAIN_LIGHT_SHADOWS_CASCADE
            #pragma multi_compile _ _ADDITIONAL_LIGHTS_VERTEX _ADDITIONAL_LIGHTS
            #pragma multi_compile _ _ADDITIONAL_LIGHT_SHADOWS
            #pragma multi_compile _ _CLUSTER_LIGHT_LOOP
            #pragma multi_compile_fog

            #include "Packages/com.unity.render-pipelines.universal/ShaderLibrary/Core.hlsl"
            #include "Packages/com.unity.render-pipelines.universal/ShaderLibrary/Lighting.hlsl"

            CBUFFER_START(UnityPerMaterial)
                half _WetDarken;
                half _WaterDarken;
                half4 _WaterTint;
                half _Roughness;
                half _GlowRoughness;
                float _RippleScale;
                float _RippleSpeed;
                float _RippleStrength;
                half _ReflectionBoost;
                half _SpecularBoost;
                float _NoiseScale;
                float _EdgeWarp;
            CBUFFER_END

            struct Attributes
            {
                float4 positionOS : POSITION;
                float3 normalOS : NORMAL;
                float2 uv : TEXCOORD0;
                UNITY_VERTEX_INPUT_INSTANCE_ID
            };

            struct Varyings
            {
                float4 positionHCS : SV_POSITION;
                float3 positionWS : TEXCOORD0;
                float3 normalWS : TEXCOORD1;
                float2 uv : TEXCOORD2;
                float fogFactor : TEXCOORD3;
                UNITY_VERTEX_INPUT_INSTANCE_ID
            };

            float Hash21(float2 p)
            {
                p = frac(p * float2(123.34, 456.21));
                p += dot(p, p + 45.32);
                return frac(p.x * p.y);
            }

            float ValueNoise(float2 p)
            {
                float2 i = floor(p);
                float2 f = frac(p);
                f = f * f * (3.0 - 2.0 * f);
                float a = Hash21(i);
                float b = Hash21(i + float2(1.0, 0.0));
                float c = Hash21(i + float2(0.0, 1.0));
                float d = Hash21(i + float2(1.0, 1.0));
                return lerp(lerp(a, b, f.x), lerp(c, d, f.x), f.y);
            }

            float Fbm2(float2 p)
            {
                float v = 0.0;
                v += 0.65 * ValueNoise(p);
                v += 0.35 * ValueNoise(p * 2.13 + float2(11.7, 5.3));
                return v;
            }

            // Smooth dual-lobe GGX microfacet specular (no harsh pixel sparkle)
            half PuddleGGX(float3 N, float3 V, float3 L, float roughness)
            {
                float3 H = normalize(V + L);
                float NdotH = saturate(dot(N, H));
                float NdotL = saturate(dot(N, L));
                float NdotV = max(saturate(dot(N, V)), 0.001);
                float a = max(roughness * roughness, 0.0004);
                float a2 = a * a;
                float d = (NdotH * NdotH) * (a2 - 1.0) + 1.0;
                float D = a2 / (3.14159265 * d * d + 1e-6);
                float k = (roughness + 1.0);
                k = (k * k) * 0.125;
                float G = (NdotL / (NdotL * (1.0 - k) + k)) * (NdotV / (NdotV * (1.0 - k) + k));
                return (half)(D * G * NdotL / (4.0 * NdotV + 0.05));
            }

            half3 SampleNightReflection(float3 R)
            {
                half4 encodedCube = SAMPLE_TEXTURECUBE(unity_SpecCube0, samplerunity_SpecCube0, R);
                half3 probeColor = DecodeHDREnvironment(encodedCube, unity_SpecCube0_HDR);

                // Subtle night-sky zenith + warm urban horizon gradient so reflection always reads naturally
                float up = saturate(R.y);
                half3 horizonColor = half3(0.08, 0.09, 0.14);
                half3 zenithColor = half3(0.02, 0.035, 0.08);
                half3 proceduralSky = lerp(horizonColor, zenithColor, pow(up, 0.55));
                return lerp(proceduralSky, max(probeColor, proceduralSky * 0.5), 0.72h);
            }

            Varyings vert(Attributes IN)
            {
                Varyings OUT = (Varyings)0;
                UNITY_SETUP_INSTANCE_ID(IN);
                UNITY_TRANSFER_INSTANCE_ID(IN, OUT);

                VertexPositionInputs posInputs = GetVertexPositionInputs(IN.positionOS.xyz);
                VertexNormalInputs normInputs = GetVertexNormalInputs(IN.normalOS);

                OUT.positionHCS = posInputs.positionCS;
                OUT.positionWS = posInputs.positionWS;
                OUT.normalWS = normInputs.normalWS;
                OUT.uv = IN.uv;
                OUT.fogFactor = ComputeFogFactor(posInputs.positionCS.z);
                return OUT;
            }

            half4 frag(Varyings IN) : SV_Target
            {
                UNITY_SETUP_INSTANCE_ID(IN);

                float2 centered = IN.uv * 2.0 - 1.0;
                // Mild non-circular stretch break-up plus multi-octave world-space organic edge warp
                float radial = length(centered * float2(1.0, 1.05));
                float n = Fbm2(IN.positionWS.xz * _NoiseScale);
                float detail = ValueNoise(IN.positionWS.xz * (_NoiseScale * 3.1) + 4.2);
                float warp = (n - 0.5) * (2.0 * _EdgeWarp) + (detail - 0.5) * (_EdgeWarp * 0.45);
                float dist = radial + warp;

                // Soft soaked brick rim -> smooth meniscus into clear standing water
                half dampMask = (half)smoothstep(0.98, 0.70, dist);
                half waterMask = (half)smoothstep(0.75, 0.62, dist);
                if (dampMask <= 0.002h)
                {
                    discard;
                }

                // Gentle low-frequency breeze ripples (slow traveling sine layers to avoid pixel shimmer)
                float2 p = IN.positionWS.xz * _RippleScale;
                float t = _Time.y * _RippleSpeed;
                float ph1 = dot(p, float2(0.85, 0.52)) + t;
                float ph2 = dot(p, float2(-0.42, 0.91)) * 1.45 - t * 1.25;
                float ph3 = dot(p, float2(0.25, -0.96)) * 2.05 + t * 0.75;

                float dHx = (cos(ph1) * 0.85 * 0.5 + cos(ph2) * (-0.42) * 0.35 + cos(ph3) * 0.25 * 0.15);
                float dHz = (cos(ph1) * 0.52 * 0.5 + cos(ph2) * 0.91 * 0.35 + cos(ph3) * (-0.96) * 0.15);

                float rippleAmp = _RippleStrength * (0.35 + 0.65 * waterMask);
                float3 N = normalize(float3(-dHx * rippleAmp, 1.0, -dHz * rippleAmp));
                float3 V = normalize(GetWorldSpaceViewDir(IN.positionWS));
                float NdotV = saturate(dot(N, V));

                // Schlick Fresnel for clear water (F0 ~ 0.04 at normal incidence, rising smoothly near horizon)
                half fresnel = (half)(0.04 + 0.92 * pow(1.0 - NdotV, 4.2));
                half3 R = reflect(-V, N);
                if (R.y < 0.01) R.y = 0.01;

                // Sky reflection
                half3 reflection = SampleNightReflection(R) * _ReflectionBoost;

                // Real URP Directional + Point light specular reflections on the water surface
                Light mainLight = GetMainLight();
                half mainCore = PuddleGGX(N, V, mainLight.direction, _Roughness);
                half mainSheen = PuddleGGX(N, V, mainLight.direction, _GlowRoughness) * 0.12h;
                half3 specTotal = mainLight.color * (mainCore * 0.35h + mainSheen);

                #if defined(_ADDITIONAL_LIGHTS)
                    InputData inputData = (InputData)0;
                    inputData.positionWS = IN.positionWS;
                    inputData.normalWS = N;
                    inputData.viewDirectionWS = V;
                    inputData.normalizedScreenSpaceUV = GetNormalizedScreenSpaceUV(IN.positionHCS);

                    uint pixelLightCount = GetAdditionalLightsCount();
                    LIGHT_LOOP_BEGIN(pixelLightCount)
                        Light addLight = GetAdditionalLight(lightIndex, IN.positionWS, half4(1, 1, 1, 1));
                        float atten = addLight.distanceAttenuation * addLight.shadowAttenuation;
                        half core = PuddleGGX(N, V, addLight.direction, _Roughness);
                        half halo = PuddleGGX(N, V, addLight.direction, _GlowRoughness) * 0.14h;
                        half3 contrib = addLight.color * ((core * 0.45h + halo) * atten);
                        specTotal += min(contrib, half3(2.2, 2.2, 2.2));
                    LIGHT_LOOP_END
                #endif

                specTotal *= _SpecularBoost;

                // Depth darkening: outer damp rim simply darkens bricks; inner water darkens + reflects sky & lamps
                half dampAlpha = dampMask * _WetDarken;
                half waterAlpha = waterMask * max(_WaterDarken, fresnel * 0.85h);
                half outAlpha = saturate(max(dampAlpha, waterAlpha));

                half3 outColor = (reflection * fresnel + specTotal) * waterMask + (_WaterTint.rgb * waterAlpha * 0.35h);
                outColor = MixFog(outColor, IN.fogFactor);

                return half4(outColor, outAlpha);
            }
            ENDHLSL
        }
    }
}
