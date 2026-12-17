// AI-assisted: Codex, 17.12.2026, view-dependent highlights for water particles. Review pending.
Shader "Ashes/VFX/Water Bead"
{
    Properties { _BaseColor ("Light tint", Color) = (1,1,1,1) }
    SubShader
    {
        Tags { "RenderPipeline"="UniversalPipeline" "Queue"="Transparent" "RenderType"="Transparent" }
        Pass
        {
            Blend SrcAlpha OneMinusSrcAlpha
            ZWrite Off
            Cull Back
            HLSLPROGRAM
            #pragma vertex Vert
            #pragma fragment Frag
            #include "Packages/com.unity.render-pipelines.universal/ShaderLibrary/Lighting.hlsl"
            CBUFFER_START(UnityPerMaterial)
                half4 _BaseColor;
            CBUFFER_END
            struct Input
            {
                float4 position : POSITION;
                float3 normal : NORMAL;
                half4 color : COLOR;
            };
            struct Varyings
            {
                float4 position : SV_POSITION;
                half3 normal : TEXCOORD0;
                float3 view : TEXCOORD1;
                half4 color : COLOR;
            };
            Varyings Vert(Input v)
            {
                Varyings o;
                float3 world = TransformObjectToWorld(v.position.xyz);
                o.position = TransformWorldToHClip(world);
                o.normal = TransformObjectToWorldNormal(v.normal);
                o.view = GetWorldSpaceViewDir(world);
                o.color = v.color * _BaseColor;
                return o;
            }
            half4 Frag(Varyings i) : SV_Target
            {
                float3 n = normalize(i.normal);
                float3 v = normalize(i.view);
                float3 reflected = reflect(-v, n);
                Light sun = GetMainLight();
                half rim = pow(1.0 - saturate(dot(n, v)), 2.0);
                half spark = pow(saturate(dot(reflected, sun.direction)), 22.0);
                half sky = smoothstep(-0.08, 0.38, reflected.y);
                half caustic = pow(saturate(-reflected.y), 8.0);
                half3 surface = lerp(half3(0.32,0.21,0.42), half3(0.88,1.06,1.2), sky);
                surface += rim * 1.4 + caustic * half3(1.3,1.1,0.82);
                half3 lit = i.color.rgb * surface + min(sun.color, 2.0) * spark * 1.7;
                return half4(lit, i.color.a * saturate(0.32 + 0.56*rim + spark + 0.38*caustic + 0.22*sky));
            }
            ENDHLSL
        }
    }
}
