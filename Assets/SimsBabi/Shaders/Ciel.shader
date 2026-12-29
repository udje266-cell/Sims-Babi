// Ciel en dégradé, halo du soleil, nuages légers et étoiles. Deux lectures de texture : le ciel doit rester bon marché sur téléphone.
Shader "SimsBabi/Ciel"
{
    Properties
    {
        [NoScaleOffset] _Clouds ("Nuages (R), étoiles (G)", 2D) = "black" {}
    }
    SubShader
    {
        Tags { "Queue" = "Background" "RenderType" = "Background" "PreviewType" = "Skybox" "RenderPipeline" = "UniversalPipeline" }
        Cull Off ZWrite Off

        Pass
        {
            HLSLPROGRAM
            #pragma vertex Vert
            #pragma fragment Frag
            #include "Packages/com.unity.render-pipelines.universal/ShaderLibrary/Core.hlsl"

            #include "Ciel.hlsl"

            TEXTURE2D(_Clouds); SAMPLER(sampler_Clouds);

            struct Attributes { float4 position : POSITION; UNITY_VERTEX_INPUT_INSTANCE_ID };
            struct Varyings { float4 position : SV_POSITION; float3 way : TEXCOORD0; UNITY_VERTEX_OUTPUT_STEREO };

            Varyings Vert(Attributes input)
            {
                Varyings output;
                UNITY_SETUP_INSTANCE_ID(input);
                UNITY_INITIALIZE_VERTEX_OUTPUT_STEREO(output);
                output.position = TransformObjectToHClip(input.position.xyz);
                output.way = input.position.xyz;
                return output;
            }

            half4 Frag(Varyings input) : SV_Target
            {
                float3 way = normalize(input.way);
                half up = saturate(way.y);
                half3 color = SkyColor(way);

                // Les nuages glissent sur un plafond plat : ils se resserrent vers l'horizon, où ils s'effacent.
                float2 place = way.xz / (up + 0.22);
                float2 drift = _Time.x * float2(0.02, 0.008);
                half2 large = sqrt(SAMPLE_TEXTURE2D(_Clouds, sampler_Clouds, place * 0.16 + drift).rg);
                half small = sqrt(SAMPLE_TEXTURE2D(_Clouds, sampler_Clouds, place * 0.47 - drift * 1.7).r);
                half thick = large.r * 0.72 + small * 0.28;
                half cover = smoothstep(0.52, 0.74, thick) * smoothstep(0.02, 0.13, up);
                color += large.g * _SkyStars * smoothstep(0.1, 0.5, up) * (1 - cover) * 0.8;
                color = lerp(color, lerp(_SkyCloudLight.rgb, _SkyCloudShade.rgb, smoothstep(0.62, 0.86, thick) * 0.7), cover * 0.78);
                return half4(color, 1);
            }
            ENDHLSL
        }
    }
}
