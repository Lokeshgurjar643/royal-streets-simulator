Shader "BharatDrive/JaipurWater"
{
    Properties
    {
        _DeepColor ("Deep Color", Color) = (0.05, 0.22, 0.30, 0.92)
        _ShallowColor ("Shallow Color", Color) = (0.14, 0.44, 0.52, 0.88)
        _ReflectColor ("Sky Reflection Color", Color) = (0.76, 0.87, 0.96, 1.0)
        _SunColor ("Sun Specular Color", Color) = (1.0, 0.94, 0.80, 1.0)
        _SunDir ("Sun Direction", Vector) = (-0.52, 0.68, 0.50, 0.0)
        _WaveAmp ("Wave Amplitude", Float) = 0.09
        _WaveFreq ("Wave Frequency", Float) = 0.26
        _WaveSpeed ("Wave Speed", Float) = 1.6
    }
    SubShader
    {
        Tags { "RenderType"="Transparent" "Queue"="Transparent" "RenderPipeline"="UniversalPipeline" }
        Blend SrcAlpha OneMinusSrcAlpha
        ZWrite Off
        Cull Back

        Pass
        {
            HLSLPROGRAM
            #pragma vertex vert
            #pragma fragment frag
            #include "Packages/com.unity.render-pipelines.universal/ShaderLibrary/Core.hlsl"

            struct Attributes
            {
                float4 positionOS : POSITION;
                float2 uv : TEXCOORD0;
            };

            struct Varyings
            {
                float4 positionHCS : SV_POSITION;
                float3 worldPos : TEXCOORD0;
                float3 worldNormal : TEXCOORD1;
            };

            CBUFFER_START(UnityPerMaterial)
                half4 _DeepColor;
                half4 _ShallowColor;
                half4 _ReflectColor;
                half4 _SunColor;
                float4 _SunDir;
                float _WaveAmp;
                float _WaveFreq;
                float _WaveSpeed;
            CBUFFER_END

            Varyings vert(Attributes IN)
            {
                Varyings OUT;
                float3 posWS = TransformObjectToWorld(IN.positionOS.xyz);
                float t = _Time.y * _WaveSpeed;

                float w1 = sin(posWS.x * _WaveFreq + t) * _WaveAmp;
                float w2 = cos(posWS.z * (_WaveFreq * 1.37) - t * 1.2) * (_WaveAmp * 0.72);
                float w3 = sin((posWS.x + posWS.z) * (_WaveFreq * 0.65) + t * 0.8) * (_WaveAmp * 0.55);
                posWS.y += w1 + w2 + w3;

                float dx = cos(posWS.x * _WaveFreq + t) * _WaveAmp * _WaveFreq
                         + cos((posWS.x + posWS.z) * (_WaveFreq * 0.65) + t * 0.8) * (_WaveAmp * 0.55) * (_WaveFreq * 0.65);
                float dz = -sin(posWS.z * (_WaveFreq * 1.37) - t * 1.2) * (_WaveAmp * 0.72) * (_WaveFreq * 1.37)
                         + cos((posWS.x + posWS.z) * (_WaveFreq * 0.65) + t * 0.8) * (_WaveAmp * 0.55) * (_WaveFreq * 0.65);

                OUT.worldNormal = normalize(float3(-dx, 1.0, -dz));
                OUT.worldPos = posWS;
                OUT.positionHCS = TransformWorldToHClip(posWS);
                return OUT;
            }

            half4 frag(Varyings IN) : SV_Target
            {
                float t = _Time.y * 1.3;
                float2 p = IN.worldPos.xz;
                // Micro-ripple normal perturbation for sparkling surface reflections
                float rx = cos(p.x * 1.9 + p.y * 1.1 + t * 1.8) * 0.09 + sin(p.x * 3.7 - t * 2.4) * 0.05;
                float rz = sin(p.y * 2.1 - p.x * 0.9 - t * 1.5) * 0.09 + cos(p.y * 4.1 + t * 2.1) * 0.05;
                float3 N = normalize(IN.worldNormal + float3(rx, 0.0, rz));
                float3 V = normalize(GetWorldSpaceViewDir(IN.worldPos));
                float3 L = normalize(_SunDir.xyz);

                float fresnel = pow(1.0 - saturate(dot(N, V)), 3.6);
                float crest = saturate((IN.worldPos.y - 0.05) * 2.2 + 0.35);
                half3 waterBase = lerp(_DeepColor.rgb, _ShallowColor.rgb, crest);

                // Sky & distant sunlit haze reflection + crisp sun specular sparkle
                half3 col = lerp(waterBase, _ReflectColor.rgb, saturate(fresnel * 0.88 + 0.14));
                float3 H = normalize(L + V);
                float spec = pow(saturate(dot(N, H)), 96.0);
                col += _SunColor.rgb * (spec * 1.45);

                half alpha = saturate(lerp(_DeepColor.a, 0.98, fresnel));
                return half4(col, alpha);
            }
            ENDHLSL
        }
    }
}
