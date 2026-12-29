// Sol : une couleur et un relief (Outils/sols.py), raccordés tous les 4 m. Le granit poli renvoie un peu de ciel en lumière rasante.
Shader "SimsBabi/Sol"
{
    Properties
    {
        [MainTexture] _BaseMap ("Couleur", 2D) = "white" {}
        [MainColor] _BaseColor ("Teinte", Color) = (1, 1, 1, 1)
        [NoScaleOffset] _Relief ("Pente (RV), poli (B)", 2D) = "gray" {}
    }
    SubShader
    {
        Tags { "RenderType" = "Opaque" "Queue" = "Geometry" "RenderPipeline" = "UniversalPipeline" }

        HLSLINCLUDE
        #include "Packages/com.unity.render-pipelines.universal/ShaderLibrary/Core.hlsl"
        CBUFFER_START(UnityPerMaterial)
            float4 _BaseMap_ST;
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
            #pragma multi_compile_fragment _ LOD_FADE_CROSSFADE
            #pragma multi_compile _ _ADDITIONAL_LIGHTS
            #pragma multi_compile _ _CLUSTER_LIGHT_LOOP
            #pragma multi_compile_fog
            #pragma multi_compile_instancing
            #include "Packages/com.unity.render-pipelines.universal/ShaderLibrary/Lighting.hlsl"
            #include "Packages/com.unity.render-pipelines.universal/ShaderLibrary/LODCrossFade.hlsl"
            #include "Ciel.hlsl"
            #include "Phares.hlsl"

            TEXTURE2D(_BaseMap); SAMPLER(sampler_BaseMap);
            TEXTURE2D(_Relief); SAMPLER(sampler_Relief);

            struct Attributes { float4 position : POSITION; float3 normal : NORMAL; float2 uv : TEXCOORD0; UNITY_VERTEX_INPUT_INSTANCE_ID };
            struct Varyings
            {
                float4 position : SV_POSITION;
                float2 uv : TEXCOORD0;
                float3 place : TEXCOORD1;
                half3 normal : TEXCOORD2;
                half3 ambient : TEXCOORD3;
                float depth : TEXCOORD4;
                UNITY_VERTEX_INPUT_INSTANCE_ID
            };

            Varyings Vert(Attributes input)
            {
                Varyings output;
                UNITY_SETUP_INSTANCE_ID(input);
                UNITY_TRANSFER_INSTANCE_ID(input, output);
                output.place = TransformObjectToWorld(input.position.xyz);
                output.position = TransformWorldToHClip(output.place);
                output.normal = TransformObjectToWorldNormal(input.normal);
                output.ambient = SampleSH(output.normal);
                output.uv = TRANSFORM_TEX(input.uv, _BaseMap);
                output.depth = output.position.z;
                return output;
            }

            half4 Frag(Varyings input) : SV_Target
            {
                UNITY_SETUP_INSTANCE_ID(input);
                #ifdef LOD_FADE_CROSSFADE
                LODFadeCrossFade(input.position);
                #endif
                half3 relief = SAMPLE_TEXTURE2D(_Relief, sampler_Relief, input.uv).rgb;
                half3 albedo = SAMPLE_TEXTURE2D(_BaseMap, sampler_BaseMap, input.uv).rgb * _BaseColor.rgb;
                // De grandes taches très légères : sans elles, on voit le motif se répéter au loin.
                float2 at = input.place.xz;
                albedo *= 1 + 0.06 * sin(at.x * 0.31 + 2 * sin(at.y * 0.23)) * sin(at.y * 0.27 + 2 * sin(at.x * 0.19));

                half3 normal = normalize(input.normal);
                half flat = step(0.5, normal.y);
                half2 slope = (relief.rg - 0.5) * 2 * flat;
                normal = normalize(normal + half3(slope.x, 0, slope.y));
                half3 eye = normalize(_WorldSpaceCameraPos - input.place);

                Light sun = GetMainLight(TransformWorldToShadowCoord(input.place));
                half lit = saturate(dot(normal, sun.direction)) * sun.shadowAttenuation;
                half3 color = albedo * (input.ambient + sun.color * lit + HeadLights(input.place, input.position, normal) + LampLight(input.place));

                half polish = relief.b * flat;
                half graze = pow(1 - saturate(dot(normal, eye)), 4);
                color = lerp(color, SkyColor(reflect(-eye, normal)) * (0.35 + 0.65 * albedo), 0.38 * polish * graze * lerp(0.55, 1, sun.shadowAttenuation));
                half3 middle = normalize(sun.direction + eye);
                color += sun.color * lit * polish * 0.22 * pow(saturate(dot(normal, middle)), 40);
                // La brume se calcule ici : une chaussée a des coins derrière la caméra, où elle serait fausse.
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
