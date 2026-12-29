// Véhicule vu de loin (Outils/silhouettes.py) : une seule pièce, un seul appel de dessin, aucune image à lire.
// Couleur des sommets : la matière ; coordonnée x : carrosserie à repeindre ; coordonnée y : vitre.
Shader "SimsBabi/Silhouette"
{
    Properties
    {
        [MainColor] _BaseColor ("Peinture", Color) = (1, 1, 1, 1)
    }
    SubShader
    {
        Tags { "RenderType" = "Opaque" "Queue" = "Geometry" "RenderPipeline" = "UniversalPipeline" }

        HLSLINCLUDE
        #include "Packages/com.unity.render-pipelines.universal/ShaderLibrary/Core.hlsl"
        CBUFFER_START(UnityPerMaterial)
            half4 _BaseColor;
        CBUFFER_END
        ENDHLSL

        Pass
        {
            Tags { "LightMode" = "UniversalForward" }
            HLSLPROGRAM
            #pragma vertex Vert
            #pragma fragment Frag
            #pragma multi_compile _ _MAIN_LIGHT_SHADOWS _MAIN_LIGHT_SHADOWS_CASCADE
            #pragma multi_compile_fragment _ _SHADOWS_SOFT _SHADOWS_SOFT_LOW _SHADOWS_SOFT_MEDIUM _SHADOWS_SOFT_HIGH
            #pragma multi_compile_fog
            #pragma multi_compile_instancing
            #include "Packages/com.unity.render-pipelines.universal/ShaderLibrary/Lighting.hlsl"
            #include "Ciel.hlsl"

            struct Attributes { float4 position : POSITION; float3 normal : NORMAL; float2 uv : TEXCOORD0; half4 color : COLOR; UNITY_VERTEX_INPUT_INSTANCE_ID };
            struct Varyings
            {
                float4 position : SV_POSITION;
                float3 place : TEXCOORD0;
                half3 normal : TEXCOORD1;
                half3 color : TEXCOORD2;
                half3 light : TEXCOORD3;
                half2 kind : TEXCOORD4;
                float depth : TEXCOORD5;
            };

            Varyings Vert(Attributes input)
            {
                Varyings output;
                UNITY_SETUP_INSTANCE_ID(input);
                output.place = TransformObjectToWorld(input.position.xyz);
                output.position = TransformWorldToHClip(output.place);
                output.normal = TransformObjectToWorldNormal(input.normal);
                output.color = input.color.rgb * lerp(1, _BaseColor.rgb, input.uv.x);
                output.light = SampleSH(output.normal) + LampLight(output.place) * 0.6;
                output.kind = input.uv;
                output.depth = output.position.z;
                return output;
            }

            half4 Frag(Varyings input) : SV_Target
            {
                half3 normal = normalize(input.normal);
                half3 eye = normalize(_WorldSpaceCameraPos - input.place);
                Light sun = GetMainLight(TransformWorldToShadowCoord(input.place));
                half lit = saturate(dot(normal, sun.direction)) * sun.shadowAttenuation;
                half graze = pow(1 - saturate(dot(normal, eye)), 4);
                half3 mirror = SkyColor(reflect(-eye, normal)) * (input.kind.y * lerp(0.05, 0.6, graze) + input.kind.x * lerp(0.02, 0.4, graze));
                half shine = pow(saturate(dot(normal, normalize(sun.direction + eye))), 60) * lit * (input.kind.x + input.kind.y) * 0.8;
                half3 color = input.color * (input.light + sun.color * lit) + mirror + sun.color * shine;
                return half4(MixFog(color, ComputeFogFactor(input.depth)), 1);
            }
            ENDHLSL
        }

        Pass
        {
            Tags { "LightMode" = "ShadowCaster" }
            ColorMask 0
            HLSLPROGRAM
            #pragma vertex Vert
            #pragma fragment Frag
            #pragma multi_compile_instancing
            #include "Packages/com.unity.render-pipelines.universal/ShaderLibrary/Shadows.hlsl"
            float3 _LightDirection;
            struct Attributes { float4 position : POSITION; float3 normal : NORMAL; UNITY_VERTEX_INPUT_INSTANCE_ID };
            float4 Vert(Attributes input) : SV_POSITION
            {
                UNITY_SETUP_INSTANCE_ID(input);
                float3 place = TransformObjectToWorld(input.position.xyz);
                return ApplyShadowClamping(TransformWorldToHClip(ApplyShadowBias(place, TransformObjectToWorldNormal(input.normal), _LightDirection)));
            }
            half4 Frag() : SV_Target { return 0; }
            ENDHLSL
        }

        Pass
        {
            Tags { "LightMode" = "DepthOnly" }
            ColorMask R
            HLSLPROGRAM
            #pragma vertex Vert
            #pragma fragment Frag
            #pragma multi_compile_instancing
            struct Attributes { float4 position : POSITION; UNITY_VERTEX_INPUT_INSTANCE_ID };
            float4 Vert(Attributes input) : SV_POSITION { UNITY_SETUP_INSTANCE_ID(input); return TransformObjectToHClip(input.position.xyz); }
            half Frag(float4 position : SV_POSITION) : SV_Target { return position.z; }
            ENDHLSL
        }
    }
}
