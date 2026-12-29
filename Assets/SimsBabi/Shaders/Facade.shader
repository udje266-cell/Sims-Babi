// Façade : une texture de couleur, une image des matières (Outils/blender/matieres.py) et un grain de crépi.
// Les vitres reflètent le ciel calculé, sans sonde ni image de reflet : trois lectures de texture en tout.
Shader "SimsBabi/Facade"
{
    Properties
    {
        [MainTexture] _BaseMap ("Couleur", 2D) = "white" {}
        [MainColor] _BaseColor ("Teinte", Color) = (1, 1, 1, 1)
        [NoScaleOffset] _Matter ("Verre (R), métal (V), éclairé (B)", 2D) = "black" {}
        [NoScaleOffset] _Grain ("Grain", 2D) = "gray" {}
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
            TEXTURE2D(_Matter); SAMPLER(sampler_Matter);
            TEXTURE2D(_Grain); SAMPLER(sampler_Grain);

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

            half Chance(float3 cell) { return frac(sin(dot(cell, float3(12.99, 78.23, 37.72))) * 4375.85); }

            half4 Frag(Varyings input) : SV_Target
            {
                UNITY_SETUP_INSTANCE_ID(input);
                #ifdef LOD_FADE_CROSSFADE
                LODFadeCrossFade(input.position);
                #endif
                half3 albedo = SAMPLE_TEXTURE2D(_BaseMap, sampler_BaseMap, input.uv).rgb * _BaseColor.rgb;
                half3 matter = SAMPLE_TEXTURE2D(_Matter, sampler_Matter, input.uv).rgb;
                half glass = matter.r, metal = matter.g, plain = 1 - max(glass, metal);
                half3 normal = normalize(input.normal);
                float3 toEye = _WorldSpaceCameraPos - input.place;
                half distance = length(toEye);
                half3 eye = toEye / distance;

                // Le grain du béton et de la pierre, de près seulement : la texture de couleur y est trop floue.
                float2 wall = abs(normal.y) > 0.6 ? input.place.xz : abs(normal.x) > abs(normal.z) ? input.place.zy : input.place.xy;
                half grain = SAMPLE_TEXTURE2D(_Grain, sampler_Grain, wall * 0.55).g;
                albedo *= 1 + (grain / 0.9 - 1) * 2.2 * plain * saturate(1.3 - distance / 32);

                // Chaque vitre est posée un peu de travers : les reflets se cassent d'un carreau à l'autre.
                float3 cell = floor(input.place / float3(1.7, 1.5, 1.7) + normal * 0.31);
                half3 tilt = half3(Chance(cell), Chance(cell + 7.3), Chance(cell + 19.1)) - 0.5;
                half3 facet = normalize(normal + tilt * 0.045 * glass * saturate(1.4 - distance / 60));

                Light sun = GetMainLight(TransformWorldToShadowCoord(input.place));
                half lit = saturate(dot(normal, sun.direction)) * sun.shadowAttenuation;
                // Les lampadaires n'éclairent que le bas des murs, pris un peu devant eux.
                half3 lamps = LampLight(input.place + normal * 0.8) * 0.6 * saturate(1 - input.place.y / 6.5);
                half3 diffuse = albedo * (input.ambient + sun.color * lit + HeadLights(input.place, input.position, normal) + lamps) * (1 - 0.4 * glass) * (1 - 0.3 * metal);

                float3 mirrored = reflect(-eye, facet);
                half3 sky = SkyColor(mirrored);
                // Une vitre montre le ciel en haut et la ville en bas, avec la ligne inégale des immeubles d'en face.
                half skyline = 0.2 + 0.07 * sin(mirrored.x * 11 + 1) + 0.06 * sin(mirrored.z * 17) + 0.05 * sin(mirrored.x * 29);
                half3 city = _SkyHorizon.rgb * lerp(half3(0.07, 0.08, 0.1), half3(0.3, 0.33, 0.4), saturate(mirrored.y / skyline));
                half3 seen = lerp(city, sky, smoothstep(skyline - 0.05, skyline + 0.05, mirrored.y));
                // Un verre teinté garde sa teinte dans son reflet.
                half3 tint = lerp(half3(1, 1, 1), albedo / (max(albedo.r, max(albedo.g, albedo.b)) + 0.02), 0.55);
                half graze = pow(1 - saturate(dot(facet, eye)), 4);
                half3 mirror = seen * tint * (glass * glass * lerp(0.42, 0.95, graze) + metal * lerp(0.16, 0.5, graze) * (0.3 + albedo));

                half3 middle = normalize(sun.direction + eye);
                half shine = pow(saturate(dot(facet, middle)), lerp(24, 180, glass));
                half3 spark = sun.color * shine * sun.shadowAttenuation * (glass * 0.9 + metal * 0.5 + plain * 0.03) * saturate(lit * 8);

                // La nuit, des pièces s'allument au hasard, puis s'éteignent une à une ; au rez-de-chaussée, les halls restent éclairés.
                // La profondeur d'un mur droit ne compte pas : une limite de pièce qui tomberait dessus le couvrirait de pointillés.
                float3 room = floor(input.place * (1 - step(0.9995, abs(normal))) / float3(2.6, 3, 2.6) + 0.01);
                half chance = Chance(room + 3.7), mood = Chance(room + 11.9);
                half open = step(chance, room.y < 1 ? 0.85 * step(0.01, _NightWindows) : _NightWindows) * smoothstep(0.46, 0.72, glass);
                half3 warm = lerp(half3(1, 0.42, 0.12), half3(0.9, 0.68, 0.42), mood) * (0.4 + 0.5 * Chance(room + 23.3));
                half height = frac(input.place.y / 3);
                half3 night = warm * open * (0.55 + 0.45 * height) * lerp(half3(1, 1, 1), tint, 0.4) * (1 - 0.6 * graze);
                // Lettres, lampes et enseignes brillent de leur propre couleur.
                night += albedo * matter.b * 1.25 * _NightLamps;

                half3 color = MixFog(diffuse + mirror * (1 - 0.7 * open) + spark + night, ComputeFogFactor(input.depth));
                return half4(color, 1);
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
