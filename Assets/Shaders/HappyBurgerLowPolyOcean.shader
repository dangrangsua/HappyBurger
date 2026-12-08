Shader "HappyBurger/LowPolyOceanURP"
{
    Properties
    {
        _ShallowColor ("Shallow Aqua", Color) = (0.29, 0.90, 0.93, 1)
        _MidColor ("Mid Cyan", Color) = (0.11, 0.73, 0.85, 1)
        _DeepColor ("Deep LowPoly Blue", Color) = (0.05, 0.44, 0.62, 1)
        _FoamColor ("Crisp Foam Color", Color) = (0.97, 1.0, 1.0, 1)

        _ShoreZ ("Base Shore Z", Float) = 17.4
        _DepthFade ("Depth Fade Distance", Float) = 24.0
        _WaveAmplitude ("Facet Wave Height", Float) = 0.22
        _WaveSpeed ("Wave Speed", Float) = 1.25
        _ShoreSurgeAmp ("Shore Surge Amplitude", Float) = 0.65
        _ShoreSurgeSpeed ("Shore Surge Speed", Float) = 1.15
        _FacetContrast ("Facet Light Contrast", Range(0.1, 1.0)) = 0.55
        _Opacity ("Water Opacity", Range(0.4, 1.0)) = 0.94

        _Islet1 ("Islet 1 (X, Z, Radius)", Vector) = (-16.0, 28.5, 4.4, 0)
        _Islet2 ("Islet 2 (X, Z, Radius)", Vector) = (36.0, 30.0, 4.4, 0)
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
                float2 uv         : TEXCOORD0;
            };

            struct Varyings
            {
                float4 positionCS : SV_POSITION;
                float3 positionWS : TEXCOORD0;
            };

            CBUFFER_START(UnityPerMaterial)
                half4 _ShallowColor;
                half4 _MidColor;
                half4 _DeepColor;
                half4 _FoamColor;
                float _ShoreZ;
                float _DepthFade;
                float _WaveAmplitude;
                float _WaveSpeed;
                float _ShoreSurgeAmp;
                float _ShoreSurgeSpeed;
                float _FacetContrast;
                float _Opacity;
                float4 _Islet1;
                float4 _Islet2;
            CBUFFER_END

            float ShoreCurve(float x)
            {
                return sin(x * 0.08) * 0.50 + cos(x * 0.19) * 0.22;
            }

            Varyings vert(Attributes input)
            {
                Varyings output;
                float3 posWS = TransformObjectToWorld(input.positionOS.xyz);

                float curve = ShoreCurve(posWS.x);
                float shoreDist = posWS.z - (_ShoreZ + curve);
                float fade = saturate(shoreDist * 0.28);

                float t = _Time.y * _WaveSpeed;
                float w1 = sin(posWS.z * 0.55 - t * 1.3 + posWS.x * 0.22);
                float w2 = cos(posWS.x * 0.42 + t * 0.95 - posWS.z * 0.28);
                float w3 = sin((posWS.x + posWS.z) * 0.35 - t * 0.80);

                posWS.y += (w1 * 0.50 + w2 * 0.32 + w3 * 0.18) * _WaveAmplitude * fade;

                output.positionWS = posWS;
                output.positionCS = TransformWorldToHClip(posWS);
                return output;
            }

            float StylizedIsletFoam(float2 posXZ, float4 islet, float t)
            {
                float d = length(posXZ - islet.xy) - islet.z;
                float pulse = 0.25 + sin(t * 1.3 + atan2(posXZ.y - islet.y, posXZ.x - islet.x) * 3.0) * 0.18;
                return step(abs(d - pulse), 0.38);
            }

            half4 frag(Varyings input) : SV_Target
            {
                float3 posWS = input.positionWS;
                float t = _Time.y;

                float curve = ShoreCurve(posWS.x);
                float surge = sin(t * _ShoreSurgeSpeed + sin(posWS.x * 0.12) * 1.3) * _ShoreSurgeAmp;
                float dShore = posWS.z - (_ShoreZ + curve - surge * 0.55);

                // Clean stylized shoreline clip
                float edgeAlpha = smoothstep(-0.18, 0.35, dShore);
                if (edgeAlpha <= 0.01)
                {
                    discard;
                }

                // True flat-shaded low-poly triangle normal via screen-space derivatives
                float3 flatN = normalize(cross(ddy(posWS), ddx(posWS)));
                if (flatN.y < 0.0) flatN = -flatN;

                // Stepped stylized 3-band depth colors
                float depthT = saturate(dShore / max(_DepthFade, 1.0));
                float band1 = smoothstep(0.18, 0.26, depthT);
                float band2 = smoothstep(0.56, 0.66, depthT);
                half3 waterCol = lerp(_ShallowColor.rgb, _MidColor.rgb, band1);
                waterCol = lerp(waterCol, _DeepColor.rgb, band2);

                // Flat-shaded lighting & crisp facet sparkle
                Light mainLight = GetMainLight();
                float3 L = normalize(mainLight.direction);
                float3 V = normalize(GetWorldSpaceViewDir(posWS));
                float3 H = normalize(L + V);

                float NdotL = saturate(dot(flatN, L));
                // Emphasize difference between tilted low-poly facets
                float facetShade = lerp(1.0 - _FacetContrast * 0.45, 1.0 + _FacetContrast * 0.32, NdotL);

                // Crisp stepped specular highlight on sun-facing triangles
                float rawSpec = pow(saturate(dot(flatN, H)), 38.0);
                float facetSparkle = step(0.42, rawSpec) * 0.35;

                // Bold stylized shore foam & secondary surf stripe + islet rings
                float shoreEdgeWave = sin(posWS.x * 0.65 + t * 1.6) * 0.18;
                float leadingFoam = step(abs(dShore - (0.28 + shoreEdgeWave)), 0.34);

                float surfCycle = frac((posWS.z - (_ShoreZ + curve)) * 0.14 + t * 0.16);
                float secondaryFoam = step(abs(surfCycle - 0.5), 0.045) * step(dShore, 11.0) * step(1.4, dShore);

                float isletFoam = saturate(StylizedIsletFoam(posWS.xz, _Islet1, t) + StylizedIsletFoam(posWS.xz, _Islet2, t));
                float totalFoam = saturate(leadingFoam + secondaryFoam * 0.75 + isletFoam);

                half3 litCol = waterCol * mainLight.color * facetShade + mainLight.color * facetSparkle * (1.0 - totalFoam);
                half3 finalRgb = lerp(litCol, _FoamColor.rgb, totalFoam);
                float finalAlpha = edgeAlpha * lerp(_Opacity, 0.99, totalFoam);

                return half4(finalRgb, finalAlpha);
            }
            ENDHLSL
        }
    }
    FallBack Off
}
