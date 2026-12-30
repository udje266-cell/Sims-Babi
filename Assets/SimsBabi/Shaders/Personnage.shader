// Personnages « Stylized Premium » : peau, œil, cheveux et tissu dans un seul programme.
// La peau laisse passer un peu de lumière au bord de l'ombre et garde un éclat doux ; le tissu a de vrais plis.
Shader "SimsBabi/Personnage"
{
    Properties
    {
        [MainTexture] _BaseMap ("Couleur, brillance dans l'alpha", 2D) = "white" {}
        [MainColor] _BaseColor ("Teinte", Color) = (1, 1, 1, 1)
        [NoScaleOffset] _Relief ("Plis (RV), creux (B)", 2D) = "bump" {}
        _Kind ("0 tissu, 1 peau, 2 œil, 3 cheveux", Float) = 0
        _Cutoff ("Seuil des cheveux", Float) = 0
        _Fold ("Force des plis", Float) = 0
        _Sheen ("Éclat du tissu", Float) = 0.2
        [Enum(UnityEngine.Rendering.CullMode)] _Cull ("Faces cachées", Float) = 2
    }
    SubShader
    {
        Tags { "RenderType" = "Opaque" "Queue" = "Geometry" "RenderPipeline" = "UniversalPipeline" }
        Cull [_Cull]

        HLSLINCLUDE
        #include "Packages/com.unity.render-pipelines.universal/ShaderLibrary/Core.hlsl"
        CBUFFER_START(UnityPerMaterial)
            float4 _BaseMap_ST;
            half4 _BaseColor;
            half _Kind, _Cutoff, _Fold, _Sheen;
        CBUFFER_END
        TEXTURE2D(_BaseMap); SAMPLER(sampler_BaseMap);
        ENDHLSL

        Pass
        {
            Tags { "LightMode" = "UniversalForward" }
            HLSLPROGRAM
            #pragma vertex Vert
            #pragma fragment Frag
            #pragma multi_compile _ _MAIN_LIGHT_SHADOWS _MAIN_LIGHT_SHADOWS_CASCADE
            #pragma multi_compile_fragment _ _SHADOWS_SOFT _SHADOWS_SOFT_LOW _SHADOWS_SOFT_MEDIUM _SHADOWS_SOFT_HIGH
            #pragma multi_compile _ _ADDITIONAL_LIGHTS
            #pragma multi_compile _ _CLUSTER_LIGHT_LOOP
            #pragma multi_compile_fog
            #include "Packages/com.unity.render-pipelines.universal/ShaderLibrary/Lighting.hlsl"
            #include "Ciel.hlsl"
            #include "Phares.hlsl"
            TEXTURE2D(_Relief); SAMPLER(sampler_Relief);

            struct Attributes { float4 position : POSITION; float3 normal : NORMAL; float2 uv : TEXCOORD0; };
            struct Varyings
            {
                float4 position : SV_POSITION;
                float2 uv : TEXCOORD0;
                float3 place : TEXCOORD1;
                half3 normal : TEXCOORD2;
                float depth : TEXCOORD3;
            };

            Varyings Vert(Attributes input)
            {
                Varyings output;
                output.place = TransformObjectToWorld(input.position.xyz);
                output.position = TransformWorldToHClip(output.place);
                output.normal = TransformObjectToWorldNormal(input.normal);
                output.uv = input.uv;
                output.depth = output.position.z;
                return output;
            }

            // Repère de la texture, retrouvé à l'écran : pas de tangentes à enregistrer dans les morceaux.
            half3 Folded(half3 normal, float3 place, float2 uv, half2 slope)
            {
                float3 px = ddx(place), py = ddy(place);
                float2 ux = ddx(uv), uy = ddy(uv);
                float3 a = cross(py, normal), b = cross(normal, px);
                float3 t = a * ux.x + b * uy.x, s = a * ux.y + b * uy.y;
                float size = rsqrt(max(max(dot(t, t), dot(s, s)), 1e-20));
                return normalize(normal + (t * slope.x + s * slope.y) * size);
            }

            half4 Frag(Varyings input, bool isFront : SV_IsFrontFace) : SV_Target
            {
                half4 paint = SAMPLE_TEXTURE2D(_BaseMap, sampler_BaseMap, input.uv);
                clip(paint.a - _Cutoff);
                half skin = _Kind == 1, eyeBall = _Kind == 2, hair = _Kind == 3, cloth = _Kind == 0;
                half3 albedo = paint.rgb * _BaseColor.rgb;
                half3 normal = normalize(input.normal) * (isFront ? 1 : -1);
                half hollow = 1;
                if (_Fold > 0)
                {
                    half3 relief = SAMPLE_TEXTURE2D(_Relief, sampler_Relief, input.uv).rgb;
                    normal = Folded(normal, input.place, input.uv, (relief.rg * 2 - 1) * _Fold);
                    hollow = saturate(relief.b * 1.12);
                }
                float3 toEye = _WorldSpaceCameraPos - input.place;
                half3 eye = normalize(toEye);
                half facing = saturate(dot(normal, eye)), graze = 1 - facing;

                Light sun = GetMainLight(TransformWorldToShadowCoord(input.place));
                half slope = dot(normal, sun.direction);
                // La lumière entre un peu dans la peau : le bord de l'ombre est large et chaud.
                half3 soft = saturate((slope + half3(0.20, 0.13, 0.10)) / half3(1.20, 1.13, 1.10));
                half3 lit = lerp((half3)saturate((slope + 0.08) / 1.08), soft, skin);
                half3 shadow = lerp((half3)sun.shadowAttenuation, half3(lerp(0.10, 1, sun.shadowAttenuation), sun.shadowAttenuation, sun.shadowAttenuation), skin * saturate(slope + 0.4));
                half3 ambient = SampleSH(normal) * lerp(0.65, 1, hollow);
                // Une lumière douce vient de la caméra, pour lire les visages à l'ombre et à contre-jour.
                half3 fill = ambient * (0.18 + 0.24 * skin + 0.2 * hair) * facing;
                half3 lamps = LampLight(input.place + normal * 0.4);
                half3 light = sun.color * lit * shadow + ambient + fill + HeadLights(input.place, input.position, normal) + lamps;
                half3 color = albedo * light;

                float3 mirrored = reflect(-eye, normal);
                half3 sky = SkyColor(mirrored) * smoothstep(-0.3, 0.5, mirrored.y);
                half3 around = sun.color * sun.shadowAttenuation * saturate(slope * 6);
                half middle = saturate(dot(normal, normalize(sun.direction + eye)));
                half edge = pow(graze, 4);

                // Peau : un éclat large, un autre plus fin, et le ciel sur les bords.
                half gloss = paint.a;
                // Le même éclat se voit bien plus sur une peau foncée : il baisse avec elle, pour garder du relief sans la faire luire.
                half calm = lerp(0.30, 1, smoothstep(0.02, 0.30, dot(albedo, half3(0.4, 0.4, 0.2))));
                color += skin * calm * (around * (0.075 * pow(middle, 9) + 0.11 * gloss * pow(middle, 42)) + (ambient * 0.5 + sky * 0.5) * (0.035 * gloss + 0.20 * edge));
                // Tissu : le duvet accroche la lumière sur les bords.
                color += cloth * _Sheen * (albedo * ambient * 1.6 * graze * graze * graze + around * 0.16 * pow(middle, 14));
                // Cheveux : un reflet étiré, plus haut que celui de la peau.
                half band = pow(saturate(1 - abs(dot(normalize(normal + half3(0, 0.35, 0)), normalize(sun.direction + eye)) - 0.93) * 7), 2);
                color += hair * (around * band * 0.018 + ambient * (0.03 * edge + 0.008));
                // Même très noirs, les brins éclairés se détachent des creux : on lit la tresse, la vanille ou la boucle.
                color += hair * paint.r * paint.r * paint.r * (0.35 + _BaseColor.rgb) * (ambient * 0.07 + around * 0.035);
                // Œil : la paupière l'ombre, le ciel s'y mire, et une étincelle le rend vivant.
                half spark = pow(saturate(dot(mirrored, normalize(eye + half3(0, 0.62, 0) + cross(half3(0, 1, 0), eye) * 0.38))), 420);
                color += eyeBall * (sky * (0.03 + 0.3 * edge) + (ambient + sun.color * 0.35 + lamps) * spark * 1.6);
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
            #include "Packages/com.unity.render-pipelines.universal/ShaderLibrary/Shadows.hlsl"
            float3 _LightDirection;
            struct Attributes { float4 position : POSITION; float3 normal : NORMAL; float2 uv : TEXCOORD0; };
            struct Varyings { float4 position : SV_POSITION; float2 uv : TEXCOORD0; };
            Varyings Vert(Attributes input)
            {
                Varyings output;
                float3 place = TransformObjectToWorld(input.position.xyz);
                output.position = ApplyShadowClamping(TransformWorldToHClip(ApplyShadowBias(place, TransformObjectToWorldNormal(input.normal), _LightDirection)));
                output.uv = input.uv;
                return output;
            }
            half4 Frag(Varyings input) : SV_Target { clip(SAMPLE_TEXTURE2D(_BaseMap, sampler_BaseMap, input.uv).a - _Cutoff); return 0; }
            ENDHLSL
        }

        Pass
        {
            Tags { "LightMode" = "DepthOnly" }
            ColorMask R
            HLSLPROGRAM
            #pragma vertex Vert
            #pragma fragment Frag
            struct Attributes { float4 position : POSITION; float2 uv : TEXCOORD0; };
            struct Varyings { float4 position : SV_POSITION; float2 uv : TEXCOORD0; };
            Varyings Vert(Attributes input) { Varyings output; output.position = TransformObjectToHClip(input.position.xyz); output.uv = input.uv; return output; }
            half4 Frag(Varyings input) : SV_Target { clip(SAMPLE_TEXTURE2D(_BaseMap, sampler_BaseMap, input.uv).a - _Cutoff); return input.position.z; }
            ENDHLSL
        }
    }
}
