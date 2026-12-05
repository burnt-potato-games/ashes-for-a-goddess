// AI-assisted: Claude Code, 04.12.2026, draws the Celestial kit's frame-by-frame animations from a video texture: Overlay mode = the animation (straight alpha) on top; Blend mode = the kit's scene matte (Final = SceneA * R + SceneB * G) with the live scene as B (Phase 15 Celestial motion). Reviewed by: pending.
Shader "Ashes/UI/CelestialMotion"
{
    Properties
    {
        [PerRendererData] _MainTex ("Video (overlay on top, matte below when stacked)", 2D) = "black" {}
        _SceneA ("Scene A (frozen outgoing frame)", 2D) = "black" {}
        _Color ("Tint", Color) = (1,1,1,1)
        [Enum(Overlay,0,Blend,1)] _Mode ("Mode", Float) = 0
        [Toggle] _Stacked ("Stacked (overlay top half, matte bottom half)", Float) = 1
        [Toggle] _FlipA ("Flip Scene A vertically", Float) = 0
        _SrcBlend ("Src Blend", Float) = 1
        _DstBlend ("Dst Blend", Float) = 10

        _StencilComp ("Stencil Comparison", Float) = 8
        _Stencil ("Stencil ID", Float) = 0
        _StencilOp ("Stencil Operation", Float) = 0
        _StencilWriteMask ("Stencil Write Mask", Float) = 255
        _StencilReadMask ("Stencil Read Mask", Float) = 255
        _ColorMask ("Color Mask", Float) = 15
    }

    SubShader
    {
        Tags { "Queue"="Transparent" "IgnoreProjector"="True" "RenderType"="Transparent" "PreviewType"="Plane" }

        Stencil
        {
            Ref [_Stencil]
            Comp [_StencilComp]
            Pass [_StencilOp]
            ReadMask [_StencilReadMask]
            WriteMask [_StencilWriteMask]
        }

        Cull Off
        Lighting Off
        ZWrite Off
        ZTest [unity_GUIZTestMode]
        // Overlay: One / OneMinusSrcAlpha (premultiplied). Blend: One / SrcAlpha, so Final = A*R + dst*G.
        Blend [_SrcBlend] [_DstBlend]
        ColorMask [_ColorMask]

        Pass
        {
            Name "Default"
            CGPROGRAM
            #pragma vertex vert
            #pragma fragment frag
            #pragma target 2.0

            #include "UnityCG.cginc"
            #include "UnityUI.cginc"

            struct appdata_t
            {
                float4 vertex   : POSITION;
                float4 color    : COLOR;
                float2 texcoord : TEXCOORD0;
                UNITY_VERTEX_INPUT_INSTANCE_ID
            };

            struct v2f
            {
                float4 vertex   : SV_POSITION;
                fixed4 color    : COLOR;
                float2 texcoord : TEXCOORD0;
                UNITY_VERTEX_OUTPUT_STEREO
            };

            sampler2D _MainTex;
            sampler2D _SceneA;
            fixed4 _Color;
            float _Mode;
            float _Stacked;
            float _FlipA;

            v2f vert(appdata_t v)
            {
                v2f OUT;
                UNITY_SETUP_INSTANCE_ID(v);
                UNITY_INITIALIZE_VERTEX_OUTPUT_STEREO(OUT);
                OUT.vertex = UnityObjectToClipPos(v.vertex);
                OUT.texcoord = v.texcoord;
                OUT.color = v.color * _Color;
                return OUT;
            }

            fixed4 frag(v2f IN) : SV_Target
            {
                float2 uv = IN.texcoord;
                if (_Mode < 0.5)
                {
                    // The animation: top half of a stacked video, or the whole video.
                    float2 ov = _Stacked > 0.5 ? float2(uv.x, 0.5 + uv.y * 0.5) : uv;
                    half4 c = tex2D(_MainTex, ov);
                    half fade = IN.color.a; // fade-outs stay linear; only the frame's own alpha gets the sRGB curve
                    c.rgb *= IN.color.rgb;
                    #ifndef UNITY_COLORSPACE_GAMMA
                    // The kit was rendered with sRGB (browser) blending. Blending straight alpha in linear space lifts
                    // faint glows (alpha 1-4/255) so much that the edges of the kit's glow layers show as boxes.
                    // Weight the colour and the background the way an sRGB blend does (exact over a dark scene).
                    half srcWeight = pow(c.a, 2.2);
                    half outAlpha = 1 - pow(1 - c.a, 2.2);
                    return half4(c.rgb * srcWeight * fade, outAlpha * fade);
                    #else
                    return half4(c.rgb * c.a * fade, c.a * fade);
                    #endif
                }
                // The scene blend: matte from the bottom half (video compression lifts black a little).
                half3 m = tex2D(_MainTex, float2(uv.x, uv.y * 0.5)).rgb;
                m = saturate((m - 0.03) / 0.94);
                float2 av = _FlipA > 0.5 ? float2(uv.x, 1 - uv.y) : uv;
                half3 a = tex2D(_SceneA, av).rgb;
                float show = IN.color.a; // 0 = the matte has no effect (fade out / not playing)
                half r = lerp(0, m.r, show);
                half g = lerp(1, m.g, show);
                return half4(a * r, g);
            }
            ENDCG
        }
    }
}
