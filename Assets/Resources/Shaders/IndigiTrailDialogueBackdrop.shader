Shader "Hidden/IndigiTrail/DialogueBackdrop"
{
    Properties
    {
        [PerRendererData] _MainTex ("Texture", 2D) = "white" {}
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
                float topFade = 1.0 - smoothstep(0.34, 1.0, input.uv.y);
                float leftFade = smoothstep(0.0, 0.055, input.uv.x);
                float rightFade = smoothstep(0.0, 0.055, 1.0 - input.uv.x);
                float edgeFade = leftFade * rightFade;
                float depth = saturate(1.0 - input.uv.y);

                fixed3 upper = fixed3(0.025, 0.055, 0.064);
                fixed3 lower = fixed3(0.010, 0.021, 0.027);
                fixed3 rgb = lerp(upper, lower, depth);
                float alpha = lerp(0.18, 0.94, depth) * topFade * edgeFade * input.color.a;
                return fixed4(rgb * input.color.rgb, alpha);
            }
            ENDCG
        }
    }
}
