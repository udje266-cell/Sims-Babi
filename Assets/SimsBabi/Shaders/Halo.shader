// La nuit : le halo des lampes, dessiné, sans vraie lampe. Le carré se tourne vers la caméra ; son coin est dans uv, sa taille dans size.
Shader "SimsBabi/Halo"
{
    SubShader
    {
        Tags { "RenderType" = "Transparent" "Queue" = "Transparent" "RenderPipeline" = "UniversalPipeline" "IgnoreProjector" = "True" }
        Pass
        {
            Tags { "LightMode" = "UniversalForward" }
            Blend One One
            ZWrite Off
            Cull Off
            HLSLPROGRAM
            #pragma vertex Vert
            #pragma fragment Frag
            #include "Packages/com.unity.render-pipelines.universal/ShaderLibrary/Core.hlsl"
            #include "Ciel.hlsl"

            struct Attributes { float4 position : POSITION; half4 color : COLOR; float2 uv : TEXCOORD0; float2 size : TEXCOORD1; };
            struct Varyings { float4 position : SV_POSITION; half3 color : COLOR; half2 uv : TEXCOORD0; };

            Varyings Vert(Attributes input)
            {
                Varyings output;
                float3 place = TransformObjectToWorld(input.position.xyz);
                // Un halo avance un peu vers la caméra, pour ne pas être coupé par sa propre lampe.
                float3 view = TransformWorldToView(place);
                view.xy += input.uv * input.size.x;
                view.z += min(input.size.x, -view.z * 0.5);
                output.position = TransformWViewToHClip(view);
                half far = saturate((distance(place, _WorldSpaceCameraPos) - 60) / 180);
                output.color = input.color.rgb * input.color.a * 8 * _NightLamps * (1 - far);
                output.uv = input.uv;
                return output;
            }

            half4 Frag(Varyings input) : SV_Target
            {
                half edge = saturate(1 - dot(input.uv, input.uv));
                half core = edge * edge * edge * edge * 0.6 + pow(edge, 40);
                return half4(input.color * core, 1);
            }
            ENDHLSL
        }
    }
}
