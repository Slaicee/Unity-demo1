Shader "Custom/CoinGlow"
{
    Properties
    {
        _MainTex ("Texture", 2D) = "white" {}
        _BaseColor ("Base Color", Color) = (1, 0.84, 0, 1)
        _RimColor ("Rim Color", Color) = (1, 0.95, 0.3, 1)
        _RimPower ("Rim Power", Range(0.1, 8)) = 3
        _RimIntensity ("Rim Intensity", Range(0, 3)) = 0.3
        _GlowIntensity ("Glow Intensity", Range(0, 3)) = 0.1
        _PulseSpeed ("Pulse Speed", Range(0, 5)) = 2
        _PulseAmount ("Pulse Amount", Range(0, 0.5)) = 0.15
    }

    SubShader
    {
        Tags
        {
            "RenderType" = "Opaque"
            "RenderPipeline" = "UniversalPipeline"
            "Queue" = "Geometry"
        }

        Pass
        {
            Name "ForwardLit"
            Tags { "LightMode" = "UniversalForward" }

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
                float4 positionHCS : SV_POSITION;
                float3 normalWS    : TEXCOORD0;
                float3 viewDirWS   : TEXCOORD1;
                float2 uv          : TEXCOORD2;
                float3 positionWS  : TEXCOORD3;
            };

            TEXTURE2D(_MainTex);
            SAMPLER(sampler_MainTex);

            CBUFFER_START(UnityPerMaterial)
                float4 _MainTex_ST;
                float4 _BaseColor;
                float4 _RimColor;
                float  _RimPower;
                float  _RimIntensity;
                float  _GlowIntensity;
                float  _PulseSpeed;
                float  _PulseAmount;
            CBUFFER_END

            Varyings vert(Attributes input)
            {
                Varyings output;
                output.positionHCS = TransformObjectToHClip(input.positionOS.xyz);
                output.positionWS  = TransformObjectToWorld(input.positionOS.xyz);
                output.normalWS    = TransformObjectToWorldNormal(input.normalOS);
                output.viewDirWS   = GetWorldSpaceViewDir(output.positionWS);
                output.uv          = TRANSFORM_TEX(input.uv, _MainTex);
                return output;
            }

            half4 frag(Varyings input) : SV_Target
            {
                half4 texColor = SAMPLE_TEXTURE2D(_MainTex, sampler_MainTex, input.uv);

                // Fresnel: 边缘发光
                float3 normalWS   = normalize(input.normalWS);
                float3 viewDirWS  = normalize(input.viewDirWS);
                float  NdotV      = saturate(dot(normalWS, viewDirWS));
                float  fresnel    = pow(1.0 - NdotV, _RimPower) * _RimIntensity;

                // 脉冲动画
                float pulse = 1.0 + sin(_Time.y * _PulseSpeed) * _PulseAmount;

                // 基础颜色
                half3 baseColor = _BaseColor.rgb * texColor.rgb;

                // 漫反射光照（主光源 + 环境光，确保暗面也有颜色）
                Light mainLight = GetMainLight();
                float NdotL = saturate(dot(normalWS, mainLight.direction));
                half3 diffuse = mainLight.color * NdotL;
                half3 ambient = half3(0.3, 0.25, 0.1); // 暖色环境光，避免暗面死黑
                half3 litColor = saturate(baseColor * (diffuse * 0.6 + ambient));

                // 边缘光晕 + 内部发光（叠加在基础色之上，超过1.0的值配合Bloom产生发光效果）
                half3 rimGlow = _RimColor.rgb * fresnel * pulse;
                half3 glow    = _BaseColor.rgb * _GlowIntensity * pulse;

                half3 finalColor = litColor + rimGlow + glow;

                return half4(finalColor, 1.0);
            }
            ENDHLSL
        }

        // ShadowCaster pass: 让金币投射阴影
        Pass
        {
            Name "ShadowCaster"
            Tags { "LightMode" = "ShadowCaster" }

            ZWrite On
            ZTest LEqual
            ColorMask 0

            HLSLPROGRAM
            #pragma vertex ShadowVert
            #pragma fragment ShadowFrag

            #include "Packages/com.unity.render-pipelines.universal/ShaderLibrary/Core.hlsl"

            struct Attributes
            {
                float4 positionOS : POSITION;
                float3 normalOS   : NORMAL;
            };

            struct Varyings
            {
                float4 positionHCS : SV_POSITION;
            };

            float3 _LightDirection;
            float3 _LightPosition;

            Varyings ShadowVert(Attributes input)
            {
                Varyings output;
                float3 positionWS = TransformObjectToWorld(input.positionOS.xyz);
                float3 normalWS   = TransformObjectToWorldNormal(input.normalOS);

                // 手动应用阴影偏移，避免引入 Shadows.hlsl (它需要 _BaseMap 等声明)
                float  invNdotL    = 1.0 - saturate(dot(normalWS, _LightDirection));
                float  normalBias  = invNdotL * 0.5;
                float3 biasedPosWS = positionWS + normalWS * normalBias * 0.01;

                output.positionHCS = TransformWorldToHClip(biasedPosWS);

                // 处理方向光的裁剪空间深度
                #if UNITY_REVERSED_Z
                    output.positionHCS.z = min(output.positionHCS.z, output.positionHCS.w * UNITY_NEAR_CLIP_VALUE);
                #else
                    output.positionHCS.z = max(output.positionHCS.z, output.positionHCS.w * UNITY_NEAR_CLIP_VALUE);
                #endif

                return output;
            }

            half4 ShadowFrag(Varyings input) : SV_Target
            {
                return 0;
            }
            ENDHLSL
        }
    }

    FallBack "Hidden/Universal Render Pipeline/FallbackError"
}
