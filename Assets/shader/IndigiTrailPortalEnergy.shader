Shader "IndigiTrail/Portal Energy URP"
{
    Properties
    {
        [HDR] _ColorA(
            "Primary Color",
            Color
        ) = (0.05, 0.8, 1.5, 1)

        [HDR] _ColorB(
            "Secondary Color",
            Color
        ) = (0.15, 0.2, 1.5, 1)

        _Opacity(
            "Opacity",
            Range(0, 1)
        ) = 0.92

        _Speed(
            "Animation Speed",
            Range(0, 3)
        ) = 0.75

        _PatternScale(
            "Pattern Scale",
            Range(1, 30)
        ) = 12

        _SwirlAmount(
            "Swirl Amount",
            Range(1, 12)
        ) = 5

        _GlowStrength(
            "Glow Strength",
            Range(0, 5)
        ) = 1.5

        _PulseStrength(
            "Pulse Strength",
            Range(0, 0.5)
        ) = 0.12

        _EdgeFade(
            "Edge Fade",
            Range(0.001, 0.2)
        ) = 0.04
    }

    SubShader
    {
        Tags
        {
            "Queue" = "Transparent"
            "RenderType" = "Transparent"
            "RenderPipeline" = "UniversalPipeline"
            "IgnoreProjector" = "True"
        }

        Pass
        {
            Name "PortalEnergy"

            Tags
            {
                "LightMode" = "UniversalForward"
            }

            Blend SrcAlpha OneMinusSrcAlpha
            ZWrite Off
            ZTest LEqual
            Cull Off

            HLSLPROGRAM

            #pragma target 2.0
            #pragma vertex Vertex
            #pragma fragment Fragment

            #include "Packages/com.unity.render-pipelines.universal/ShaderLibrary/Core.hlsl"

            struct Attributes
            {
                float4 positionOS : POSITION;
                float2 uv : TEXCOORD0;
            };

            struct Varyings
            {
                float4 positionCS : SV_POSITION;
                float2 uv : TEXCOORD0;
            };

            CBUFFER_START(UnityPerMaterial)
                float4 _ColorA;
                float4 _ColorB;
                float _Opacity;
                float _Speed;
                float _PatternScale;
                float _SwirlAmount;
                float _GlowStrength;
                float _PulseStrength;
                float _EdgeFade;
            CBUFFER_END

            Varyings Vertex(Attributes input)
            {
                Varyings output;

                output.positionCS =
                    TransformObjectToHClip(
                        input.positionOS.xyz
                    );

                output.uv = input.uv;

                return output;
            }

            half4 Fragment(Varyings input) : SV_Target
            {
                float2 uv = input.uv;
                float2 centeredUV = uv - 0.5;

                float time = _Time.y * _Speed;
                float radius = length(centeredUV);

                float angle = atan2(
                    centeredUV.y,
                    centeredUV.x
                );

                float horizontalWave = sin(
                    uv.x * _PatternScale +
                    time * 2.2 +
                    cos(uv.y * 7.0 - time) * 1.3
                );

                horizontalWave =
                    horizontalWave * 0.5 + 0.5;

                float verticalWave = sin(
                    uv.y * _PatternScale -
                    time * 3.0 +
                    sin(uv.x * 8.0 + time) * 1.5
                );

                verticalWave =
                    verticalWave * 0.5 + 0.5;

                float spiral = sin(
                    angle * _SwirlAmount +
                    radius * 24.0 -
                    time * 4.0
                );

                spiral = spiral * 0.5 + 0.5;

                float energy = saturate(
                    horizontalWave * 0.30 +
                    verticalWave * 0.30 +
                    spiral * 0.40
                );

                float centerGlow = saturate(
                    1.0 - radius * 1.5
                );

                float pulse =
                    1.0 +
                    sin(time * 2.5) *
                    _PulseStrength;

                float3 finalColor = lerp(
                    _ColorB.rgb,
                    _ColorA.rgb,
                    saturate(
                        energy +
                        centerGlow * 0.25
                    )
                );

                finalColor *=
                    pulse *
                    (1.0 + energy * _GlowStrength);

                float2 edgeDistance = min(
                    uv,
                    1.0 - uv
                );

                float nearestEdge = min(
                    edgeDistance.x,
                    edgeDistance.y
                );

                float edgeMask = smoothstep(
                    0.0,
                    _EdgeFade,
                    nearestEdge
                );

                float finalAlpha =
                    _Opacity *
                    edgeMask *
                    saturate(
                        0.7 + energy * 0.3
                    );

                return half4(
                    finalColor,
                    finalAlpha
                );
            }

            ENDHLSL
        }
    }

    Fallback Off
}