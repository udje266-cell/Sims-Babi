// L'eau et la vitre de l'aquarium : un voile bleu, plus clair vers le haut, et une surface qui frémit. uv.y : la hauteur ; uv.x : 1 pour la surface.
Shader "SimsBabi/Aquarium"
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

            struct Attributes { float4 position : POSITION; float2 uv : TEXCOORD0; };
            struct Varyings { float4 position : SV_POSITION; float2 uv : TEXCOORD0; float2 place : TEXCOORD1; };

            Varyings Vert(Attributes input)
            {
                Varyings output;
                output.position = TransformObjectToHClip(input.position.xyz);
                output.uv = input.uv;
                output.place = input.position.xz;
                return output;
            }

            half4 Frag(Varyings input) : SV_Target
            {
                float wave = sin(input.place.x * 23 + _Time.y * 1.7) * sin(input.place.y * 31 - _Time.y * 1.3) * 0.5 + 0.5;
                half4 side = lerp(half4(0.02, 0.24, 0.45, 0.26), half4(0.10, 0.48, 0.66, 0.16), (half)input.uv.y);
                half4 top = lerp(half4(0.20, 0.62, 0.76, 0.24), half4(0.72, 0.93, 0.97, 0.42), (half)(wave * wave));
                return lerp(side, top, (half)input.uv.x);
            }
            ENDHLSL
        }
    }
}
