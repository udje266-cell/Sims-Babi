// La poussière des roues et les traces de pneus, dans un seul maillage. Le coin est dans uv, la taille dans size ; une trace, posée au sol, a une taille de zéro.
Shader "SimsBabi/Poussiere"
{
    SubShader
    {
        Tags { "RenderType" = "Transparent" "Queue" = "Transparent" "RenderPipeline" = "UniversalPipeline" "IgnoreProjector" = "True" }
        Pass
        {
            Tags { "LightMode" = "UniversalForward" }
            Blend SrcAlpha OneMinusSrcAlpha
            ZWrite Off
            Cull Off
            HLSLPROGRAM
            #pragma vertex Vert
            #pragma fragment Frag
            #include "Packages/com.unity.render-pipelines.universal/ShaderLibrary/Core.hlsl"
            #include "Packages/com.unity.render-pipelines.universal/ShaderLibrary/Lighting.hlsl"

            struct Attributes { float4 position : POSITION; half4 color : COLOR; float2 uv : TEXCOORD0; float2 size : TEXCOORD1; };
            struct Varyings { float4 position : SV_POSITION; half4 color : COLOR; half3 uv : TEXCOORD0; };

            Varyings Vert(Attributes input)
            {
                Varyings output;
                float3 view = TransformWorldToView(TransformObjectToWorld(input.position.xyz));
                view.xy += input.uv * input.size.x;
                output.position = TransformWViewToHClip(view);
                Light sun = GetMainLight();
                output.color = half4(input.color.rgb * (SampleSH(half3(0, 1, 0)) + sun.color * 0.6), input.color.a);
                output.uv = half3(input.uv, input.size.x > 0 ? 1 : 0);
                return output;
            }

            half4 Frag(Varyings input) : SV_Target
            {
                half edge = saturate(1 - dot(input.uv.xy, input.uv.xy));
                return half4(input.color.rgb, input.color.a * lerp(1, edge * edge, input.uv.z));
            }
            ENDHLSL
        }
    }
}
