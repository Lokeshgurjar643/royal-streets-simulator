Shader "BharatDrive/VolumetricLightBeam"
{
    Properties
    {
        _BeamColor ("Beam Color", Color) = (1.0, 0.92, 0.72, 0.14)
        _Softness ("Fresnel Softness", Float) = 2.4
    }
    SubShader
    {
        Tags { "RenderType"="Transparent" "Queue"="Transparent+5" "RenderPipeline"="UniversalPipeline" }
        Blend SrcAlpha One
        ZWrite Off
        Cull Off

        Pass
        {
            HLSLPROGRAM
            #pragma vertex vert
            #pragma fragment frag
            #include "Packages/com.unity.render-pipelines.universal/ShaderLibrary/Core.hlsl"

            struct Attributes
            {
                float4 positionOS : POSITION;
                float3 normalOS : NORMAL;
                float2 uv : TEXCOORD0;
            };

            struct Varyings
            {
                float4 positionHCS : SV_POSITION;
                float3 worldPos : TEXCOORD0;
                float3 worldNormal : TEXCOORD1;
                float2 uv : TEXCOORD2;
            };

            CBUFFER_START(UnityPerMaterial)
                half4 _BeamColor;
                float _Softness;
            CBUFFER_END

            Varyings vert(Attributes IN)
            {
                Varyings OUT;
                OUT.worldPos = TransformObjectToWorld(IN.positionOS.xyz);
                OUT.worldNormal = TransformObjectToWorldNormal(IN.normalOS);
                OUT.uv = IN.uv;
                OUT.positionHCS = TransformWorldToHClip(OUT.worldPos);
                return OUT;
            }

            half4 frag(Varyings IN) : SV_Target
            {
                float3 N = normalize(IN.worldNormal);
                float3 V = normalize(GetWorldSpaceViewDir(IN.worldPos));
                float edge = pow(abs(dot(N, V)), _Softness);
                // Fade cleanly at both top (v=1) and ground bottom (v=0)
                float vFade = smoothstep(0.0, 0.35, IN.uv.y) * smoothstep(1.0, 0.25, IN.uv.y);
                half a = _BeamColor.a * edge * vFade;
                return half4(_BeamColor.rgb, a);
            }
            ENDHLSL
        }
    }
}
