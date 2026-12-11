// AI-assisted: Claude Code, 24.11.2026, frameless visual-novel portrait: the UI default shader plus a soft fade on the left, right and bottom edges of the sprite (top stays crisp, Merve 24.11), so the edges of the portrait art (and the black backgrounds of Zafir and Vashir) melt into the scene. The bottom fades where it meets the dialogue box. Reviewed by: pending.
Shader "Ashes/UI/FeatheredPortrait"
{
    Properties
    {
        [PerRendererData] _MainTex ("Sprite Texture", 2D) = "white" {}
        _Color ("Tint", Color) = (1,1,1,1)
        _FeatherSide ("Feather left/right (0-0.5 of the width)", Range(0, 0.5)) = 0.22
        _FeatherLeft ("Extra feather on the left (0-0.6 of the width; 0 = same as the sides)", Range(0, 0.6)) = 0
        _FeatherTop ("Feather top (0-0.5 of the height)", Range(0, 0.5)) = 0
        _FeatherBottom ("Feather bottom (0-0.5 of the height)", Range(0, 0.5)) = 0.3

        _StencilComp ("Stencil Comparison", Float) = 8
        _Stencil ("Stencil ID", Float) = 0
        _StencilOp ("Stencil Operation", Float) = 0
        _StencilWriteMask ("Stencil Write Mask", Float) = 255
        _StencilReadMask ("Stencil Read Mask", Float) = 255
        _ColorMask ("Color Mask", Float) = 15
        [Toggle(UNITY_UI_ALPHACLIP)] _UseUIAlphaClip ("Use Alpha Clip", Float) = 0
    }

    SubShader
    {
        Tags { "Queue"="Transparent" "IgnoreProjector"="True" "RenderType"="Transparent" "PreviewType"="Plane" "CanUseSpriteAtlas"="True" }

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
        Blend One OneMinusSrcAlpha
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

            #pragma multi_compile_local _ UNITY_UI_CLIP_RECT
            #pragma multi_compile_local _ UNITY_UI_ALPHACLIP

            struct appdata_t
            {
                float4 vertex   : POSITION;
                float4 color    : COLOR;
                float2 texcoord : TEXCOORD0;
                UNITY_VERTEX_INPUT_INSTANCE_ID
            };

            struct v2f
            {
                float4 vertex        : SV_POSITION;
                fixed4 color         : COLOR;
                float2 texcoord      : TEXCOORD0;
                float4 worldPosition : TEXCOORD1;
                UNITY_VERTEX_OUTPUT_STEREO
            };

            sampler2D _MainTex;
            fixed4 _Color;
            fixed4 _TextureSampleAdd;
            float4 _ClipRect;
            float4 _MainTex_ST;
            float _FeatherSide;
            float _FeatherLeft;
            float _FeatherTop;
            float _FeatherBottom;

            v2f vert(appdata_t v)
            {
                v2f OUT;
                UNITY_SETUP_INSTANCE_ID(v);
                UNITY_INITIALIZE_VERTEX_OUTPUT_STEREO(OUT);
                OUT.worldPosition = v.vertex;
                OUT.vertex = UnityObjectToClipPos(OUT.worldPosition);
                OUT.texcoord = TRANSFORM_TEX(v.texcoord, _MainTex);
                OUT.color = v.color * _Color;
                return OUT;
            }

            fixed4 frag(v2f IN) : SV_Target
            {
                half4 color = (tex2D(_MainTex, IN.texcoord) + _TextureSampleAdd) * IN.color;

                // Soft edges in sprite space (portraits are whole textures, not atlased).
                float2 uv = IN.texcoord;
                float fade = smoothstep(0, max(max(_FeatherSide, _FeatherLeft), 1e-4), uv.x)
                           * smoothstep(0, max(_FeatherSide, 1e-4), 1 - uv.x);
                if (_FeatherTop > 0) fade *= smoothstep(0, _FeatherTop, 1 - uv.y);
                if (_FeatherBottom > 0) fade *= smoothstep(0, _FeatherBottom, uv.y);
                color.a *= fade;

                #ifdef UNITY_UI_CLIP_RECT
                color.a *= UnityGet2DClipping(IN.worldPosition.xy, _ClipRect);
                #endif
                #ifdef UNITY_UI_ALPHACLIP
                clip(color.a - 0.001);
                #endif

                color.rgb *= color.a;
                return color;
            }
            ENDCG
        }
    }
}
