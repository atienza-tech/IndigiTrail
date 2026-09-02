Shader "Hidden/IndigiTrail/HUDFade"
{
    Properties
    {
        [PerRendererData] _MainTex ("Texture", 2D) = "white" {}
        _Reverse ("Reverse", Float) = 0
    }

    SubShader
    {
        Tags
        {
            "Queue"="Transparent"
            "IgnoreProjector"="True"
            "RenderType"="Transparent"
            "PreviewType"="Plane"
        }

        Cull Off
        Lighting Off
        ZWrite Off
        ZTest [unity_GUIZTestMode]
        Blend SrcAlpha OneMinusSrcAlpha

        Pass
        {
            CGPROGRAM
            #pragma vertex vert
            #pragma fragment frag
            #include "UnityCG.cginc"

            struct appdata
            {
                float4 vertex : POSITION;
                float2 uv : TEXCOORD0;
                float4 color : COLOR;
            };

            struct v2f
            {
                float4 vertex : SV_POSITION;
                float2 uv : TEXCOORD0;
                fixed4 color : COLOR;
            };

            float _Reverse;

            v2f vert(appdata input)
            {
                v2f output;
                output.vertex = UnityObjectToClipPos(input.vertex);
                output.uv = input.uv;
                output.color = input.color;
                return output;
            }

            fixed4 frag(v2f input) : SV_Target
            {
                // Keep the content-side of the HUD solid, then fade completely to
                // transparent before reaching the outer rectangular boundary. The
                // previous shader stopped at 28% opacity, which made the fade edge
                // visibly reveal the Image's rectangle.
                float fadeToRight = 1.0 - smoothstep(0.38, 0.92, input.uv.x);
                float fadeToLeft  = smoothstep(0.08, 0.62, input.uv.x);
                float horizontal = lerp(fadeToRight, fadeToLeft, step(0.5, _Reverse));

                // Also soften the top/bottom by reaching true zero at the UV bounds.
                float verticalIn = smoothstep(0.0, 0.10, input.uv.y);
                float verticalOut = smoothstep(0.0, 0.10, 1.0 - input.uv.y);
                float vertical = verticalIn * verticalOut;

                float opacity = saturate(horizontal * vertical);
                return fixed4(input.color.rgb, input.color.a * opacity);
            }
            ENDCG
        }
    }
}
