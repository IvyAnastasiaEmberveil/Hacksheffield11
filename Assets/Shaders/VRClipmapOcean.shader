Shader "Custom/VRClipmapOcean"
{
    Properties
    {
        [Header(Water Colors)]
        _DeepColor ("Deep Water Color", Color) = (0.01, 0.14, 0.24, 1.0)
        _ShallowColor ("Crest / Scatter Color", Color) = (0.05, 0.36, 0.44, 1.0)
        _FresnelPower ("Fresnel Power", Range(1.0, 8.0)) = 4.5

        [Header(Gerstner Waves (XY Dir Z Steepness W Wavelength))]
        _WaveSpeed ("Global Wave Speed", Float) = 1.0
        _WaveA ("Wave A (DirX, DirZ, Steepness, Wavelength)", Vector) = (1.0, 0.25, 0.22, 28.0)
        _WaveB ("Wave B (DirX, DirZ, Steepness, Wavelength)", Vector) = (0.7, 0.7, 0.18, 16.0)
        _WaveC ("Wave C (DirX, DirZ, Steepness, Wavelength)", Vector) = (-0.4, 0.85, 0.14, 9.5)
        _WaveD ("Wave D (DirX, DirZ, Steepness, Wavelength)", Vector) = (0.85, -0.45, 0.10, 4.8)

        [Header(Surface Ripples and Specular)]
        [NoScaleOffset] _BumpMap ("Ripple Normal Map", 2D) = "bump" {}
        _BumpScale ("Ripple Normal Strength", Range(0.0, 2.0)) = 0.65
        _RippleTiling ("Ripple World Tiling", Float) = 0.12
        _RippleSpeed ("Ripple Pan Speed", Vector) = (0.03, 0.02, -0.025, 0.035)
        _Smoothness ("Surface Smoothness", Range(0.1, 0.99)) = 0.92
        _SpecularIntensity ("Sun Glint Intensity", Range(0.0, 4.0)) = 1.4

        [Header(Crest Foam)]
        [NoScaleOffset] _FoamMap ("Foam Noise Texture", 2D) = "white" {}
        _FoamColor ("Foam Color", Color) = (0.92, 0.96, 0.98, 1.0)
        _FoamScale ("Foam World Tiling", Float) = 0.18
        _FoamThreshold ("Crest Foam Threshold", Range(0.0, 1.0)) = 0.32
    }

    SubShader
    {
        Tags
        {
            "RenderPipeline" = "UniversalPipeline"
            "RenderType" = "Opaque"
            "Queue" = "Geometry"
        }

        Pass
        {
            Name "ForwardLit"
            Tags { "LightMode" = "UniversalForward" }

            Cull Back
            ZWrite On

            HLSLPROGRAM
            #pragma vertex Vert
            #pragma fragment Frag
            #pragma multi_compile_fog
            #pragma multi_compile_instancing

            #include "Packages/com.unity.render-pipelines.universal/ShaderLibrary/Core.hlsl"
            #include "Packages/com.unity.render-pipelines.universal/ShaderLibrary/Lighting.hlsl"

            TEXTURE2D(_BumpMap);
            SAMPLER(sampler_BumpMap);
            TEXTURE2D(_FoamMap);
            SAMPLER(sampler_FoamMap);

            CBUFFER_START(UnityPerMaterial)
                half4 _DeepColor;
                half4 _ShallowColor;
                half _FresnelPower;

                float _WaveSpeed;
                float4 _WaveA;
                float4 _WaveB;
                float4 _WaveC;
                float4 _WaveD;

                half _BumpScale;
                float _RippleTiling;
                float4 _RippleSpeed;
                half _Smoothness;
                half _SpecularIntensity;

                half4 _FoamColor;
                float _FoamScale;
                half _FoamThreshold;
            CBUFFER_END

            // Updated globally by ClipmapOceanController.cs
            float2 _OceanCameraXZ;
            float _SnapStep;
            float _WaterLevel;

            struct Attributes
            {
                float4 positionOS : POSITION;
                float2 uv         : TEXCOORD0;
                UNITY_VERTEX_INPUT_INSTANCE_ID
            };

            struct Varyings
            {
                float4 positionCS : SV_POSITION;
                float3 positionWS : TEXCOORD0;
                float3 normalWS   : TEXCOORD1;
                float4 worldUV    : TEXCOORD2; // xy = undisplaced world XZ, z = crestFactor, w = fogFactor
                UNITY_VERTEX_OUTPUT_STEREO
            };

            float3 GerstnerWave(float4 wave, float2 posXZ, inout float3 tangent, inout float3 binormal, inout float crest)
            {
                float steepness = wave.z;
                float wavelength = max(wave.w, 0.01);
                float k = TWO_PI / wavelength;
                float c = sqrt(9.8 / k);
                float2 d = normalize(wave.xy);
                float f = k * (dot(d, posXZ) - c * _Time.y * _WaveSpeed);
                float a = steepness / k;

                float sinF = sin(f);
                float cosF = cos(f);

                tangent += float3(
                    -d.x * d.x * (steepness * sinF),
                     d.x * (steepness * cosF),
                    -d.x * d.y * (steepness * sinF)
                );

                binormal += float3(
                    -d.x * d.y * (steepness * sinF),
                     d.y * (steepness * cosF),
                    -d.y * d.y * (steepness * sinF)
                );

                crest += steepness * sinF;

                return float3(
                    d.x * (a * cosF),
                    a * sinF,
                    d.y * (a * cosF)
                );
            }

            Varyings Vert(Attributes input)
            {
                Varyings output;
                UNITY_SETUP_INSTANCE_ID(input);
                UNITY_INITIALIZE_VERTEX_OUTPUT_STEREO(output);

                // Snap origin to coarsest ring step so every ring aligns cleanly without vertex swimming
                float snap = max(_SnapStep, 0.01);
                float2 snappedCenter = floor(_OceanCameraXZ / snap) * snap;

                float3 baseWorldPos = float3(
                    input.positionOS.x + snappedCenter.x,
                    _WaterLevel,
                    input.positionOS.z + snappedCenter.y
                );

                float3 tangent = float3(1.0, 0.0, 0.0);
                float3 binormal = float3(0.0, 0.0, 1.0);
                float crest = 0.0;

                float3 offset = 0.0;
                offset += GerstnerWave(_WaveA, baseWorldPos.xz, tangent, binormal, crest);
                offset += GerstnerWave(_WaveB, baseWorldPos.xz, tangent, binormal, crest);
                offset += GerstnerWave(_WaveC, baseWorldPos.xz, tangent, binormal, crest);
                offset += GerstnerWave(_WaveD, baseWorldPos.xz, tangent, binormal, crest);

                float3 displacedWS = baseWorldPos + offset;
                float3 normalWS = normalize(cross(binormal, tangent));

                output.positionWS = displacedWS;
                output.positionCS = TransformWorldToHClip(displacedWS);
                output.normalWS = normalWS;
                output.worldUV = float4(
                    baseWorldPos.xz,
                    saturate(crest),
                    ComputeFogFactor(output.positionCS.z)
                );

                return output;
            }

            half4 Frag(Varyings input) : SV_Target
            {
                UNITY_SETUP_STEREO_EYE_INDEX_POST_VERTEX(input);

                // 1. Dual-scrolling capillary normal maps
                float2 uv1 = input.worldUV.xy * _RippleTiling + _Time.y * _RippleSpeed.xy;
                float2 uv2 = input.worldUV.xy * (_RippleTiling * 2.15) + _Time.y * _RippleSpeed.zw;

                half3 n1 = UnpackNormalScale(SAMPLE_TEXTURE2D(_BumpMap, sampler_BumpMap, uv1), _BumpScale);
                half3 n2 = UnpackNormalScale(SAMPLE_TEXTURE2D(_BumpMap, sampler_BumpMap, uv2), _BumpScale * 0.8);
                half3 rippleTS = normalize(half3(n1.xy + n2.xy, n1.z * n2.z));

                // Perturb analytical wave normal without extra tangent/binormal interpolators
                float3 N = normalize(float3(
                    input.normalWS.x + rippleTS.x,
                    input.normalWS.y,
                    input.normalWS.z + rippleTS.y
                ));

                // 2. View vector, Fresnel, and Reflection Probe lookup
                float3 V = GetWorldSpaceNormalizeViewDir(input.positionWS);
                half NdotV = saturate(dot(N, V));
                half fresnel = pow(1.0 - NdotV, _FresnelPower);

                float3 reflectDir = reflect(-V, N);
                half3 envReflection = GlossyEnvironmentReflection(reflectDir, 1.0 - _Smoothness, 1.0);

                // 3. Base water color + subsurface crest scatter
                half3 baseWater = lerp(_DeepColor.rgb, _ShallowColor.rgb, input.worldUV.z * 0.65);
                half3 surfaceColor = lerp(baseWater, envReflection, fresnel);

                // 4. Crisp sun specular glints
                Light mainLight = GetMainLight();
                float3 H = normalize(mainLight.direction + V);
                half NdotH = saturate(dot(N, H));
                float specPower = exp2(10.0 * _Smoothness + 1.0);
                half3 specular = mainLight.color * pow(NdotH, specPower) * _SpecularIntensity;

                half3 litWater = surfaceColor + specular;

                // 5. Crest foam mask
                float2 foamUV = input.worldUV.xy * _FoamScale + _Time.y * float2(0.02, 0.015);
                half foamNoise = SAMPLE_TEXTURE2D(_FoamMap, sampler_FoamMap, foamUV).r;
                half foamMask = smoothstep(_FoamThreshold, _FoamThreshold + 0.25, input.worldUV.z * (0.5 + foamNoise));

                half3 finalColor = lerp(litWater, _FoamColor.rgb, foamMask);
                finalColor = MixFog(finalColor, input.worldUV.w);

                return half4(finalColor, 1.0);
            }
            ENDHLSL
        }
    }
}