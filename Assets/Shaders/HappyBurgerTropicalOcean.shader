Shader "HappyBurger/TropicalOceanURP"
{
    Properties
    {
        _ShallowColor ("Shallow Turquoise", Color) = (0.23, 0.88, 0.92, 1)
        _MidColor ("Mid Reef Teal", Color) = (0.08, 0.71, 0.85, 1)
        _DeepColor ("Deep Ocean Blue", Color) = (0.04, 0.41, 0.59, 1)
        _FoamColor ("Wave Foam Color", Color) = (0.96, 0.99, 1.0, 1)
        _CausticsColor ("Caustics Tint", Color) = (0.72, 1.0, 1.0, 1)

        _ShoreZ ("Base Shore Z", Float) = 17.4
        _DepthFade ("Depth Fade Distance", Float) = 24.0
        _WaveAmplitude ("Wave Height", Float) = 0.11
        _WaveSpeed ("Wave Speed", Float) = 1.35
        _ShoreSurgeAmp ("Shore Surge Amplitude", Float) = 0.70
        _ShoreSurgeSpeed ("Shore Surge Speed", Float) = 1.20
        _Smoothness ("Sun Glint Smoothness", Range(0.1, 1.0)) = 0.86
        _Opacity ("Water Opacity", Range(0.3, 1.0)) = 0.92

        _Islet1 ("Islet 1 (X, Z, Radius)", Vector) = (-16.0, 28.5, 4.6, 0)
        _Islet2 ("Islet 2 (X, Z, Radius)", Vector) = (36.0, 30.0, 4.6, 0)
    }

    SubShader
    {
        Tags
        {
            "RenderType" = "Transparent"
            "Queue" = "Transparent"
            "RenderPipeline" = "UniversalPipeline"
            "IgnoreProjector" = "True"
        }

        Pass
        {
            Name "UniversalForward"
            Tags { "LightMode" = "UniversalForward" }

            Blend SrcAlpha OneMinusSrcAlpha
            ZWrite Off
            Cull Back

            HLSLPROGRAM
            #pragma vertex vert
            #pragma fragment frag

            #include "Packages/com.unity.render-pipelines.universal/ShaderLibrary/Core.hlsl"
            #include "Packages/com.unity.render-pipelines.universal/ShaderLibrary/Lighting.hlsl"

            struct Attributes
            {
                float4 positionOS : POSITION;
                float3 normalOS   : NORMAL;
                float2 uv         : TEXCOORD0;
            };

            struct Varyings
            {
                float4 positionCS : SV_POSITION;
                float3 positionWS : TEXCOORD0;
                float3 normalWS   : TEXCOORD1;
            };

            CBUFFER_START(UnityPerMaterial)
                half4 _ShallowColor;
                half4 _MidColor;
                half4 _DeepColor;
                half4 _FoamColor;
                half4 _CausticsColor;
                float _ShoreZ;
                float _DepthFade;
                float _WaveAmplitude;
                float _WaveSpeed;
                float _ShoreSurgeAmp;
                float _ShoreSurgeSpeed;
                float _Smoothness;
                float _Opacity;
                float4 _Islet1;
                float4 _Islet2;
            CBUFFER_END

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

            float ShoreCurve(float x)
            {
                return sin(x * 0.085) * 0.55 + cos(x * 0.21) * 0.25;
            }

            Varyings vert(Attributes input)
            {
                Varyings output;
                float3 posWS = TransformObjectToWorld(input.positionOS.xyz);

                float curve = ShoreCurve(posWS.x);
                float shoreDist = posWS.z - (_ShoreZ + curve);
                float fade = saturate(shoreDist * 0.32);

                float t = _Time.y * _WaveSpeed;
                float p1 = posWS.z * 0.62 - t * 1.35 + posWS.x * 0.16;
                float p2 = posWS.x * 0.38 + t * 1.05 - posWS.z * 0.22;
                float p3 = (posWS.x - posWS.z) * 0.30 + t * 0.85;

                float h = (sin(p1) * 0.55 + cos(p2) * 0.30 + sin(p3) * 0.15) * _WaveAmplitude * fade;

                // Analytical wave derivatives for smooth dynamic sun specular
                float dHdX = (cos(p1) * 0.16 * 0.55 - sin(p2) * 0.38 * 0.30 + cos(p3) * 0.30 * 0.15) * _WaveAmplitude * fade;
                float dHdZ = (cos(p1) * 0.62 * 0.55 + sin(p2) * 0.22 * 0.30 - cos(p3) * 0.30 * 0.15) * _WaveAmplitude * fade;

                posWS.y += h;

                output.positionWS = posWS;
                output.normalWS = normalize(float3(-dHdX, 1.0, -dHdZ));
                output.positionCS = TransformWorldToHClip(posWS);
                return output;
            }

            float ComputeIsletFoam(float2 posXZ, float4 islet, float noiseVal, float t)
            {
                float d = length(posXZ - islet.xy) - islet.z;
                float ringPos = 0.22 + sin(t * 1.35 + posXZ.x * 0.2) * 0.22;
                float ring = smoothstep(0.95, 0.0, abs(d - ringPos));
                return ring * smoothstep(0.18, 0.72, noiseVal);
            }

            half4 frag(Varyings input) : SV_Target
            {
                float3 posWS = input.positionWS;
                float t = _Time.y;

                float curve = ShoreCurve(posWS.x);
                float surge = sin(t * _ShoreSurgeSpeed + sin(posWS.x * 0.13) * 1.45) * _ShoreSurgeAmp;
                float dShore = posWS.z - (_ShoreZ + curve - surge * 0.55);

                // Soft feathered edge right onto the wet sand
                float edgeAlpha = smoothstep(-0.28, 1.15, dShore);
                if (edgeAlpha <= 0.005)
                {
                    discard;
                }

                // Multi-scale animated water noise & caustics
                float n1 = ValueNoise(posWS.xz * 0.55 + float2(t * 0.22, -t * 0.30));
                float n2 = ValueNoise(posWS.xz * 1.15 + float2(-t * 0.28, t * 0.18));
                float causticsPattern = pow(saturate(1.0 - abs(n1 - n2) * 2.4), 3.0);

                // Depth gradient: Shallow turquoise -> Mid teal -> Deep cobalt blue
                float depthT = saturate(dShore / max(_DepthFade, 1.0));
                half3 waterCol = lerp(_ShallowColor.rgb, _MidColor.rgb, smoothstep(0.0, 0.35, depthT));
                waterCol = lerp(waterCol, _DeepColor.rgb, smoothstep(0.32, 1.0, depthT));

                // Shallow underwater caustics shimmer
                float shallowMask = (1.0 - smoothstep(0.0, 0.55, depthT));
                waterCol += _CausticsColor.rgb * (causticsPattern * shallowMask * 0.28);

                // Lacy animated shore surf + rolling secondary surf bands + islet rings
                float foamNoise = saturate(n1 * 0.6 + n2 * 0.4);
                float leadingFoam = smoothstep(0.85, 0.0, abs(dShore - 0.16)) * smoothstep(0.22, 0.62, foamNoise + 0.18);

                float incomingWave = frac((posWS.z - (_ShoreZ + curve)) * 0.15 + t * 0.18);
                float bandFoam = smoothstep(0.14, 0.0, abs(incomingWave - 0.5)) * (1.0 - smoothstep(1.0, 14.0, dShore)) * smoothstep(0.38, 0.72, foamNoise);

                float isletFoam1 = ComputeIsletFoam(posWS.xz, _Islet1, foamNoise, t);
                float isletFoam2 = ComputeIsletFoam(posWS.xz, _Islet2, foamNoise, t);

                float crestSparkle = smoothstep(0.76, 0.94, foamNoise) * saturate(dShore * 0.08) * 0.22;
                float totalFoam = saturate(leadingFoam + bandFoam * 0.65 + isletFoam1 + isletFoam2 + crestSparkle);

                // Perturbed micro-ripple normal for crisp sunlight glints
                float rX = (n1 - 0.5) * 0.16 + (n2 - 0.5) * 0.10;
                float rZ = (n2 - 0.5) * 0.16 - (n1 - 0.5) * 0.10;
                float3 N = normalize(input.normalWS + float3(rX, 0.0, rZ));
                float3 V = normalize(GetWorldSpaceViewDir(posWS));

                Light mainLight = GetMainLight();
                float3 L = normalize(mainLight.direction);
                float3 H = normalize(L + V);

                float NdotL = saturate(dot(N, L) * 0.4 + 0.6);
                float NdotV = saturate(dot(N, V));
                float fresnel = pow(1.0 - NdotV, 3.2) * 0.34;

                float specPower = exp2(10.0 * _Smoothness + 1.0);
                float spec = pow(saturate(dot(N, H)), specPower) * 0.75 * (1.0 - totalFoam * 0.8);

                half3 skyReflectTint = half3(0.75, 0.93, 1.0);
                half3 litWater = waterCol * mainLight.color * NdotL;
                litWater = lerp(litWater, skyReflectTint, fresnel);
                litWater += mainLight.color * spec;

                half3 finalRgb = lerp(litWater, _FoamColor.rgb, totalFoam);
                float finalAlpha = edgeAlpha * lerp(_Opacity, 0.98, saturate(totalFoam + fresnel * 0.4));

                return half4(finalRgb, finalAlpha);
            }
            ENDHLSL
        }
    }
    FallBack Off
}
