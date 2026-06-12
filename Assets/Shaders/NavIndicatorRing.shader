Shader "Custom/NavIndicatorRing"
{
    Properties
    {
        _Color ("Ring Color", Color) = (1, 0.75, 0, 1)
        _RingThickness ("Ring Thickness", Range(0.02, 0.3)) = 0.06
        _InnerRadius ("Inner Radius", Range(0.05, 0.4)) = 0.1
        _ExpandRange ("Expand Range", Range(0.2, 0.8)) = 0.45
        _PulseRings ("Pulse Rings", Range(1, 4)) = 2
        _GlowSoftness ("Glow Softness", Range(0.01, 0.15)) = 0.04
        _Progress ("Progress", Range(0, 1)) = 0
    }

    SubShader
    {
        Tags
        {
            "RenderType" = "Transparent"
            "RenderPipeline" = "UniversalPipeline"
            "Queue" = "Transparent"
        }

        Blend SrcAlpha OneMinusSrcAlpha
        ZWrite Off
        Cull Off

        Pass
        {
            Name "Forward"
            Tags { "LightMode" = "UniversalForward" }

            HLSLPROGRAM
            #pragma vertex vert
            #pragma fragment frag

            #include "Packages/com.unity.render-pipelines.universal/ShaderLibrary/Core.hlsl"

            struct Attributes
            {
                float4 positionOS : POSITION;
                float2 uv         : TEXCOORD0;
            };

            struct Varyings
            {
                float4 positionHCS : SV_POSITION;
                float2 uv          : TEXCOORD0;
            };

            CBUFFER_START(UnityPerMaterial)
                float4 _Color;
                float  _RingThickness;
                float  _InnerRadius;
                float  _ExpandRange;
                float  _PulseRings;
                float  _GlowSoftness;
                float  _Progress;
            CBUFFER_END

            Varyings vert(Attributes input)
            {
                Varyings output;
                output.positionHCS = TransformObjectToHClip(input.positionOS.xyz);
                output.uv = input.uv;
                return output;
            }

            // 计算单个光环：在指定半径处画出环形，带柔边
            float Ring(float dist, float radius, float thickness, float softness)
            {
                // 内外两圈 smoothstep 相减得到环形
                float inner = 1.0 - smoothstep(radius - thickness - softness, radius - thickness, dist);
                float outer = 1.0 - smoothstep(radius, radius + softness, dist);
                return inner * outer;
            }

            half4 frag(Varyings input) : SV_Target
            {
                float2 uv = input.uv - 0.5;
                float dist = length(uv);

                float alpha = 0.0;
                float ringSpacing = _ExpandRange / _PulseRings;

                // 绘制多个向外扩散的光环
                for (float i = 0; i < _PulseRings; i++)
                {
                    // 每个光环的相位偏移，使它们依次扩散
                    float phase = i / _PulseRings;
                    float ringProgress = (_Progress - phase * 0.4);
                    ringProgress = saturate(ringProgress / 0.6);

                    float radius = _InnerRadius + ringProgress * _ExpandRange;
                    float thickness = _RingThickness * (1.0 - ringProgress * 0.6);

                    alpha += Ring(dist, radius, thickness, _GlowSoftness)
                          * (1.0 - ringProgress); // 越扩散越淡
                }

                // 中心填充圆（静止，只做整体淡出）
                float centerFill = 1.0 - smoothstep(0.0, _InnerRadius, dist);
                alpha += centerFill * (1.0 - _Progress * _Progress);

                // 整体渐隐：后 40% 生命周期开始淡出
                float globalFade = 1.0 - smoothstep(0.5, 1.0, _Progress);
                alpha *= globalFade;

                alpha = saturate(alpha);
                return half4(_Color.rgb, alpha * _Color.a);
            }
            ENDHLSL
        }
    }

    FallBack "Hidden/Universal Render Pipeline/FallbackError"
}
