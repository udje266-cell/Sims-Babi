// Végétation (Outils/vegetation.py) : feuilles découpées, soleil à travers, un peu de vent, lampadaires la nuit.
// Couleur des sommets : rouge = ombre du feuillage, vert = part du vent, bleu = feuille.
Shader "SimsBabi/Feuillage"
{
    Properties
    {
        [MainTexture] _BaseMap ("Planche", 2D) = "white" {}
        [MainColor] _BaseColor ("Teinte", Color) = (1, 1, 1, 1)
        _Sway ("Vent", Range(0, 1)) = 1
    }
    SubShader
    {
        Tags { "RenderType" = "TransparentCutout" "Queue" = "AlphaTest" "RenderPipeline" = "UniversalPipeline" }
        Cull Off

        HLSLINCLUDE
        #include "Packages/com.unity.render-pipelines.universal/ShaderLibrary/Core.hlsl"
        CBUFFER_START(UnityPerMaterial)
            float4 _BaseMap_ST;
            half4 _BaseColor;
            half _Sway;
        CBUFFER_END
        TEXTURE2D(_BaseMap); SAMPLER(sampler_BaseMap);

        float3 Blown(float3 local, half amount)
        {
            float3 place = TransformObjectToWorld(local);
            float2 wave = sin(_Time.y * float2(1.3, 1.7) + place.xz * 0.6 + place.y * 0.8);
            place.xz += wave * (0.05 * amount * _Sway);
            return place;
        }

        // De loin, la découpe se vide : on la regonfle.
        void Cut(float2 uv, half alpha)
        {
            float2 step = fwidth(uv) * 1024;
            clip(alpha * (1 + 0.28 * max(0, log2(max(max(step.x, step.y), 1)))) - 0.45);
        }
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

            struct Attributes { float4 position : POSITION; float3 normal : NORMAL; float2 uv : TEXCOORD0; half4 color : COLOR; UNITY_VERTEX_INPUT_INSTANCE_ID };
            struct Varyings
            {
                float4 position : SV_POSITION;
                float2 uv : TEXCOORD0;
                float3 place : TEXCOORD1;
                half3 normal : TEXCOORD2;
                half3 ambient : TEXCOORD3;
                float depth : TEXCOORD4;
                half2 kind : TEXCOORD5;
                UNITY_VERTEX_INPUT_INSTANCE_ID
            };

            Varyings Vert(Attributes input)
            {
                Varyings output;
                UNITY_SETUP_INSTANCE_ID(input);
                UNITY_TRANSFER_INSTANCE_ID(input, output);
                output.place = Blown(input.position.xyz, input.color.g);
                output.position = TransformWorldToHClip(output.place);
                output.normal = TransformObjectToWorldNormal(input.normal);
                output.ambient = SampleSH(output.normal);
                output.uv = TRANSFORM_TEX(input.uv, _BaseMap);
                output.depth = output.position.z;
                output.kind = input.color.rb;
                return output;
            }

            half4 Frag(Varyings input) : SV_Target
            {
                UNITY_SETUP_INSTANCE_ID(input);
                #ifdef LOD_FADE_CROSSFADE
                LODFadeCrossFade(input.position);
                #endif
                half4 color = SAMPLE_TEXTURE2D(_BaseMap, sampler_BaseMap, input.uv);
                Cut(input.uv, color.a);
                half3 albedo = color.rgb * _BaseColor.rgb;
                half shade = input.kind.x, leaf = input.kind.y;
                half3 normal = normalize(input.normal);
                half3 eye = normalize(_WorldSpaceCameraPos - input.place);

                Light sun = GetMainLight(TransformWorldToShadowCoord(input.place));
                half facing = dot(normal, sun.direction);
                half lit = lerp(saturate(facing), saturate(facing * 0.75 + 0.25), leaf) * lerp(1, sun.shadowAttenuation, 1 - 0.25 * leaf);
                // À contre-jour, le soleil traverse les feuilles et les jaunit.
                half through = leaf * pow(saturate(dot(-eye, sun.direction)), 3) * sun.shadowAttenuation;
                half3 light = input.ambient * shade + sun.color * (lit * lerp(shade, 1, 0.4)) + HeadLights(input.place, input.position, normal);
                // Un lampadaire est à six mètres : au-dessus, le feuillage reste dans la nuit.
                light += LampLight(input.place) * lerp(0.35, 0.8, saturate(0.5 - 0.5 * normal.y + input.place.y * 0.1)) * saturate((7 - input.place.y) / 4);
                half3 result = albedo * light + albedo * half3(1.1, 1, 0.45) * sun.color * through * 0.55;
                return half4(MixFog(result, ComputeFogFactor(input.depth)), 1);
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
            struct Attributes { float4 position : POSITION; float3 normal : NORMAL; float2 uv : TEXCOORD0; half4 color : COLOR; UNITY_VERTEX_INPUT_INSTANCE_ID };
            struct Varyings { float4 position : SV_POSITION; float2 uv : TEXCOORD0; };
            Varyings Vert(Attributes input)
            {
                Varyings output;
                UNITY_SETUP_INSTANCE_ID(input);
                float3 place = Blown(input.position.xyz, input.color.g);
                output.position = ApplyShadowClamping(TransformWorldToHClip(ApplyShadowBias(place, TransformObjectToWorldNormal(input.normal), _LightDirection)));
                output.uv = TRANSFORM_TEX(input.uv, _BaseMap);
                return output;
            }
            half4 Frag(Varyings input) : SV_Target
            {
                Cut(input.uv, SAMPLE_TEXTURE2D(_BaseMap, sampler_BaseMap, input.uv).a);
                return 0;
            }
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
            struct Attributes { float4 position : POSITION; float2 uv : TEXCOORD0; half4 color : COLOR; UNITY_VERTEX_INPUT_INSTANCE_ID };
            struct Varyings { float4 position : SV_POSITION; float2 uv : TEXCOORD0; };
            Varyings Vert(Attributes input)
            {
                Varyings output;
                UNITY_SETUP_INSTANCE_ID(input);
                output.position = TransformWorldToHClip(Blown(input.position.xyz, input.color.g));
                output.uv = TRANSFORM_TEX(input.uv, _BaseMap);
                return output;
            }
            half4 Frag(Varyings input) : SV_Target
            {
                Cut(input.uv, SAMPLE_TEXTURE2D(_BaseMap, sampler_BaseMap, input.uv).a);
                return 0;
            }
            ENDHLSL
        }
    }
}
